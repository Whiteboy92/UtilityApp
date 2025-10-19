namespace UtilityApp.Models;

public class ConversionResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int FilesProcessed { get; set; }
    public int FilesConverted { get; set; }
    public int FilesFailed { get; set; }
    public TimeSpan Duration { get; set; }
    public List<string> Errors { get; set; } = new();
}
