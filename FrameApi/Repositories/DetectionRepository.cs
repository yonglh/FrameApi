using System.Collections.Concurrent;
using FrameApi.Infrastructure;
using FrameApi.Models;
using Microsoft.Extensions.Options;

namespace FrameApi.Repositories;

public interface IDetectionRepository
{
    bool TryAdd(DetectionRecord detection);
    IReadOnlyCollection<DetectionRecord> GetAll();
}

public sealed class InMemoryDetectionRepository : IDetectionRepository
{
    private readonly int _maxDetections;

    private readonly ConcurrentDictionary<Guid, DetectionRecord> _store = new();
    private readonly ConcurrentQueue<Guid> _order = new();

    // Fast dedup key: (frameUrl|type) -> most recent saved detection timestamp
    private readonly ConcurrentDictionary<string, DateTime> _latestTimestampByKey = new(StringComparer.Ordinal);

    public InMemoryDetectionRepository(IOptions<StorageOptions> options)
    {
        _maxDetections = Math.Max(1_000, options.Value.MaxDetections);
    }

    public bool TryAdd(DetectionRecord detection)
    {
        var key = MakeKey(detection.FrameUrl, detection.Type);

        if (_latestTimestampByKey.TryGetValue(key, out var latestTs))
        {
            var delta = (detection.Timestamp - latestTs).Duration();

            // "Within 3 seconds" is treated as strictly less than 3 seconds.
            // Exactly 3 seconds is NOT within the window (per example).
            if (delta < TimeSpan.FromSeconds(3))
                return false;
        }

        if (!_store.TryAdd(detection.DetectionId, detection))
            return false;

        _order.Enqueue(detection.DetectionId);
        _latestTimestampByKey.AddOrUpdate(key, detection.Timestamp, (_, __) => detection.Timestamp);

        EvictIfNeeded();
        return true;
    }

    public IReadOnlyCollection<DetectionRecord> GetAll()
        => _store.Values.OrderByDescending(d => d.Timestamp).ToArray();

    private void EvictIfNeeded()
    {
        while (_store.Count > _maxDetections && _order.TryDequeue(out var oldestId))
        {
            _store.TryRemove(oldestId, out _);
            // Note: _latestTimestampByKey is not rewound on eviction.
        }
    }

    private static string MakeKey(string frameUrl, string type)
        => $"{frameUrl}||{type}";
}
