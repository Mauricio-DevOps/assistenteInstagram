namespace AssistenteInstagram.Infrastructure.Options;

public class MediaAnalysisOptions
{
    public string WatchFolder { get; set; } = string.Empty;
    public string CompletedFolder { get; set; } = string.Empty;
    public string FailedFolder { get; set; } = string.Empty;
    public string[] SupportedExtensions { get; set; } = new[] { ".jpg", ".jpeg", ".png" };
}
