using Microsoft.AspNetCore.Mvc.Testing;
using System.Text.Json;

namespace FrameApi.Tests.Integration;

public sealed class CoreBusinessLogicTests
{
    private static object FramePayload(Guid frameId, DateTime timestampUtc, string frameUrl, params object[] detections)
        => new
        {
            frameId,
            timestamp = timestampUtc.ToString("O"),
            frameUrl,
            frameWidth = 500,
            frameHeight = 500,
            detections
        };

    private static object Detection(string type, double confidence, string metadataXml)
        => new
        {
            type,
            confidence,
            boundingBox = new[] { 0.1, 0.2, 0.6, 0.5 },
            metadata = metadataXml
        };

    [Fact]
    //Alert is not generated when confidence is equal to threshold
    public async Task Alert_is_not_generated()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient();

        var frameId = Guid.NewGuid();
        var ts = new DateTime(2025, 7, 7, 14, 20, 30, DateTimeKind.Utc);

        var payload = FramePayload(
            frameId,
            ts,
            "/mnt/storage/test.jpg",
            Detection("RedLightViolation", 0.6, "<RedLightViolation licensePlate=\"B1234XYZ\" location=\"Junction 5\" />")
        );

        var post = await client.PostJson("/api/frames", payload);
        Assert.Equal(0, post.RootElement.GetProperty("alertsGenerated").GetInt32());
        Assert.Equal(1, post.RootElement.GetProperty("detectionsSaved").GetInt32());

        var alerts = await client.GetJson("/api/alerts");
        Assert.Equal(0, alerts.RootElement.GetArrayLength());

        var detections = await client.GetJson("/api/detections");
        Assert.Equal(1, detections.RootElement.GetArrayLength());
    }

    [Fact]
    // Alert is generated when confidence exceeds threshold and metadata is parsed
    public async Task Alert_is_generated()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient();

        var frameId = Guid.NewGuid();
        var ts = new DateTime(2025, 7, 7, 14, 20, 30, DateTimeKind.Utc);

        var payload = FramePayload(
            frameId,
            ts,
            "/mnt/storage/test.jpg",
            Detection("RedLightViolation", 0.61, "<RedLightViolation licensePlate=\"B1234XYZ\" location=\"Junction 5\" />")
        );

        var post = await client.PostJson("/api/frames", payload);
        Assert.Equal(1, post.RootElement.GetProperty("alertsGenerated").GetInt32());
        Assert.Equal(1, post.RootElement.GetProperty("detectionsSaved").GetInt32());

        var alerts = await client.GetJson("/api/alerts");
        Assert.Equal(1, alerts.RootElement.GetArrayLength());

        var alert0 = alerts.RootElement[0];
        Assert.Equal("RedLightViolation", alert0.GetProperty("detectionType").GetString());
        Assert.Equal("B1234XYZ", alert0.GetProperty("licensePlate").GetString());
        Assert.Equal("Junction 5", alert0.GetProperty("location").GetString());
    }

    [Fact]
    // Duplicate detections within 3 sec are discarded
    public async Task Duplicate_detections()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient();

        var url = "/mnt/storage/test.jpg";
        var type = "RedLightViolation";

        var t0 = new DateTime(2025, 7, 7, 14, 0, 0, DateTimeKind.Utc);

        // Frame A at t0 (saved)
        var a = FramePayload(Guid.NewGuid(), t0, url,
            Detection(type, 0.7, "<RedLightViolation licensePlate=\"B1234XYZ\" location=\"Junction 5\" />"));
        var postA = await client.PostJson("/api/frames", a);
        Assert.Equal(1, postA.RootElement.GetProperty("detectionsSaved").GetInt32());

        // Frame B at t0+1s (discarded)
        var b = FramePayload(Guid.NewGuid(), t0.AddSeconds(1), url,
            Detection(type, 0.7, "<RedLightViolation licensePlate=\"B1234XYZ\" location=\"Junction 5\" />"));
        var postB = await client.PostJson("/api/frames", b);
        Assert.Equal(0, postB.RootElement.GetProperty("detectionsSaved").GetInt32());
        Assert.Equal(1, postB.RootElement.GetProperty("detectionsDiscardedAsDuplicate").GetInt32());

        // Frame C at t0+2s (discarded)
        var c = FramePayload(Guid.NewGuid(), t0.AddSeconds(2), url,
            Detection(type, 0.7, "<RedLightViolation licensePlate=\"B1234XYZ\" location=\"Junction 5\" />"));
        var postC = await client.PostJson("/api/frames", c);
        Assert.Equal(0, postC.RootElement.GetProperty("detectionsSaved").GetInt32());
        Assert.Equal(1, postC.RootElement.GetProperty("detectionsDiscardedAsDuplicate").GetInt32());

        // Frame D at t0+3s (NOT duplicate, saved)
        var d = FramePayload(Guid.NewGuid(), t0.AddSeconds(3), url,
            Detection(type, 0.7, "<RedLightViolation licensePlate=\"B1234XYZ\" location=\"Junction 5\" />"));
        var postD = await client.PostJson("/api/frames", d);
        Assert.Equal(1, postD.RootElement.GetProperty("detectionsSaved").GetInt32());

        // Should have only 2 detections persisted
        var detections = await client.GetJson("/api/detections");
        Assert.Equal(2, detections.RootElement.GetArrayLength());
    }

    [Fact]
    // Vehicle overspeeding generates alert above threshold()
    public async Task Vehicle_overspeeding()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient();

        var ts = new DateTime(2025, 7, 7, 14, 30, 0, DateTimeKind.Utc);

        var payload = FramePayload(
            Guid.NewGuid(),
            ts,
            "/mnt/storage/test.jpg",
            Detection("VehicleOverspeeding", 0.76, "<VehicleOverspeeding licensePlate=\"S5678ABC\" speed=\"85\" />")
        );

        var post = await client.PostJson("/api/frames", payload);
        Assert.Equal(1, post.RootElement.GetProperty("alertsGenerated").GetInt32());

        var alerts = await client.GetJson("/api/alerts");
        Assert.True(alerts.RootElement.GetArrayLength() >= 1);

        // Find the overspeeding alert
        JsonElement found = default;
        bool ok = false;
        foreach (var el in alerts.RootElement.EnumerateArray())
        {
            if (el.GetProperty("detectionType").GetString() == "VehicleOverspeeding")
            {
                found = el;
                ok = true;
                break;
            }
        }
        Assert.True(ok);
        Assert.Equal("S5678ABC", found.GetProperty("licensePlate").GetString());
        Assert.Equal(85, found.GetProperty("speed").GetDouble());

        // GET detections should include parsed metadata with speed
        var dets = await client.GetJson("/api/detections");
        Assert.True(dets.RootElement.GetArrayLength() >= 1);

        bool hasSpeedMetadata = false;
        foreach (var d in dets.RootElement.EnumerateArray())
        {
            if (d.GetProperty("type").GetString() == "VehicleOverspeeding")
            {
                var meta = d.GetProperty("metadata");
                if (meta.TryGetProperty("speed", out var speedProp) && speedProp.GetDouble() == 85)
                    hasSpeedMetadata = true;
            }
        }
        Assert.True(hasSpeedMetadata);
    }
}
