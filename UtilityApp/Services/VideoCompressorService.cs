using System.Diagnostics;
using System.IO;
using System.Collections.Concurrent;
using UtilityApp.Models;

namespace UtilityApp.Services;

public class VideoCompressorService
{
    private const string FfmpegPath = @"C:\ffmpeg-2024-12-23-git-6c9218d748-full_build\bin\ffmpeg.exe";
    private const long TenMb = 10 * 1024 * 1024;
    
    private static readonly (int width, int height, string name)[] StandardResolutions =
    [
        (1920, 1080, "Full HD"),
        (1280, 720, "HD"),
        (854, 480, "SD"),
        (640, 360, "Low"),
        (426, 240, "Very Low"),
    ];
    
    public event Action<FileOperationProgress>? ProgressChanged;
    public event Action<VideoCompressionResult>? CompressionCompleted;

    public async Task<VideoCompressionResult> CompressSingleFileAsync(string filePath, CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        var result = new VideoCompressionResult();

        try
        {
            result.TotalVideos = 1;

            ProgressChanged?.Invoke(new FileOperationProgress
            {
                CurrentFile = 0,
                TotalFiles = 1,
                CurrentFileName = Path.GetFileName(filePath),
            });

            var fileName = Path.GetFileNameWithoutExtension(filePath);
            var fileInfo = new FileInfo(filePath);

            if (fileInfo.Length < TenMb)
            {
                result.Success = true;
                result.SkippedVideos = 1;
                result.SkippedFileNames.Add($"{fileName} (already under 10MB - {fileInfo.Length / 1024 / 1024}MB)");
                result.Message = "Video is already under 10MB. No compression needed.";
                stopwatch.Stop();
                result.Duration = stopwatch.Elapsed;
                CompressionCompleted?.Invoke(result);
                return result;
            }

            var outputPath = Path.Combine(Path.GetDirectoryName(filePath)!, $"{fileName} - compressed.mp4");

            if (System.IO.File.Exists(outputPath))
            {
                result.Success = false;
                result.Message = "Compressed version already exists.";
                result.SkippedVideos = 1;
                result.SkippedFileNames.Add($"{fileName} (compressed version already exists)");
                stopwatch.Stop();
                result.Duration = stopwatch.Elapsed;
                CompressionCompleted?.Invoke(result);
                return result;
            }

            long originalSize = fileInfo.Length;
            var originalDimensions = await GetVideoDimensionsAsync(filePath, cancellationToken);
            
            if (originalDimensions.width == 0 || originalDimensions.height == 0)
            {
                throw new Exception("Could not get video dimensions");
            }

            var currentWidth = originalDimensions.width;
            var currentHeight = originalDimensions.height;
            var reductionFactor = 0.9;
            var attemptNumber = 0;
            var maxAttempts = 20;
            
            string? finalOutputPath = null;
            long finalSize = 0;
            int finalWidth = 0;
            int finalHeight = 0;

            while (attemptNumber < maxAttempts)
            {
                attemptNumber++;
                
                var newWidth = (int)(currentWidth * reductionFactor);
                var newHeight = (int)(currentHeight * reductionFactor);
                
                newWidth = newWidth % 2 == 0 ? newWidth : newWidth - 1;
                newHeight = newHeight % 2 == 0 ? newHeight : newHeight - 1;
                
                if (newWidth < 240 || newHeight < 240)
                {
                    break;
                }

                ProgressChanged?.Invoke(new FileOperationProgress
                {
                    CurrentFile = attemptNumber,
                    TotalFiles = maxAttempts,
                    CurrentFileName = $"Attempt {attemptNumber}: {newWidth}x{newHeight}...",
                });

                var tempOutput = Path.Combine(
                    Path.GetDirectoryName(filePath)!, 
                    $"{fileName} - temp.mp4");

                if (System.IO.File.Exists(tempOutput))
                    System.IO.File.Delete(tempOutput);

                await CompressVideoAsync(filePath, tempOutput, newWidth, newHeight, 28, cancellationToken);

                var outputInfo = new FileInfo(tempOutput);
                finalSize = outputInfo.Length;
                finalWidth = newWidth;
                finalHeight = newHeight;

                if (outputInfo.Length < TenMb)
                {
                    if (System.IO.File.Exists(outputPath))
                        System.IO.File.Delete(outputPath);
                    System.IO.File.Move(tempOutput, outputPath);
                    finalOutputPath = outputPath;
                    break;
                }

                if (System.IO.File.Exists(tempOutput))
                    System.IO.File.Delete(tempOutput);
                    
                currentWidth = newWidth;
                currentHeight = newHeight;
            }

            if (finalOutputPath != null)
            {
                result.CompressedVideos = 1;
                result.Success = true;
                result.Message = $"Video compressed in {attemptNumber} attempt(s)!\n" +
                               $"Original: {originalSize / 1024 / 1024}MB ({originalDimensions.width}x{originalDimensions.height})\n" +
                               $"Compressed: {finalSize / 1024 / 1024}MB ({finalWidth}x{finalHeight})";
            }
            else
            {
                result.Success = false;
                result.Message = $"Could not compress video under 10MB.\n" +
                               $"Final size: {finalSize / 1024 / 1024}MB ({finalWidth}x{finalHeight})";
            }

            stopwatch.Stop();
            result.Duration = stopwatch.Elapsed;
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

        CompressionCompleted?.Invoke(result);
        return result;
    }

    public async Task<VideoCompressionResult> CompressVideosAsync(string folderPath, CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        var result = new VideoCompressionResult();
        var skippedFiles = new ConcurrentBag<string>();
        var errors = new ConcurrentBag<string>();

        try
        {
            var mp4Files = await Task.Run(() =>
            {
                if (!Directory.Exists(folderPath))
                {
                    return Array.Empty<string>();
                }
                return Directory.GetFiles(folderPath, "*.mp4", SearchOption.TopDirectoryOnly);
            }, cancellationToken);

            if (mp4Files.Length == 0)
            {
                result.Success = false;
                result.Message = "No MP4 files found in the selected folder.";
                return result;
            }

            result.TotalVideos = mp4Files.Length;

            var compressedCount = 0;
            var skippedCount = 0;
            var processedCount = 0;

            var parallelOptions = new ParallelOptions
            {
                MaxDegreeOfParallelism = Environment.ProcessorCount,
                CancellationToken = cancellationToken,
            };

            await Parallel.ForEachAsync(mp4Files, parallelOptions, async (filePath, ct) =>
            {
                try
                {
                    var fileName = Path.GetFileNameWithoutExtension(filePath);
                    var fileInfo = new FileInfo(filePath);
                    
                    var currentProcessed = Interlocked.Increment(ref processedCount);

                    ProgressChanged?.Invoke(new FileOperationProgress
                    {
                        CurrentFile = currentProcessed,
                        TotalFiles = mp4Files.Length,
                        CurrentFileName = Path.GetFileName(filePath),
                    });

                    if (fileInfo.Length < TenMb)
                    {
                        skippedFiles.Add($"{fileName} (already under 10MB)");
                        Interlocked.Increment(ref skippedCount);
                        return;
                    }

                    var outputPath = Path.Combine(Path.GetDirectoryName(filePath)!, $"{fileName} - compressed.mp4");
                    
                    if (System.IO.File.Exists(outputPath))
                    {
                        skippedFiles.Add($"{fileName} (compressed version already exists)");
                        Interlocked.Increment(ref skippedCount);
                        return;
                    }

                    var dimensions = await GetVideoDimensionsAsync(filePath, ct);
                    if (dimensions.width == 0 || dimensions.height == 0)
                    {
                        errors.Add($"Could not get dimensions for {fileName}");
                        return;
                    }

                    var newWidth = (int)(dimensions.width * 0.93);
                    var newHeight = (int)(dimensions.height * 0.93);
                    
                    newWidth = newWidth % 2 == 0 ? newWidth : newWidth - 1;
                    newHeight = newHeight % 2 == 0 ? newHeight : newHeight - 1;

                    await CompressVideoAsync(filePath, outputPath, newWidth, newHeight, 28, ct);
                    
                    Interlocked.Increment(ref compressedCount);
                }
                catch (Exception ex)
                {
                    errors.Add($"Error processing {Path.GetFileName(filePath)}: {ex.Message}");
                }
            });

            result.CompressedVideos = compressedCount;
            result.SkippedVideos = skippedCount;
            result.SkippedFileNames = skippedFiles.ToList();

            stopwatch.Stop();
            result.Duration = stopwatch.Elapsed;
            result.Errors = errors.ToList();
            result.Success = compressedCount > 0;
            result.Message = result.Success
                ? $"Compressed {compressedCount} videos, skipped {skippedCount} in {result.Duration.TotalSeconds:F2} seconds."
                : "No videos were compressed.";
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

        CompressionCompleted?.Invoke(result);
        return result;
    }

    private async Task<(int width, int height)> GetVideoDimensionsAsync(string videoPath, CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = FfmpegPath,
            Arguments = $"-i \"{videoPath}\"",
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        using var process = new Process { StartInfo = startInfo };
        process.Start();
        
        var error = await process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);

        var match = System.Text.RegularExpressions.Regex.Match(error, @"(\d{2,5})x(\d{2,5})");
        if (match.Success)
        {
            return (int.Parse(match.Groups[1].Value), int.Parse(match.Groups[2].Value));
        }

        return (0, 0);
    }

    private async Task CompressVideoAsync(string inputPath, string outputPath, int width, int height, int crf, CancellationToken cancellationToken)
    {
        var threadCount = Environment.ProcessorCount;
        var args = $"-i \"{inputPath}\" " +
                   $"-vf scale={width}:{height} " +
                   $"-c:v libx264 " +
                   $"-preset veryfast " +
                   $"-crf {crf} " +
                   $"-threads {threadCount} " +
                   $"-c:a aac " +
                   $"-b:a 128k " +
                   $"-movflags +faststart " +
                   $"-y " +
                   $"\"{outputPath}\"";

        var startInfo = new ProcessStartInfo
        {
            FileName = FfmpegPath,
            Arguments = args,
            RedirectStandardOutput = false,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        using var process = new Process { StartInfo = startInfo };
        
        var errorOutput = new System.Text.StringBuilder();
        process.ErrorDataReceived += (_, e) =>
        {
            if (!string.IsNullOrEmpty(e.Data))
            {
                errorOutput.AppendLine(e.Data);
            }
        };

        process.Start();
        process.BeginErrorReadLine();
        
        await process.WaitForExitAsync(cancellationToken);

        if (process.ExitCode != 0)
        {
            throw new Exception($"ffmpeg failed: {errorOutput}");
        }
    }

    private async Task<double> GetVideoDurationAsync(string videoPath, CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = FfmpegPath,
            Arguments = $"-i \"{videoPath}\"",
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        using var process = new Process { StartInfo = startInfo };
        process.Start();
        
        var error = await process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);

        var match = System.Text.RegularExpressions.Regex.Match(error, @"Duration: (\d{2}):(\d{2}):(\d{2}\.\d{2})");
        if (match.Success)
        {
            var hours = int.Parse(match.Groups[1].Value);
            var minutes = int.Parse(match.Groups[2].Value);
            var secondsStr = match.Groups[3].Value.Replace(',', '.');
            var seconds = double.Parse(secondsStr, System.Globalization.CultureInfo.InvariantCulture);
            return hours * 3600 + minutes * 60 + seconds;
        }

        return 0;
    }
}

