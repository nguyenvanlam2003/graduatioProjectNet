using MassTransit;
using Microsoft.AspNetCore.Mvc;
using GolfService.Share.MessageContract;
using GolfService.Api.Services;

namespace GolfService.Api.Controllers.Device;

[ApiController]
[Route("api/[controller]")]
public class DeviceController : ControllerBase
{
    private readonly IDeviceService _deviceService;
    private readonly ILogger<DeviceController> _logger;

    public DeviceController(IDeviceService deviceService, ILogger<DeviceController> logger)
    {
        _deviceService = deviceService;
        _logger = logger;
    }

    // POST api/device/faceid
    [HttpPost("faceid")]
    public async Task<IActionResult> PublishFaceIdAsync([FromBody] FaceIdDevicePayloadMessage request)
    {
        if (string.IsNullOrWhiteSpace(request?.DeviceId))
            return BadRequest("DeviceId is required in request body");

        // Ensure Info.DeviceId is synced with root DeviceId
        if (request.Info != null)
            request.Info.DeviceId = request.DeviceId;

        await _deviceService.PublishAsync(request, request.ActionType);
        _logger.LogInformation("Published FaceIdDevicePayloadMessage for DeviceId: {DeviceId}", request.DeviceId);
        return Accepted(new { deviceId = request.DeviceId, action = request.ActionType, status = "published" });
    }

    // POST api/device/open-door
    [HttpPost("open-door")]
    public async Task<IActionResult> PublishOpenDoorAsync([FromBody] DeviceOpenDoorMessage request)
    {
        if (string.IsNullOrWhiteSpace(request?.DeviceId))
            return BadRequest("DeviceId is required in request body");

        // Ensure Info.DeviceId is synced with root DeviceId
        if (request.Info != null)
            request.Info.DeviceId = request.DeviceId;

        await _deviceService.PublishAsync(request, request.Action);
        _logger.LogInformation("Published DeviceOpenDoorMessage for DeviceId: {DeviceId}", request.DeviceId);
        return Accepted(new { deviceId = request.DeviceId, action = request.Action, status = "published" });
    }

    // POST api/device/delete-person
    [HttpPost("delete-person")]
    public async Task<IActionResult> PublishDeletePersonAsync([FromBody] DeviceDeletePersonMessage request)
    {
        if (string.IsNullOrWhiteSpace(request?.DeviceId))
            return BadRequest("DeviceId is required in request body");

        // Ensure Info.DeviceId is synced with root DeviceId
        if (request.Info != null)
            request.Info.DeviceId = request.DeviceId;

        await _deviceService.PublishAsync(request, request.Action);
        _logger.LogInformation("Published DeviceDeletePersonMessage for DeviceId: {DeviceId}", request.DeviceId);
        return Accepted(new { deviceId = request.DeviceId, action = request.Action, status = "published" });
    }

    // POST api/device/edit-person
    [HttpPost("edit-person")]
    public async Task<IActionResult> PublishEditPersonAsync([FromBody] DeviceEditPersonMessage request)
    {
        if (string.IsNullOrWhiteSpace(request?.DeviceId))
            return BadRequest("DeviceId is required in request body");

        // Ensure Info.DeviceId is synced with root DeviceId
        if (request.Info != null)
            request.Info.DeviceId = request.DeviceId;

        await _deviceService.PublishAsync(request, request.Action);
        _logger.LogInformation("Published DeviceEditPersonMessage for DeviceId: {DeviceId}", request.DeviceId);
        return Accepted(new { deviceId = request.DeviceId, action = request.Action, status = "published" });
    }

    // POST api/device/add-access-strategy
    [HttpPost("add-access-strategy")]
    public async Task<IActionResult> PublishAddAccessStrategyAsync([FromBody] DeviceAddAccessStrategyMessage request)
    {
        if (string.IsNullOrWhiteSpace(request?.DeviceId))
            return BadRequest("DeviceId is required in request body");

        await _deviceService.PublishAsync(request, request.Action);
        _logger.LogInformation("Published DeviceAddAccessStrategyMessage for DeviceId: {DeviceId}", request.DeviceId);
        return Accepted(new { deviceId = request.DeviceId, action = request.Action, status = "published" });
    }
}
