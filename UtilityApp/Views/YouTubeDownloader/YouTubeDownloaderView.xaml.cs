using System.Windows;
using UtilityApp.Services;
using UtilityApp.Utils;
using UtilityApp.Models;

namespace UtilityApp.Views.YouTubeDownloader;

public partial class YouTubeDownloaderView
{
    private readonly YouTubeDownloaderService youtubeService;
    private readonly FileFixerService fileFixerService;
    private CancellationTokenSource? cancellationTokenSource;
    private readonly AppSettings appSettings;

    public YouTubeDownloaderView()
    {
        InitializeComponent();
        youtubeService = new YouTubeDownloaderService();
        fileFixerService = new FileFixerService();
        
        appSettings = AppSettings.Load();
        
        youtubeService.ProgressChanged += OnProgressChanged;
        youtubeService.DownloadCompleted += OnDownloadCompleted;
        
        fileFixerService.ProgressChanged += OnFileFixProgressChanged;
        
        DownloadPlaylistButton.Click += OnDownloadPlaylistButtonClick;
    }

    private async void OnDownloadPlaylistButtonClick(object sender, RoutedEventArgs e)
    {
        try
        {
            var songCount = InputDialogHelper.ShowNumberInputDialog(
                "Download Songs", 
                "How many songs to download?",
                1, 999,
                appSettings.LastDownloadedSong);

            if (!songCount.HasValue)
            {
                return;
            }

            DownloadPlaylistButton.IsEnabled = false;
            DownloadPlaylistButton.Content = "Downloading...";
            DownloadProgressBar.Value = 0;

            cancellationTokenSource = new CancellationTokenSource();

            await Task.Run(async () =>
            {
                await youtubeService.DownloadPlaylistAsync(songCount.Value, cancellationTokenSource.Token);
            });
        }
        catch (OperationCanceledException)
        {
            // User cancelled - no message needed
        }
        catch (Exception ex)
        {
            MessageBoxHelper.ShowError($"An unexpected error occurred: {ex.Message}");
        }
        finally
        {
            await Dispatcher.InvokeAsync(() =>
            {
                DownloadPlaylistButton.IsEnabled = true;
                DownloadPlaylistButton.Content = "Download YouTube Playlist";
            });
            
            cancellationTokenSource?.Dispose();
            cancellationTokenSource = null;
        }
    }

    private void OnProgressChanged(FileOperationProgress progress)
    {
        Dispatcher.BeginInvoke(() =>
        {
            DownloadProgressBar.Value = progress.Percentage;
        }, System.Windows.Threading.DispatcherPriority.Background);
    }

    private void OnFileFixProgressChanged(FileOperationProgress progress)
    {
        Dispatcher.BeginInvoke(() =>
        {
            DownloadProgressBar.Value = progress.Percentage;
        }, System.Windows.Threading.DispatcherPriority.Background);
    }

    private async void OnDownloadCompleted(YouTubeDownloadResult result)
    {
        try
        {
            await Dispatcher.InvokeAsync(async () =>
            {
                try
                {
                    if (result.Success)
                    {
                        var lastSongText = $"Last: {result.LastDownloadedSong}";
                    
                        appSettings.LastDownloadedSong = lastSongText;
                        appSettings.Save();

                        DownloadPlaylistButton.Content = "Fixing Names & Tags...";
                        DownloadProgressBar.Value = 0;
                    
                        try
                        {
                            var fixResult = await Task.Run(() => fileFixerService.FixFilesAsync(CancellationToken.None));
                        
                            var message = $"✅ Download Completed!\n" +
                                          $"Total videos: {result.TotalVideos}\n" +
                                          $"Downloaded: {result.DownloadedVideos}\n" +
                                          $"Failed: {result.FailedVideos}\n" +
                                          $"Download time: {result.Duration.TotalSeconds:F2}s\n\n" +
                                          $"✅ Files Fixed & Tagged!\n" +
                                          $"Fixed: {fixResult.FixedFiles}\n" +
                                          $"Skipped: {fixResult.SkippedFiles}\n" +
                                          $"Fix time: {fixResult.Duration.TotalSeconds:F2}s\n\n" +
                                          $"First downloaded: {result.LastDownloadedSong}";
                        
                            if (fixResult.Errors.Any())
                            {
                                message += $"\n\n⚠️ Some errors during fixing:\n{string.Join("\n", fixResult.Errors.Take(3))}";
                                if (fixResult.Errors.Count > 3)
                                {
                                    message += $"\n... and {fixResult.Errors.Count - 3} more";
                                }
                            }
                        
                            MessageBoxHelper.ShowSuccess(message, "Download & Fix Completed");
                        }
                        catch (Exception ex)
                        {
                            var message = $"✅ Download completed successfully!\n" +
                                          $"Downloaded: {result.DownloadedVideos} of {result.TotalVideos}\n\n" +
                                          $"❌ File fixing failed:\n{ex.Message}";
                        
                            MessageBoxHelper.ShowWarning(message, "Download OK, Fixing Failed");
                        }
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
                        MessageBoxHelper.ShowError(message, "Download Failed");
                    }
                
                    DownloadProgressBar.Value = 0;
                }
                finally
                {
                    DownloadPlaylistButton.IsEnabled = true;
                    DownloadPlaylistButton.Content = "Download YouTube Playlist";
                }
            }, System.Windows.Threading.DispatcherPriority.Normal);
        }
        catch (Exception ex)
        {
            await Dispatcher.InvokeAsync(() =>
            {
                MessageBoxHelper.ShowError($"An unexpected error occurred: {ex.Message}");
                DownloadPlaylistButton.IsEnabled = true;
                DownloadPlaylistButton.Content = "Download YouTube Playlist";
                DownloadProgressBar.Value = 0;
            });
        }
    }
}
