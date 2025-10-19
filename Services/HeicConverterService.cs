using ImageMagick;
using UtilityApp.Models;
using System.Diagnostics;
using System.IO;
using System.Collections.Concurrent;

namespace UtilityApp.Services;

public class HeicConverterService
{
    public event Action<FileOperationProgress>? ProgressChanged;
    public event Action<ConversionResult>? ConversionCompleted;

    private readonly SemaphoreSlim progressLock = new(1, 1);
    private int processedCount = 0;

    public async Task<ConversionResult> ConvertHeicToPngAsync(string sourceFolderPath, CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        var result = new ConversionResult();
        var errors = new ConcurrentBag<string>();
        processedCount = 0;

        try
        {
            var heicFiles = await Task.Run(() =>
            {
                return Directory.GetFiles(sourceFolderPath, "*.heic", SearchOption.TopDirectoryOnly)
                    .ToArray();
            }, cancellationToken);

            if (heicFiles.Length == 0)
            {
                result.Success = false;
                result.Message = "No HEIC files found in the selected folder.";
                return result;
            }

            result.FilesProcessed = heicFiles.Length;

            var parentPath = Directory.GetParent(sourceFolderPath)?.FullName;
            if (string.IsNullOrEmpty(parentPath))
            {
                result.Success = false;
                result.Message = "Cannot access parent directory.";
                return result;
            }

            var copyFolderPath = Path.Combine(parentPath, "Remove if success");
            await Task.Run(() => Directory.CreateDirectory(copyFolderPath), cancellationToken);

            await Task.Run(async () =>
            {
                var copyTasks = heicFiles.Select(async (sourceFile, _) =>
                {
                    var fileName = Path.GetFileName(sourceFile);
                    var destinationFile = Path.Combine(copyFolderPath, fileName);

                    await Task.Run(() => File.Copy(sourceFile, destinationFile, true), cancellationToken);

                    var currentCount = Interlocked.Increment(ref processedCount);
                    ProgressChanged?.Invoke(new FileOperationProgress
                    {
                        CurrentFile = currentCount,
                        TotalFiles = heicFiles.Length,
                        CurrentFileName = $"Backing up: {Path.GetFileName(sourceFile)}",
                    });
                });

                await Task.WhenAll(copyTasks);
            }, cancellationToken);

            processedCount = 0;

            var conversionResults = new ConcurrentBag<(bool success, string error)>();

            var parallelOptions = new ParallelOptions
            {
                MaxDegreeOfParallelism = Environment.ProcessorCount,
                CancellationToken = cancellationToken,
            };

            await Parallel.ForEachAsync(heicFiles, parallelOptions, async (heicFile, ct) =>
            {
                var fileName = Path.GetFileNameWithoutExtension(heicFile);
                var pngFile = Path.Combine(sourceFolderPath, $"{fileName}.png");

                try
                {
                    var currentCount = Interlocked.Increment(ref processedCount);
                    ProgressChanged?.Invoke(new FileOperationProgress
                    {
                        CurrentFile = currentCount,
                        TotalFiles = heicFiles.Length,
                        CurrentFileName = $"Converting: {Path.GetFileName(heicFile)}",
                    });

                    await Task.Run(() =>
                    {
                        using var image = new MagickImage(heicFile);
                        image.Format = MagickFormat.Png;
                        image.Write(pngFile);
                    }, ct);

                    await Task.Run(() => File.Delete(heicFile), ct);
                    conversionResults.Add((true, string.Empty));
                }
                catch (Exception ex)
                {
                    var errorMsg = $"Failed to convert {Path.GetFileName(heicFile)}: {ex.Message}";
                    errors.Add(errorMsg);
                    conversionResults.Add((false, errorMsg));
                }
            });

            result.FilesConverted = conversionResults.Count(r => r.success);
            result.FilesFailed = conversionResults.Count(r => !r.success);

            stopwatch.Stop();
            result.Duration = stopwatch.Elapsed;
            result.Errors = errors.ToList();
            result.Success = result.FilesConverted > 0;
            result.Message = result.Success
                ? $"Successfully converted {result.FilesConverted} of {result.FilesProcessed} files in {result.Duration.TotalSeconds:F2} seconds."
                : "No files were converted successfully.";
        }
        catch (OperationCanceledException)
        {
            stopwatch.Stop();
            result.Success = false;
            result.Message = "Operation was cancelled by user.";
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

        ConversionCompleted?.Invoke(result);
        return result;
    }
}
