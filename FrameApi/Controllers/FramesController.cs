using Microsoft.AspNetCore.Mvc;
using FrameApi.Models;
using FrameApi.Services;

namespace FrameApi.Controllers;

[ApiController]
[Route("api/frames")]
public sealed class FramesController : ControllerBase
{
    private readonly IFrameProcessor _processor;

    public FramesController(IFrameProcessor processor)
    {
        _processor = processor;
    }

    [HttpPost]
    public ActionResult<ProcessFrameResult> ReceiveFrame([FromBody] FrameRequest frame, CancellationToken ct)
    {
        if (frame.FrameId == Guid.Empty)
            return BadRequest("frameId must be a valid GUID.");

        if (string.IsNullOrWhiteSpace(frame.FrameUrl))
            return BadRequest("frameUrl is required.");

        var result = _processor.Process(frame, ct);
        Response.Headers["X-Processing-Ms"] = result.ProcessingMs.ToString();
        return Ok(result);
    }
}
