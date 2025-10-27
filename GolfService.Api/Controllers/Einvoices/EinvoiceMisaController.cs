using GolfService.Api.Controllers.BaseApi;
using GolfService.Application.Common.Dtos.EInvoices.Viettels;
using GolfService.Application.Einvoices;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Swashbuckle.AspNetCore.Annotations;

namespace GolfService.Api.Controllers.Einvoices
{
    [SwaggerTag("API xuất hóa đơn điện tủ Misa/Viettel")]
    [Route("api/invoice/[controller]")]
    [ApiController]
    public class EinvoiceMisaController : BaseApiController
    {
        [SwaggerOperation(Summary = "Xuất hóa đơn điện tử Viettel", Description = "Xuất 1 hay nhiều hóa đơn điện tử với Viettel")]
        [HttpPost("export-einvoice-viettel")]
        public async Task<IActionResult> ExportEinvoiceViettel([FromBody] ViettelReqDto viettelReqDto, CancellationToken cancellationToken)
        {
            var result = await Mediator.Send(new EinvoiceViettelCommand
            {
                InvoiceIds = viettelReqDto.invoice_ids,
                TypeName = viettelReqDto.type_name,
                TenantId = viettelReqDto.tenant_id,
                CancellationToken = cancellationToken
            }, cancellationToken);
            return Content(result, "application/json");
        }
    }
}
