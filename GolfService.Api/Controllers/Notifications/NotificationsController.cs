using GolfService.Application.Common.Dtos.Notifications;
using GolfService.Application.Common.Interfaces.Notifications;
using GolfService.Infrastructure.Notifications;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace GolfService.Api.Controllers.Notifications
{
    [ApiController]
    [Route("api/[controller]")]
    public class NotificationsController : ControllerBase
    {
        private readonly INotificationService _service;
        public NotificationsController(INotificationService service) => _service = service;

        private static object SuccessMeta() => new { status_code = 0, message = "Successfully" };
        private static object ErrorMeta(int code, string msg) => new { status_code = code, message = msg };
        private static IActionResult WrapOk(object payload) =>
            new OkObjectResult(new { meta = SuccessMeta(), data = new[] { payload } });
        private static IActionResult WrapError(int code, string msg) =>
            new ObjectResult(new { meta = ErrorMeta(code, msg), data = Array.Empty<object>() })
            {
                StatusCode = code == 404 ? StatusCodes.Status404NotFound :
                             code == 400 ? StatusCodes.Status400BadRequest :
                             StatusCodes.Status500InternalServerError
            };

        [HttpGet]
        [SwaggerOperation(Summary = "Lấy chi tiết thông báo của tất cả hội viên hoặc một hội viên cụ thể theo MemberID", Description = "")]
        public async Task<IActionResult> List([FromQuery] uint? memberId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        {
            try
            {
                var result = await _service.ListAsync(new NotificationListQuery
                {
                    MemberId = memberId ?? 0,
                    Page = page,
                    PageSize = pageSize
                }, ct);
                return WrapOk(result);
            }
            catch (Exception ex)
            {
                return WrapError(500, ex.Message);
            }
        }

        [HttpGet("{id:long}")]
        [SwaggerOperation(Summary = "Lấy chi tiết thông báo của một ID", Description = "")]
        public async Task<IActionResult> Detail([FromRoute] long id, [FromQuery] uint? memberId, CancellationToken ct = default)
        {
            try
            {
                var detail = await _service.GetDetailAsync((ulong)id, memberId ?? 0, ct);
                if (detail == null) return WrapError(404, "Not found");
                return WrapOk(detail);
            }
            catch (Exception ex)
            {
                return WrapError(500, ex.Message);
            }
        }

        [HttpPatch("{id:long}/read")]
        [SwaggerOperation(Summary = "Chỉnh sửa trạng thái Đã đọc của một thông báo", Description = "")]
        public async Task<IActionResult> MarkRead([FromRoute] long id, [FromQuery] uint? memberId, CancellationToken ct = default)
        {
            try
            {
                bool ok = (memberId.HasValue && memberId.Value > 0)
                    ? await _service.MarkReadAsync((ulong)id, memberId.Value, ct)
                    : await _service.MarkReadByMemberNotificationRowAsync((ulong)id, ct);

                if (!ok) return WrapError(404, "Not found");
                return WrapOk(new { success = true });
            }
            catch (Exception ex)
            {
                return WrapError(500, ex.Message);
            }
        }

        [HttpPost("send")]
        [SwaggerOperation(Summary = "Gửi thông báo đến một hội viên", Description = "")]
        public async Task<IActionResult> Send([FromBody] CreateNotificationRequest req, CancellationToken ct = default)
        {
            if (req.SubjectId == 0)
                return WrapError(400, "subjectId (member) is required and must be > 0.");

            if (string.IsNullOrWhiteSpace(req.Title) || string.IsNullOrWhiteSpace(req.Body))
                return WrapError(400, "Title and Body are required.");

            try
            {
                var idVal = await _service.CreateAndSendAsync(req, ct);
                var detail = await _service.GetDetailAsync(idVal, req.SubjectId, ct);
                return WrapOk(new { id = idVal, detail });
            }
            catch (Exception ex)
            {
                return WrapError(500, ex.Message);
            }
        }

        // ========================
        // NEW FEATURE 1: Đăng ký device token vào topic
        // ========================
        [HttpPost("register-device")]
        [SwaggerOperation(Summary = "Đăng ký device token để subscribe vào topic", Description = "Dùng cho Web hoặc App nếu muốn BE quản lý subscription")]
        public async Task<IActionResult> RegisterDevice([FromBody] RegisterDeviceTokenRequest req, CancellationToken ct = default)
        {
            if (req.MemberId == 0 || req.TenantId == 0 || string.IsNullOrWhiteSpace(req.DeviceToken))
                return WrapError(400, "TenantId, MemberId và DeviceToken đều là bắt buộc.");

            try
            {
                var ok = await _service.RegisterDeviceTokenAsync(req, ct);
                if (!ok) return WrapError(500, "Subscribe token vào topic thất bại.");
                return WrapOk(new { success = true });
            }
            catch (Exception ex)
            {
                return WrapError(500, ex.Message);
            }
        }

        // ========================
        // NEW FEATURE 2: Trả topic string cho client
        // ========================
        [HttpGet("topic")]
        [SwaggerOperation(Summary = "Trả về topic string cho một hội viên", Description = "Dùng cho App để tự subscribe")]
        public async Task<IActionResult> GetTopic([FromQuery] uint tenantId, [FromQuery] uint memberId, CancellationToken ct = default)
        {
            if (tenantId == 0 || memberId == 0)
                return WrapError(400, "TenantId và MemberId đều là bắt buộc.");

            try
            {
                if (_service is FirebaseNotificationService fcmService)
                {
                    var topic = await fcmService.BuildTopicAsync(tenantId, memberId, ct);
                    return WrapOk(new { topic });
                }
                return WrapError(500, "Service không hỗ trợ build topic.");
            }
            catch (Exception ex)
            {
                return WrapError(500, ex.Message);
            }
        }
    }
}
