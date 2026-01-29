namespace FrameApi.Models;

public sealed class Alert
{
    public Guid AlertId { get; set; } = Guid.NewGuid();

    public Guid DetectionId { get; set; }

    public DateTime Timestamp { get; set; }  // UTC
    public string FrameUrl { get; set; } = string.Empty;

    public string DetectionType { get; set; } = string.Empty;
    public double Confidence { get; set; }

    public string LicensePlate { get; set; } = string.Empty;

    public string? Location { get; set; }
    public double? Speed { get; set; }

    public string MetadataXml { get; set; } = string.Empty;
}
