namespace UtilityApp.Models;

public class FileOperationProgress
{
    public int CurrentFile { get; set; }
    public int TotalFiles { get; set; }
    public string CurrentFileName { get; set; } = string.Empty;
    public double Percentage => TotalFiles > 0 ? (double)CurrentFile / TotalFiles * 100 : 0;
}
