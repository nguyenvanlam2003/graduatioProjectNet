using GolfService.Api.Controllers.BaseApi;
using GolfService.Application.Einvoices;
using GolfService.Application.Helpers.Commons;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace GolfService.Api.Controllers.Einvoices;
[Route("api/invoice/[controller]")]
[ApiController]
public class EinvoiceBkavController : BaseApiController
{
    [HttpPost("ExportEinvoicBkav")]
    public async Task<IActionResult> ExportEinvoiceBkav([FromBody] Infrastructure.Dtos.Bkav.EinvoiceBkavDto einvoiceBkavDto, CancellationToken cancellationToken)
    {
        try
        {
            // Lấy giá trị header
            //var header = GetValueHeader.GetData(Request);
            //var tenantId = header.TenantId;
            //var userId = header.UserId;
            //if (!string.IsNullOrEmpty(tenantId))
            //{
            //    einvoiceBkavDto.tenant_id = int.Parse(tenantId);
            //}
            //Console.WriteLine("tenant_id " + einvoiceBkavDto.tenant_id);
            //if (string.IsNullOrEmpty(tenantId) || string.IsNullOrEmpty(userId))
            //{
            //    // Trả về lỗi nếu tenant_id hoặc user_id không được cung cấp
            //    string errorTennatId = string.IsNullOrEmpty(tenantId) ? "tenant_Id is required." : "";
            //    string errorUserId = string.IsNullOrEmpty(userId) ? "user_Id is required." : "";
            //    bool isLocalhost = HttpContext.Request.Host.Host == "localhost";
            //    if (!isLocalhost)
            //    {
            //        return BadRequest(new
            //        {

            //            meta = new
            //            {
            //                status_code = 1,
            //                message = errorTennatId + " " + errorUserId,

            //            },
            //            data = new List<object>()
            //        });
            //    }
            //}
            var result = await Mediator.Send(new EinvoiceBkavCommand
            {
                EinvoiceBkav = einvoiceBkavDto,
                cancellationToken = cancellationToken
            }, cancellationToken);
            return Content(result, "application/json");
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Error creating post ");
            return StatusCode(StatusCodes.Status500InternalServerError, ex.Message);
        }
    }
}
