namespace FrameApi.Models;

/// <summary>
/// Persisted detection record (deduplicated).
/// </summary>
public sealed class DetectionRecord
{
    public Guid DetectionId { get; set; } = Guid.NewGuid();

    public DateTime Timestamp { get; set; }  // UTC
    public string FrameUrl { get; set; } = string.Empty;

    public string Type { get; set; } = string.Empty;
    public double Confidence { get; set; }
    public double[] BoundingBox { get; set; } = System.Array.Empty<double>();

    // Raw XML metadata for traceability
    public string MetadataXml { get; set; } = string.Empty;

    // Parsed metadata (shape varies by Type)
    public Dictionary<string, object?> Metadata { get; set; } = new();
}
