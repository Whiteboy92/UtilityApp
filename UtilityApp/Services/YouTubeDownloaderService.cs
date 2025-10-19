using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Collections.Concurrent;
using UtilityApp.Models;

namespace UtilityApp.Services;

public class YouTubeDownloaderService
{
    private const string PlaylistUrl = "https://www.youtube.com/watch?v=pSyUBkOEJVs&list=PL2ApIZPouz9z7l2PO0ju8X7sZBO6bUMPc";
    private const string OutputFolder = @"C:\Whiteboy\Playlist";
    private const string FfmpegPath = @"C:\ffmpeg-2024-12-23-git-6c9218d748-full_build\bin";
    
    public event Action<string>? StatusChanged;
    public event Action<FileOperationProgress>? ProgressChanged;
    public event Action<YouTubeDownloadResult>? DownloadCompleted;

    private string GetYtDlpPath()
    {
        var appPath = AppDomain.CurrentDomain.BaseDirectory;
        return Path.Combine(appPath, "Tools", "yt-dlp.exe");
    }

    private string GetFfmpegLocation()
    {
        return FfmpegPath;
    }

    public async Task DownloadPlaylistAsync(int songCount, CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        var result = new YouTubeDownloadResult();
        var errors = new ConcurrentBag<string>();
        var firstDownloadedSong = "";
        var firstSongIndex = int.MaxValue;
        var firstDownloadLock = new object();

        try
        {
            await Task.Run(() => Directory.CreateDirectory(OutputFolder), cancellationToken);

            StatusChanged?.Invoke("Fetching playlist information...");
            ProgressChanged?.Invoke(new FileOperationProgress { CurrentFile = 0, TotalFiles = songCount });

            var videoUrls = await GetPlaylistVideoUrlsAsync(cancellationToken);
            
            if (videoUrls.Count == 0)
            {
                result.Success = false;
                result.Message = "No videos found in the playlist.";
                return;
            }

            var videosToDownload = videoUrls.Take(songCount).ToList();
            result.TotalVideos = videosToDownload.Count;
            StatusChanged?.Invoke($"Downloading {videosToDownload.Count} songs from playlist...");

            var downloadedCount = 0;
            var failedCount = 0;

            var parallelOptions = new ParallelOptions
            {
                MaxDegreeOfParallelism = 3,
                CancellationToken = cancellationToken,
            };

            await Parallel.ForEachAsync(videosToDownload.Select((url, index) => new { url, index }), parallelOptions, async (item, ct) =>
            {
                try
                {
                    var songTitle = await DownloadSingleVideoAsync(item.url, ct);
                    
                    var currentCount = Interlocked.Increment(ref downloadedCount);
                    
                    lock (firstDownloadLock)
                    {
                        if (item.index < firstSongIndex)
                        {
                            firstSongIndex = item.index;
                            firstDownloadedSong = songTitle;
                        }
                    }
                    
                    ProgressChanged?.Invoke(new FileOperationProgress 
                    { 
                        CurrentFile = currentCount + failedCount,
                        TotalFiles = videosToDownload.Count,
                        CurrentFileName = songTitle,
                    });
                    
                    StatusChanged?.Invoke($"Downloaded ({currentCount}/{videosToDownload.Count}): {songTitle}");
                }
                catch (Exception ex)
                {
                    var currentFailed = Interlocked.Increment(ref failedCount);
                    var errorMsg = $"Failed to download video {item.index + 1}: {ex.Message}";
                    errors.Add(errorMsg);
                    
                    ProgressChanged?.Invoke(new FileOperationProgress 
                    { 
                        CurrentFile = downloadedCount + currentFailed,
                        TotalFiles = videosToDownload.Count,
                        CurrentFileName = $"Failed: Video {item.index + 1}",
                    });
                    
                    StatusChanged?.Invoke($"Error: {errorMsg}");
                }
            });

            result.DownloadedVideos = downloadedCount;
            result.FailedVideos = failedCount;
            result.LastDownloadedSong = firstDownloadedSong;

            stopwatch.Stop();
            result.Duration = stopwatch.Elapsed;
            result.Errors = errors.ToList();
            result.Success = downloadedCount > 0;
            result.Message = result.Success
                ? $"Successfully downloaded {downloadedCount} of {result.TotalVideos} videos."
                : "No videos were downloaded successfully.";
        }
        catch (OperationCanceledException)
        {
            stopwatch.Stop();
            result.Success = false;
            result.Message = "Download was cancelled by user.";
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

        DownloadCompleted?.Invoke(result);
    }

    private async Task<List<string>> GetPlaylistVideoUrlsAsync(CancellationToken cancellationToken)
    {
        var videoUrls = new List<string>();
        var ytDlpPath = GetYtDlpPath();

        if (!File.Exists(ytDlpPath))
        {
            throw new FileNotFoundException($"yt-dlp.exe not found at: {ytDlpPath}");
        }

        var startInfo = new ProcessStartInfo
        {
            FileName = ytDlpPath,
            Arguments = $"--flat-playlist --get-id \"{PlaylistUrl}\"",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        using var process = new Process();
        process.StartInfo = startInfo;
        process.Start();

        var output = await process.StandardOutput.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);

        if (process.ExitCode == 0)
        {
            var videoIds = output.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
            videoUrls.AddRange(videoIds.Select(id => $"https://www.youtube.com/watch?v={id}"));
        }

        return videoUrls;
    }

    private async Task<string> DownloadSingleVideoAsync(string videoUrl, CancellationToken cancellationToken)
    {
        var ytDlpPath = GetYtDlpPath();
        var ffmpegLocation = GetFfmpegLocation();
        var songTitle = "Unknown";
        var outputTemplate = Path.Combine(OutputFolder, "%(title)s.%(ext)s");
        
        var args = 
            $"-f bestaudio " +
            $"--extract-audio " +
            $"--audio-format mp3 " +
            $"--audio-quality 0 " +
            $"--ffmpeg-location \"{ffmpegLocation}\" " +
            $"--embed-thumbnail " +
            $"--embed-metadata " +
            $"--add-metadata " +
            $"--no-playlist " +
            $"--output \"{outputTemplate}\" " +
            $"\"{videoUrl}\"";

        var startInfo = new ProcessStartInfo
        {
            FileName = ytDlpPath,
            Arguments = args,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = Path.GetDirectoryName(ytDlpPath) ?? string.Empty,
        };

        using var process = new Process();
        process.StartInfo = startInfo;

        var outputBuilder = new System.Text.StringBuilder();
        var errorBuilder = new System.Text.StringBuilder();
        
        process.OutputDataReceived += (_, e) =>
        {
            if (!string.IsNullOrEmpty(e.Data))
            {
                outputBuilder.AppendLine(e.Data);
                
                // Extract song title from various output patterns
                var destinationMatch = Regex.Match(e.Data, @"\[download\] Destination: (.+?)\.(?:mp3|webm|m4a|opus)");
                if (destinationMatch.Success)
                {
                    songTitle = Path.GetFileName(destinationMatch.Groups[1].Value);
                }
                
                var extractMatch = Regex.Match(e.Data, @"\[ExtractAudio\] Destination: (.+?)\.mp3");
                if (extractMatch.Success)
                {
                    songTitle = Path.GetFileName(extractMatch.Groups[1].Value);
                }
            }
        };

        process.ErrorDataReceived += (_, e) =>
        {
            if (!string.IsNullOrEmpty(e.Data))
            {
                errorBuilder.AppendLine(e.Data);
            }
        };

        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        
        await process.WaitForExitAsync(cancellationToken);

        if (process.ExitCode != 0)
        {
            var error = errorBuilder.ToString();
            if (string.IsNullOrEmpty(error))
            {
                error = outputBuilder.ToString();
            }
            throw new Exception($"yt-dlp failed: {error}");
        }

        if (songTitle == "Unknown")
        {
            var match = Regex.Match(videoUrl, @"watch\?v=([^&]+)");
            if (match.Success)
            {
                songTitle = match.Groups[1].Value;
            }
        }

        return songTitle;
    }
}
