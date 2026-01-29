namespace FrameApi.Models;

public sealed class FrameRequest
{
    public Guid FrameId { get; set; }
    public DateTime Timestamp { get; set; }
    public string FrameUrl { get; set; } = string.Empty;
    public int FrameWidth { get; set; }
    public int FrameHeight { get; set; }
    public List<DetectionDto> Detections { get; set; } = new();
}

public sealed class DetectionDto
{
    public string Type { get; set; } = string.Empty;
    public double Confidence { get; set; }
    public double[] BoundingBox { get; set; } = System.Array.Empty<double>();
    public string Metadata { get; set; } = string.Empty;
}
