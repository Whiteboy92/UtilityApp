using System.Windows;

namespace UtilityApp.Utils;

public static class FolderDialogHelper
{
    public static string? SelectFolder(string title = "Select Folder")
    {
        // Using WPF's built-in folder selection
        var dialog = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = title,
            UseDescriptionForTitle = true,
            ShowNewFolderButton = false,
        };

        try
        {
            return dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK ? dialog.SelectedPath : null;
        }
        finally
        {
            dialog.Dispose();
        }
    }
}
