using System.Windows.Controls;
using System.Windows;
using UtilityApp.Services;
using UtilityApp.Utils;
using UtilityApp.Models;

namespace UtilityApp.Views.HeicConverter;

public partial class HeicConverterView : System.Windows.Controls.UserControl
{
    private readonly HeicConverterService heicConverterService;

    public HeicConverterView()
    {
        InitializeComponent();
        heicConverterService = new HeicConverterService();
        
        // Subscribe to events
        heicConverterService.ProgressChanged += OnProgressChanged;
        heicConverterService.ConversionCompleted += OnConversionCompleted;
        
        // Wire up button click event
        ConvertHeicButton.Click += OnConvertHeicButtonClick;
    }

    private async void OnConvertHeicButtonClick(object sender, RoutedEventArgs e)
    {
        try
        {
            // Disable button during operation
            ConvertHeicButton.IsEnabled = false;
            ConvertHeicButton.Content = "Converting...";
            ConversionProgressBar.Value = 0;

            // Select folder
            var selectedFolder = FolderDialogHelper.SelectFolder("Select folder containing HEIC files");
            if (string.IsNullOrEmpty(selectedFolder))
            {
                return;
            }

            // Start conversion
            await heicConverterService.ConvertHeicToPngAsync(selectedFolder);
        }
        catch (Exception ex)
        {
            MessageBoxHelper.ShowError($"An unexpected error occurred: {ex.Message}");
        }
        finally
        {
            // Re-enable button
            ConvertHeicButton.IsEnabled = true;
            ConvertHeicButton.Content = "Convert Heic to PNG";
        }
    }

    private void OnProgressChanged(FileOperationProgress progress)
    {
        // Update progress bar on UI thread
        Dispatcher.Invoke(() =>
        {
            ConversionProgressBar.Value = progress.Percentage;
        });
    }

    private void OnConversionCompleted(ConversionResult result)
    {
        // Show result on UI thread
        Dispatcher.Invoke(() =>
        {
            ConversionProgressBar.Value = 100;
            
            if (result.Success)
            {
                var message = $"{result.Message}\n\n" +
                            $"Files processed: {result.FilesProcessed}\n" +
                            $"Files converted: {result.FilesConverted}\n" +
                            $"Files failed: {result.FilesFailed}\n" +
                            $"Time taken: {result.Duration.TotalSeconds:F2} seconds";
                
                MessageBoxHelper.ShowSuccess(message, "Conversion Completed");
            }
            else
            {
                var message = $"{result.Message}";
                if (result.Errors.Any())
                {
                    message += $"\n\nErrors:\n{string.Join("\n", result.Errors)}";
                }
                MessageBoxHelper.ShowError(message, "Conversion Failed");
            }

            ConversionProgressBar.Value = 0;
        });
    }
}
