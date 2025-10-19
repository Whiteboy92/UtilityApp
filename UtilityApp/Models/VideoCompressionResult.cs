namespace UtilityApp.Models;

public class VideoCompressionResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int TotalVideos { get; set; }
    public int CompressedVideos { get; set; }
    public int SkippedVideos { get; set; }
    public int FailedVideos { get; set; }
    public TimeSpan Duration { get; set; }
    public List<string> SkippedFileNames { get; set; } = new();
    public List<string> Errors { get; set; } = new();
}

