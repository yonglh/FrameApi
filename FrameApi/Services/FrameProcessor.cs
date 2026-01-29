using System.Globalization;
using System.Xml;
using FrameApi.Infrastructure;
using FrameApi.Models;
using FrameApi.Repositories;
using Microsoft.Extensions.Logging;

namespace FrameApi.Services;

public interface IFrameProcessor
{
    ProcessFrameResult Process(FrameRequest frame, CancellationToken ct);
}

public sealed class FrameProcessor : IFrameProcessor
{
    private readonly IDetectionRepository _detections;
    private readonly IAlertRepository _alerts;
    private readonly ILogger<FrameProcessor> _logger;

    private static readonly Dictionary<string, double> Thresholds = new(StringComparer.OrdinalIgnoreCase)
    {
        ["RedLightViolation"] = 0.6,
        ["VehicleOverspeeding"] = 0.75,
        ["UnauthorizedVehicle"] = 0.9,
    };

    public FrameProcessor(IDetectionRepository detections, IAlertRepository alerts, ILogger<FrameProcessor> logger)
    {
        _detections = detections;
        _alerts = alerts;
        _logger = logger;
    }

    public ProcessFrameResult Process(FrameRequest frame, CancellationToken ct)
    {
        var sw = ValueStopwatch.StartNew();

        var frameTsUtc = frame.Timestamp.ToUniversalTime();
        var frameUrl = frame.FrameUrl ?? string.Empty;

        var result = new ProcessFrameResult { FrameId = frame.FrameId };

        var detections = frame.Detections;
        for (int i = 0; i < detections.Count; i++)
        {
            ct.ThrowIfCancellationRequested();

            var det = detections[i];
            var type = det.Type ?? string.Empty;

            var parsed = MetadataParser.TryParse(type, det.Metadata);

            var record = new DetectionRecord
            {
                Timestamp = frameTsUtc,
                FrameUrl = frameUrl,
                Type = type,
                Confidence = det.Confidence,
                BoundingBox = det.BoundingBox ?? Array.Empty<double>(),
                MetadataXml = det.Metadata ?? string.Empty,
                Metadata = parsed.Metadata
            };

            if (!_detections.TryAdd(record))
            {
                result.DetectionsDiscardedAsDuplicate++;
                continue;
            }

            result.DetectionsSaved++;

            if (!Thresholds.TryGetValue(type, out var threshold))
                continue;

            if (record.Confidence <= threshold)
                continue;

            if (string.IsNullOrWhiteSpace(parsed.LicensePlate))
                continue;

            var alert = new Alert
            {
                DetectionId = record.DetectionId,
                Timestamp = record.Timestamp,
                FrameUrl = record.FrameUrl,
                DetectionType = type,
                Confidence = record.Confidence,
                LicensePlate = parsed.LicensePlate!,
                Location = parsed.Location,
                Speed = parsed.Speed,
                MetadataXml = record.MetadataXml
            };

            _alerts.Add(alert);
            result.AlertsGenerated++;
        }

        result.ProcessingMs = (int)Math.Ceiling(sw.Elapsed.TotalMilliseconds);

        if (result.ProcessingMs > 500)
        {
            _logger.LogWarning("ReceiveFrame processing time exceeded 500ms: {ProcessingMs}ms, detections={DetectionsSaved}, dupDiscarded={Dup}",
                result.ProcessingMs, result.DetectionsSaved, result.DetectionsDiscardedAsDuplicate);
        }

        return result;
    }

    private static class MetadataParser
    {
        public static ParsedMetadata TryParse(string type, string? xml)
        {
            var parsed = new ParsedMetadata();

            if (string.IsNullOrWhiteSpace(xml))
                return parsed;

            try
            {
                using var reader = XmlReader.Create(new System.IO.StringReader(xml.Trim()), new XmlReaderSettings
                {
                    DtdProcessing = DtdProcessing.Prohibit,
                    IgnoreComments = true,
                    IgnoreWhitespace = true
                });

                reader.MoveToContent();

                if (!string.Equals(reader.Name, type, StringComparison.Ordinal))
                    return parsed;

                var dict = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

                var licensePlate = reader.GetAttribute("licensePlate");
                if (!string.IsNullOrWhiteSpace(licensePlate))
                {
                    parsed.LicensePlate = licensePlate;
                    dict["licensePlate"] = licensePlate;
                }

                var location = reader.GetAttribute("location");
                var speedStr = reader.GetAttribute("speed");

                if (type.Equals("VehicleOverspeeding", StringComparison.OrdinalIgnoreCase))
                {
                    if (!string.IsNullOrWhiteSpace(speedStr) &&
                        double.TryParse(speedStr, NumberStyles.Float, CultureInfo.InvariantCulture, out var speed))
                    {
                        parsed.Speed = speed;
                        dict["speed"] = speed;
                    }
                }
                else
                {
                    if (!string.IsNullOrWhiteSpace(location))
                    {
                        parsed.Location = location;
                        dict["location"] = location;
                    }
                }

                parsed.Metadata = dict;
                return parsed;
            }
            catch
            {
                return parsed;
            }
        }
    }

    private sealed class ParsedMetadata
    {
        public string? LicensePlate { get; set; }
        public string? Location { get; set; }
        public double? Speed { get; set; }
        public Dictionary<string, object?> Metadata { get; set; } = new();
    }
}

public sealed class ProcessFrameResult
{
    public Guid FrameId { get; set; }
    public int DetectionsSaved { get; set; }
    public int DetectionsDiscardedAsDuplicate { get; set; }
    public int AlertsGenerated { get; set; }
    public int ProcessingMs { get; set; }
}
