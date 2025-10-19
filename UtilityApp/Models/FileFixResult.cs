namespace UtilityApp.Models;

public class FileFixResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int TotalFiles { get; set; }
    public int FixedFiles { get; set; }
    public int SkippedFiles { get; set; }
    public TimeSpan Duration { get; set; }
    public List<string> SkippedFileNames { get; set; } = new();
    public List<string> Errors { get; set; } = new();
}

