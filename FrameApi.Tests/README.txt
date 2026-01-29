Tests

This solution includes integration tests that validate the core business logic:
- Alert generation thresholds (strictly greater than threshold).
- Metadata parsing per type (licensePlate/location/speed).
- Duplicate detection rule (< 3 seconds is duplicate, exactly 3 seconds is not).
- Endpoints:
  POST /api/frames, GET /api/detections, GET /api/alerts.

Important note about package versions:
- The test project references Microsoft.AspNetCore.Mvc.Testing as a .NET 10 preview package wildcard.
  If your installed .NET 10 SDK uses a different preview, update the package version to match
  your Microsoft.AspNetCore.App / SDK preview.

Run tests:
- Visual Studio Test Explorer, or
- dotnet test
