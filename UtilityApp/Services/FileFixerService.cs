using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Collections.Concurrent;
using UtilityApp.Models;
using TagLib;

namespace UtilityApp.Services;

public class FileFixerService
{
    private const string PlaylistFolder = @"C:\Whiteboy\Playlist";
    private const string ReferenceFolder = @"C:\Whiteboy\Admin\Music Mp3";
    
    private readonly UtilityApp.Utils.AppSettings appSettings;
    
    private static readonly string[] UnwantedPatterns =
    [
        @"\(\s*Official\s+Music\s+Video\s*\)",
        @"\(\s*Official\s+Lyric\s+Video\s*\)",
        @"\[COPYRIGHT\s+FREE\s+Music\]",
        @"\(\s*Lyric\s+Video\s*\)",
        @"\(\s*Official\s+Video\s*\)",
        @"\(\s*Official\s+Audio\s*\)",
        @"\[\s*Official\s+Visualizer\s*\]",
        @"\(\s*Official\s+Visualizer\s*\)",
        @"\(\s*Visualizer\s*\)",
        @"\(\s*Audio\s*\)",
        @"\(\s*HD\s*\)",
        @"\(\s*4K\s*\)",
        @"\(\s*Hardstyle\s*\)",
        @"\(\s*frenchcore\s*\)",
        @"french\s*core",
        @"\(\s*Lyrics\s*\)",
        @"\[\s*Lyrics\s*\]",
        @"\(\s*Music\s+Video\s*\)",
        @"\[\s*Music\s+Video\s*\]",
        @"\(\s*Prod\..*?\)",
        @"\(\s*ft\..*?\)",
        @"\(\s*feat\..*?\)",
        @"\(\s*Explicit\s*\)",
        @"\[\s*Explicit\s*\]",
        @"\(\s*Clean\s*\)",
        @"\(\s*Remastered\s*\)",
        "\"",
        "'",
    ];

    public event Action<FileOperationProgress>? ProgressChanged;
    public event Action<FileFixResult>? FixingCompleted;

    private HashSet<string> knownArtists = new();

    public FileFixerService()
    {
        appSettings = UtilityApp.Utils.AppSettings.Load();
    }

    public async Task<FileFixResult> FixFilesAsync(CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        var result = new FileFixResult();
        var skippedFiles = new ConcurrentBag<string>();
        var errors = new ConcurrentBag<string>();

        try
        {
            await LoadArtistDatabaseAsync(cancellationToken);

            var mp3Files = await Task.Run(() =>
            {
                if (!Directory.Exists(PlaylistFolder))
                {
                    return Array.Empty<string>();
                }
                return Directory.GetFiles(PlaylistFolder, "*.mp3", SearchOption.TopDirectoryOnly);
            }, cancellationToken);

            if (mp3Files.Length == 0)
            {
                result.Success = false;
                result.Message = "No MP3 files found in the Playlist folder.";
                return result;
            }

            result.TotalFiles = mp3Files.Length;

            var fixedCount = 0;
            var processedCount = 0;

            var parallelOptions = new ParallelOptions
            {
                MaxDegreeOfParallelism = Environment.ProcessorCount,
                CancellationToken = cancellationToken,
            };

            await Parallel.ForEachAsync(mp3Files, parallelOptions, async (filePath, ct) =>
            {
                try
                {
                    var fileName = Path.GetFileNameWithoutExtension(filePath);
                    var cleanedName = CleanFileName(fileName);
                    var finalName = await EnsureArtistInNameAsync(cleanedName, ct);

                    var currentProcessed = Interlocked.Increment(ref processedCount);

                    ProgressChanged?.Invoke(new FileOperationProgress
                    {
                        CurrentFile = currentProcessed,
                        TotalFiles = mp3Files.Length,
                        CurrentFileName = Path.GetFileName(filePath),
                    });

                    if (finalName != fileName)
                    {
                        var newFilePath = Path.Combine(Path.GetDirectoryName(filePath)!, $"{finalName}.mp3");
                        
                        if (System.IO.File.Exists(newFilePath))
                        {
                            skippedFiles.Add($"{fileName} (target already exists)");
                        }
                        else
                        {
                            await Task.Run(() => System.IO.File.Move(filePath, newFilePath), ct);
                            Interlocked.Increment(ref fixedCount);
                        }
                    }
                    else
                    {
                        skippedFiles.Add($"{fileName} (no changes needed)");
                    }
                }
                catch (Exception ex)
                {
                    errors.Add($"Error processing {Path.GetFileName(filePath)}: {ex.Message}");
                }
            });

            result.FixedFiles = fixedCount;
            result.SkippedFiles = skippedFiles.Count;
            result.SkippedFileNames = skippedFiles.ToList();

            ProgressChanged?.Invoke(new FileOperationProgress
            {
                CurrentFile = 0,
                TotalFiles = mp3Files.Length,
                CurrentFileName = "Processing tags...",
            });

            await FixTagsAsync(PlaylistFolder, cancellationToken);

            stopwatch.Stop();
            result.Duration = stopwatch.Elapsed;
            result.Errors = errors.ToList();
            result.Success = true;
            result.Message = $"Fixed {result.FixedFiles} files, skipped {result.SkippedFiles} files in {result.Duration.TotalSeconds:F2} seconds.";
        }
        catch (OperationCanceledException)
        {
            stopwatch.Stop();
            result.Success = false;
            result.Message = "Operation was cancelled.";
            result.Duration = stopwatch.Elapsed;
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            result.Success = false;
            result.Message = $"An error occurred: {ex.Message}";
            result.Duration = stopwatch.Elapsed;
            result.Errors.Add(ex.Message);
        }

        FixingCompleted?.Invoke(result);
        return result;
    }

    private async Task LoadArtistDatabaseAsync(CancellationToken cancellationToken)
    {
        await Task.Run(() =>
        {
            if (!Directory.Exists(ReferenceFolder))
            {
                if (appSettings.CachedArtists.Any())
                {
                    knownArtists = new HashSet<string>(appSettings.CachedArtists);
                }
                return;
            }

            var referenceFiles = Directory.GetFiles(ReferenceFolder, "*.mp3", SearchOption.TopDirectoryOnly);
            var currentFileCount = referenceFiles.Length;

            if (currentFileCount == appSettings.ReferenceFileCount && 
                appSettings.CachedArtists.Any())
            {
                knownArtists = new HashSet<string>(appSettings.CachedArtists);
                return;
            }

            knownArtists.Clear();

            foreach (var filePath in referenceFiles)
            {
                var fileName = Path.GetFileNameWithoutExtension(filePath);
                
                if (fileName.Contains(" - "))
                {
                    var parts = fileName.Split(new[] { " - " }, 2, StringSplitOptions.None);
                    if (parts.Length == 2)
                    {
                        var artist = parts[1].Trim();
                        var artistLower = artist.ToLowerInvariant();
                        
                        knownArtists.Add(artistLower);
                    }
                }
            }

            appSettings.CachedArtists = knownArtists.ToList();
            appSettings.ReferenceFileCount = currentFileCount;
            appSettings.Save();
        }, cancellationToken);
    }

    private string CleanFileName(string fileName)
    {
        var cleaned = fileName;

        foreach (var pattern in UnwantedPatterns)
        {
            cleaned = Regex.Replace(cleaned, pattern, "", RegexOptions.IgnoreCase);
        }

        cleaned = Regex.Replace(cleaned, @"\s+", " ");
        cleaned = cleaned.Trim();
        cleaned = ToTitleCase(cleaned);

        return cleaned;
    }

    private string ToTitleCase(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return text;

        var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var titleCaseWords = new List<string>();

        foreach (var word in words)
        {
            if (word.Length == 0)
                continue;

            if (word.Length <= 3 && word.All(char.IsUpper))
            {
                titleCaseWords.Add(word);
            }
            else
            {
                var titleWord = char.ToUpper(word[0]) + word.Substring(1).ToLower();
                titleCaseWords.Add(titleWord);
            }
        }

        return string.Join(" ", titleCaseWords);
    }

    private async Task<string> EnsureArtistInNameAsync(string fileName, CancellationToken cancellationToken)
    {
        return await Task.Run(() =>
        {
            var fileNameLower = fileName.ToLowerInvariant();
            
            string? foundArtist = null;
            string? foundArtistLower = null;
            
            foreach (var artistLower in knownArtists)
            {
                if (fileNameLower.Contains(artistLower))
                {
                    foundArtistLower = artistLower;
                    var artistIndex = fileNameLower.IndexOf(artistLower);
                    foundArtist = fileName.Substring(artistIndex, artistLower.Length);
                    break;
                }
            }
            
            if (foundArtist != null && foundArtistLower != null)
            {
                var songPart = fileName;
                
                var artistIndex = fileNameLower.IndexOf(foundArtistLower);
                
                if (artistIndex >= 0)
                {
                    var beforeArtist = fileName.Substring(0, artistIndex).Trim();
                    var afterArtist = fileName.Substring(artistIndex + foundArtistLower.Length).Trim();
                    
                    songPart = (beforeArtist + " " + afterArtist).Trim();
                    
                    songPart = songPart.Replace(" - ", " ").Replace("-", " ").Trim();
                    songPart = Regex.Replace(songPart, @"\s+", " ");
                }
                
                var songTitleCase = ToTitleCase(songPart);
                var artistTitleCase = ToTitleCase(foundArtist);
                
                return $"{songTitleCase} - {artistTitleCase}";
            }
            
            if (fileName.Contains(" - "))
            {
                var parts = fileName.Split(new[] { " - " }, 2, StringSplitOptions.None);
                if (parts.Length == 2)
                {
                    var songPart = ToTitleCase(parts[1].Trim());
                    var artistPart = ToTitleCase(parts[0].Trim());
                    return $"{songPart} - {artistPart}";
                }
            }

            return $"{fileName} - Unknown Artist";
        }, cancellationToken);
    }

    private async Task FixTagsAsync(string folderPath, CancellationToken cancellationToken)
    {
        await Task.Run(() =>
        {
            if (!Directory.Exists(folderPath))
            {
                return;
            }

            var mp3Files = Directory.GetFiles(folderPath, "*.mp3", SearchOption.TopDirectoryOnly);

            var parallelOptions = new ParallelOptions
            {
                MaxDegreeOfParallelism = Environment.ProcessorCount,
                CancellationToken = cancellationToken,
            };

            Parallel.ForEach(mp3Files, parallelOptions, filePath =>
            {
                try
                {
                    var fileName = Path.GetFileNameWithoutExtension(filePath);
                    
                    var hasUnknownArtist = fileName.EndsWith("- Unknown Artist", StringComparison.OrdinalIgnoreCase);
                    
                    using (var file = TagLib.File.Create(filePath))
                    {
                        var tag = file.Tag;
                        
                        if (hasUnknownArtist && tag.Performers != null && tag.Performers.Length > 0)
                        {
                            var tagArtist = tag.Performers[0];
                            
                            if (!string.IsNullOrWhiteSpace(tagArtist))
                            {
                                var songName = fileName.Substring(0, fileName.Length - " - Unknown Artist".Length).Trim();
                                
                                var artistTitleCase = ToTitleCase(tagArtist);
                                var newFileName = $"{songName} - {artistTitleCase}";
                                var newFilePath = Path.Combine(Path.GetDirectoryName(filePath)!, $"{newFileName}.mp3");
                                
                                tag.Performers = new[] { artistTitleCase };
                                tag.Title = songName;
                                tag.Album = null;
                                file.Save();
                                
                                if (newFileName != fileName && !System.IO.File.Exists(newFilePath))
                                {
                                    System.IO.File.Move(filePath, newFilePath);
                                }
                                
                                return;
                            }
                        }
                        
                        if (fileName.Contains(" - "))
                        {
                            var parts = fileName.Split(new[] { " - " }, 2, StringSplitOptions.None);
                            if (parts.Length == 2)
                            {
                                var songName = parts[0].Trim();
                                var artistName = parts[1].Trim();
                                
                                tag.Title = songName;
                                tag.Performers = new[] { artistName };
                                tag.Album = null;
                                file.Save();
                            }
                        }
                    }
                }
                catch (Exception)
                {
                }
            });
        }, cancellationToken);
    }
}

