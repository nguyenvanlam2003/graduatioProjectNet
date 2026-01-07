using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using GolfService.Application.Common.Dtos.Reports.ReportDebits.Requests;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Application.Helpers.Commons;
using GolfService.Share.SeeWork;
using MassTransit;
using MediatR;
using Microsoft.AspNetCore.Http;

namespace GolfService.Application.Reports.ReportDebit.Queries;
public class ExportReportDebitQuery : IRequest<string>
{
    public  ReportDebitFilterDto ReportDebitFilterDto { get; set; }
    public string topic { get; set; }
}
public class ExportReportDebitQueryHandler : IRequestHandler<ExportReportDebitQuery , string>
{
    private readonly IReportDebitRepository _reportDebitRepository;
    private readonly IBus _bus;
    private readonly IHttpContextAccessor _httpContextAccessor;
    public ExportReportDebitQueryHandler (IBus bus,IReportDebitRepository reportDebitRepository,  IHttpContextAccessor httpContextAccessor)
    {
        _bus = bus;
        _reportDebitRepository = reportDebitRepository;
        _httpContextAccessor = httpContextAccessor;
    }
    public async Task<string> Handle (ExportReportDebitQuery request, CancellationToken cancellationToken)
    {
        MetaRespones metaResponse = new MetaRespones();
        // Lấy giá trị header
        var header = GetValueHeader.GetData(_httpContextAccessor.HttpContext.Request);
        // Kiểm tra xem header có null hay không
        if (string.IsNullOrEmpty(header.TenantId))
        {
            bool isLocalhost = _httpContextAccessor.HttpContext.Request.Host.Host.Contains("localhost");
            if (!isLocalhost)
            {
                metaResponse.status_code = 1;
                metaResponse.message = (string.IsNullOrEmpty(header.TenantId) ? "tenant_Id is required." : string.Empty);

                return System.Text.Json.JsonSerializer.Serialize(new
                {

                    meta = metaResponse,
                    data = new List<object>()
                });
            }
        }
        else
        {
            request.ReportDebitFilterDto.tenant_id = string.IsNullOrEmpty(header.TenantId) != true ? int.Parse(header.TenantId) : null;
        }
        var sendEndpoint = await _bus.GetSendEndpoint(new Uri("queue:export_report_excel_template_worker"));
        var message = new RequestReportMessageQueue
        {
            report_type = "debit_report",
            topic = request.topic,
            param= request.ReportDebitFilterDto
        };
        await sendEndpoint.Send(message, cancellationToken);
        var successResponse = new
        {
            meta = new
            {
                status_code = 0,
                message = "Gửi yêu cầu thành công"
            },
            request = request
        };

        return JsonSerializer.Serialize(successResponse);

    }
}
