namespace UtilityApp.Models;

public class YouTubeDownloadResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int TotalVideos { get; set; }
    public int DownloadedVideos { get; set; }
    public int FailedVideos { get; set; }
    public TimeSpan Duration { get; set; }
    public string LastDownloadedSong { get; set; } = string.Empty;
    public List<string> Errors { get; set; } = new();
}

