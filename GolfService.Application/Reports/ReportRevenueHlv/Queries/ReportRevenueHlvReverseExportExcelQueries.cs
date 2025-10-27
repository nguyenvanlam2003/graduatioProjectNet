using AutoMapper;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueHLV;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Application.Helper.Common;
using GolfService.Share.MessageContract;
using MassTransit;
using MediatR;

namespace GolfService.Application.Reports.ReportRevenueHlv.Queries;
public class ReportRevenueHlvReverseExportExcelQueries : IRequest<CustomReturnDataExcel<List<ReportRevenueHlvReverseResponse>>>
{
    public string topic { get; set; }
    public string by_month_or_precious { get; set; } /* 2025-07 or 2025-Q1 */
    public int id_hlv { get; set; }
}

public class ReportRevenueHlvReverseHandler : IRequestHandler<ReportRevenueHlvReverseExportExcelQueries, CustomReturnDataExcel<List<ReportRevenueHlvReverseResponse>>>
{
    private readonly IReportRevenueByHLVRepositories _reportRevenueByHLVRepositories;
    private readonly IMapper _mapper;
    private readonly TenantProvider _tenantProvider;
    private readonly IBus _bus;

    public ReportRevenueHlvReverseHandler(IReportRevenueByHLVRepositories reportRevenueByHLVRepositories, IMapper mapper, TenantProvider tenantProvider, IBus bus)
    {
        _reportRevenueByHLVRepositories = reportRevenueByHLVRepositories;
        _mapper = mapper;
        _tenantProvider = tenantProvider;
        _bus = bus;
    }

    public async Task<CustomReturnDataExcel<List<ReportRevenueHlvReverseResponse>>> Handle(ReportRevenueHlvReverseExportExcelQueries request, CancellationToken cancellationToken)
    {
        var result =  await _reportRevenueByHLVRepositories.ReportRevenueByHLVReverseExcelRepositoriesAsync(
            request.topic,
            request.by_month_or_precious,
            request.id_hlv,
            cancellationToken);
        if (result != null)
        {
            var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);
            var tenant_code = await _tenantProvider.ExcuteGetTenantCode(tenantId, cancellationToken);
            var mapper = _mapper.Map<ReportRevenueHLVByCashFlowReverseMessage>(result);
            mapper.topic = request.topic;
            mapper.tenant_code = tenant_code;
            mapper.by_month_or_precious = request.by_month_or_precious;
            mapper.id_hlv = request.id_hlv;
            var sendEndpoint = await _bus.GetSendEndpoint(new Uri("exchange:export_excel_template_worker"));
            await sendEndpoint.Send(mapper, cancellationToken);
        }
            return result;
    }
}
