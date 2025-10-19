using Microsoft.Win32;

namespace UtilityApp.Utils;

public static class FileDialogHelper
{
    public static string? SelectFile(string title = "Select File", string filter = "All Files|*.*")
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = title,
            Filter = filter,
            Multiselect = false,
        };

        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public static string[]? SelectFiles(string title = "Select Files", string filter = "All Files|*.*")
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = title,
            Filter = filter,
            Multiselect = true,
        };

        return dialog.ShowDialog() == true ? dialog.FileNames : null;
    }
}

