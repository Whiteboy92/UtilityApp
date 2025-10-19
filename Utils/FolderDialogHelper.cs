namespace UtilityApp.Utils;

public static class FolderDialogHelper
{
    public static string? SelectFolder(string title = "Select Folder")
    {
        var dialog = new FolderBrowserDialog
        {
            Description = title,
            UseDescriptionForTitle = true,
            ShowNewFolderButton = false,
        };

        try
        {
            return dialog.ShowDialog() == DialogResult.OK ? dialog.SelectedPath : null;
        }
        finally
        {
            dialog.Dispose();
        }
    }
}
