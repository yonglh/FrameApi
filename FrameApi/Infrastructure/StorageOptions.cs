namespace FrameApi.Infrastructure;

public sealed class StorageOptions
{
    public const string SectionName = "Storage";

    /// <summary>
    /// Maximum detections retained in memory (FIFO eviction).
    /// </summary>
    public int MaxDetections { get; set; } = 100_000;

    /// <summary>
    /// Maximum alerts retained in memory (FIFO eviction).
    /// </summary>
    public int MaxAlerts { get; set; } = 50_000;
}
