using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using GolfService.Application.Common.Dtos.Reports.TotalRevenues;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Application.Helpers.Commons;
using GolfService.Share.SeeWork;
using MassTransit;
using MediatR;
using Microsoft.AspNetCore.Http;

namespace GolfService.Application.Reports.ReportTotalRevenue
{
    public class ExportReportTotalRevenueQuery : IRequest<string>
    {
        public TotalRevenueFilterDto TotalRevenueFilter { get; set; }
        public string topic { get; set; }
    }
    public class ExportReportTotalRevenueQueryHandler : IRequestHandler<ExportReportTotalRevenueQuery, string>
    {
        private readonly IReportTotalRevenueRepositories _reportTotalRevenueRepositories;
        private readonly IBus _bus;
        private readonly IHttpContextAccessor _httpContextAccessor;
        public ExportReportTotalRevenueQueryHandler(IBus bus, IReportTotalRevenueRepositories reportTotalRevenueRepositories, IHttpContextAccessor httpContextAccessor)
        {
            _bus = bus;
            _reportTotalRevenueRepositories = reportTotalRevenueRepositories;
            _httpContextAccessor = httpContextAccessor;
        }
        public async Task<string> Handle(ExportReportTotalRevenueQuery request, CancellationToken cancellationToken)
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
                request.TotalRevenueFilter.tenant_id = string.IsNullOrEmpty(header.TenantId) != true ? int.Parse(header.TenantId) : null;
            }

            var sendEndpoint = await _bus.GetSendEndpoint(new Uri("queue:export_excel_template_worker_flexcel"));
            await sendEndpoint.Send(request, cancellationToken);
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
            //var result = await _reportTotalRevenueRepositories.ExportTotalRevenueReportAsync(request.TotalRevenueFilter, request.topic);
            //return result;
        }
    }
}
