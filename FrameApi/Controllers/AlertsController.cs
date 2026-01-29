using Microsoft.AspNetCore.Mvc;
using FrameApi.Models;
using FrameApi.Repositories;

namespace FrameApi.Controllers;

[ApiController]
[Route("api/alerts")]
public sealed class AlertsController : ControllerBase
{
    private readonly IAlertRepository _alerts;

    public AlertsController(IAlertRepository alerts)
    {
        _alerts = alerts;
    }

    [HttpGet]
    public ActionResult<IEnumerable<Alert>> GetAlerts()
        => Ok(_alerts.GetAll());
}
