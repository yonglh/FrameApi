using System.Collections.Concurrent;
using FrameApi.Infrastructure;
using FrameApi.Models;
using Microsoft.Extensions.Options;

namespace FrameApi.Repositories;

public interface IAlertRepository
{
    void Add(Alert alert);
    IReadOnlyCollection<Alert> GetAll();
}

public sealed class InMemoryAlertRepository : IAlertRepository
{
    private readonly int _maxAlerts;

    private readonly ConcurrentDictionary<Guid, Alert> _store = new();
    private readonly ConcurrentQueue<Guid> _order = new();

    public InMemoryAlertRepository(IOptions<StorageOptions> options)
    {
        _maxAlerts = Math.Max(1_000, options.Value.MaxAlerts);
    }

    public void Add(Alert alert)
    {
        if (_store.TryAdd(alert.AlertId, alert))
        {
            _order.Enqueue(alert.AlertId);
            EvictIfNeeded();
        }
    }

    public IReadOnlyCollection<Alert> GetAll()
        => _store.Values.OrderByDescending(a => a.Timestamp).ToArray();

    private void EvictIfNeeded()
    {
        while (_store.Count > _maxAlerts && _order.TryDequeue(out var oldestId))
        {
            _store.TryRemove(oldestId, out _);
        }
    }
}
