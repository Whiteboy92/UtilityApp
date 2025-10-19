using System.Windows.Controls;
using System.Windows;
using UtilityApp.Utils;
using System.IO;

namespace UtilityApp.Views.MoveFixedFiles;

public partial class MoveFixedFilesView : System.Windows.Controls.UserControl
{
    private const string SourceFolder = @"C:\Whiteboy\Playlist";
    private const string DestinationFolder = @"C:\Whiteboy\Admin\Music Mp3";

    public MoveFixedFilesView()
    {
        InitializeComponent();
        
        // Wire up button click event
        MoveFixedFilesButton.Click += OnMoveFixedFilesButtonClick;
    }

    private async void OnMoveFixedFilesButtonClick(object sender, RoutedEventArgs e)
    {
        try
        {
            // Disable button during operation
            MoveFixedFilesButton.IsEnabled = false;
            MoveFixedFilesButton.Content = "Moving Files...";
            MoveProgressBar.Value = 0;

            // Check if source folder exists
            if (!Directory.Exists(SourceFolder))
            {
                MessageBoxHelper.ShowWarning($"Source folder does not exist:\n{SourceFolder}");
                return;
            }

            // Create destination folder if it doesn't exist
            if (!Directory.Exists(DestinationFolder))
            {
                Directory.CreateDirectory(DestinationFolder);
            }

            // Get all .mp3 files from the source folder (no subfolders)
            var mp3Files = Directory.GetFiles(SourceFolder, "*.mp3", SearchOption.TopDirectoryOnly);

            if (mp3Files.Length == 0)
            {
                MessageBoxHelper.ShowWarning("No .mp3 files found in the Playlist folder.");
                return;
            }

            // Move files with progress tracking
            int movedCount = 0;
            int totalFiles = mp3Files.Length;
            List<string> errors = new List<string>();

            await Task.Run(() =>
            {
                for (int i = 0; i < mp3Files.Length; i++)
                {
                    try
                    {
                        string sourceFile = mp3Files[i];
                        string fileName = Path.GetFileName(sourceFile);
                        string destinationFile = Path.Combine(DestinationFolder, fileName);

                        // Handle duplicate file names
                        if (File.Exists(destinationFile))
                        {
                            string nameWithoutExt = Path.GetFileNameWithoutExtension(fileName);
                            string extension = Path.GetExtension(fileName);
                            int counter = 1;

                            while (File.Exists(destinationFile))
                            {
                                destinationFile = Path.Combine(DestinationFolder, $"{nameWithoutExt}_{counter}{extension}");
                                counter++;
                            }
                        }

                        // Move the file
                        File.Move(sourceFile, destinationFile);
                        movedCount++;

                        // Update progress on UI thread
                        Dispatcher.Invoke(() =>
                        {
                            MoveProgressBar.Value = ((i + 1) * 100.0) / totalFiles;
                        });
                    }
                    catch (Exception ex)
                    {
                        errors.Add($"{Path.GetFileName(mp3Files[i])}: {ex.Message}");
                    }
                }
            });

            // Show results
            if (errors.Count > 0)
            {
                string errorMessage = $"Moved {movedCount} of {totalFiles} files.\n\nErrors:\n" + string.Join("\n", errors.Take(5));
                if (errors.Count > 5)
                {
                    errorMessage += $"\n... and {errors.Count - 5} more errors.";
                }
                MessageBoxHelper.ShowWarning(errorMessage);
            }
            else
            {
                // Only tag files if all files were moved successfully
                MoveFixedFilesButton.Content = "Tagging Files...";
                await TagMusicFiles();
                
                MessageBoxHelper.ShowSuccess($"Successfully moved and tagged {movedCount} .mp3 file(s)\n\nFrom: {SourceFolder}\nTo: {DestinationFolder}", "Move Completed");
            }

            MoveProgressBar.Value = 0;
        }
        catch (Exception ex)
        {
            MessageBoxHelper.ShowError($"An unexpected error occurred: {ex.Message}");
        }
        finally
        {
            // Re-enable button
            MoveFixedFilesButton.IsEnabled = true;
            MoveFixedFilesButton.Content = "Move Fixed Files";
        }
    }

    private async Task TagMusicFiles()
    {
        await Task.Run(() =>
        {
            try
            {
                // Get all mp3 files from the destination folder
                var mp3Files = Directory.GetFiles(DestinationFolder, "*.mp3", SearchOption.TopDirectoryOnly);

                if (mp3Files.Length == 0)
                    return;

                // Create a list to store file info with artist names
                var fileInfoList = new List<(string FilePath, string ArtistName)>();

                // Read artist names from each file
                foreach (var filePath in mp3Files)
                {
                    try
                    {
                        using var file = TagLib.File.Create(filePath);
                        string artistName = file.Tag.FirstPerformer ?? file.Tag.FirstAlbumArtist ?? "";
                        fileInfoList.Add((filePath, artistName));
                    }
                    catch
                    {
                        fileInfoList.Add((filePath, Path.GetFileNameWithoutExtension(filePath)));
                    }
                }

                // Sort by artist name alphabetically
                var sortedFiles = fileInfoList.OrderBy(x => x.ArtistName, StringComparer.OrdinalIgnoreCase).ToList();

                // Tag files with track numbers and album
                int trackNumber = 1;
                int totalTracks = sortedFiles.Count;

                foreach (var fileInfo in sortedFiles)
                {
                    try
                    {
                        using var file = TagLib.File.Create(fileInfo.FilePath);
                        file.Tag.Track = (uint)trackNumber;
                        file.Tag.TrackCount = (uint)totalTracks;
                        file.Tag.Album = "MyMusic";
                        file.Save();

                        trackNumber++;

                        // Update progress on UI thread
                        Dispatcher.Invoke(() =>
                        {
                            MoveProgressBar.Value = (trackNumber - 1) * 100.0 / totalTracks;
                        });
                    }
                    catch
                    {
                        // Skip files that can't be tagged
                        trackNumber++;
                    }
                }
            }
            catch
            {
                // Silently fail if tagging doesn't work - files are already moved
            }
        });
    }
}


