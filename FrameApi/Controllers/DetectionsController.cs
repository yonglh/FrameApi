using Microsoft.AspNetCore.Mvc;
using FrameApi.Models;
using FrameApi.Repositories;

namespace FrameApi.Controllers;

[ApiController]
[Route("api/detections")]
public sealed class DetectionsController : ControllerBase
{
    private readonly IDetectionRepository _detections;

    public DetectionsController(IDetectionRepository detections)
    {
        _detections = detections;
    }

    [HttpGet]
    public ActionResult<IEnumerable<DetectionRecord>> GetDetections()
        => Ok(_detections.GetAll());
}
