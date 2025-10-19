using System.Windows.Controls;
using System.Windows;
using UtilityApp.Services;
using UtilityApp.Utils;
using UtilityApp.Models;

namespace UtilityApp.Views.VideoCompressor;

public partial class VideoCompressorView : System.Windows.Controls.UserControl
{
    private readonly VideoCompressorService videoCompressorService;
    private CancellationTokenSource? cancellationTokenSource;

    public VideoCompressorView()
    {
        InitializeComponent();
        videoCompressorService = new VideoCompressorService();
        
        videoCompressorService.ProgressChanged += OnProgressChanged;
        videoCompressorService.CompressionCompleted += OnCompressionCompleted;
        
        CompressVideoButton.Click += OnCompressVideoButtonClick;
    }

    private async void OnCompressVideoButtonClick(object sender, RoutedEventArgs e)
    {
        CompressVideoButton.IsEnabled = false;
        CompressVideoButton.Content = "Compressing...";
        CompressionProgressBar.Value = 0;
        
        try
        {
            var selectedFile = FileDialogHelper.SelectFile("Select MP4 video to compress", "MP4 Videos|*.mp4");
            if (string.IsNullOrEmpty(selectedFile))
            {
                return;
            }

            cancellationTokenSource = new CancellationTokenSource();

            await Task.Run(async () =>
            {
                await videoCompressorService.CompressSingleFileAsync(selectedFile, cancellationTokenSource.Token);
            });
        }
        catch (OperationCanceledException)
        {
            // User cancelled - no message needed
        }
        catch (Exception ex)
        {
            MessageBoxHelper.ShowError($"An unexpected error occurred: {ex.Message}\n\nStack trace:\n{ex.StackTrace}");
        }
        finally
        {
            CompressVideoButton.IsEnabled = true;
            CompressVideoButton.Content = "Compress MP4 Video";
            
            cancellationTokenSource?.Dispose();
            cancellationTokenSource = null;
        }
    }

    private void OnProgressChanged(FileOperationProgress progress)
    {
        Dispatcher.BeginInvoke(() =>
        {
            CompressionProgressBar.Value = progress.Percentage;
        }, System.Windows.Threading.DispatcherPriority.Background);
    }

    private void OnCompressionCompleted(VideoCompressionResult result)
    {
        Dispatcher.InvokeAsync(() =>
        {
            CompressionProgressBar.Value = 100;
            
            if (result.Success)
            {
                var message = $"{result.Message}\n\n" +
                            $"Total videos: {result.TotalVideos}\n" +
                            $"Compressed: {result.CompressedVideos}\n" +
                            $"Skipped: {result.SkippedVideos}\n" +
                            $"Time taken: {result.Duration.TotalSeconds:F2} seconds";
                
                if (result.SkippedFileNames.Any())
                {
                    message += $"\n\nSkipped files:\n{string.Join("\n", result.SkippedFileNames.Take(10))}";
                    if (result.SkippedFileNames.Count > 10)
                    {
                        message += $"\n... and {result.SkippedFileNames.Count - 10} more";
                    }
                }
                
                MessageBoxHelper.ShowSuccess(message, "Compression Completed");
            }
            else
            {
                var message = $"{result.Message}";
                if (result.Errors.Any())
                {
                    message += $"\n\nErrors:\n{string.Join("\n", result.Errors.Take(5))}";
                    if (result.Errors.Count > 5)
                    {
                        message += $"\n... and {result.Errors.Count - 5} more errors";
                    }
                }
                MessageBoxHelper.ShowError(message, "Compression Failed");
            }
            
            CompressionProgressBar.Value = 0;
        }, System.Windows.Threading.DispatcherPriority.Normal);
    }
}
