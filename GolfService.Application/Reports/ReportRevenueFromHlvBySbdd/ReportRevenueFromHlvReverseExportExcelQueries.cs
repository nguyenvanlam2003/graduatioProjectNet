using AutoMapper;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueFromHlv;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Application.Helper.Common;
using GolfService.Share.MessageContract;
using MassTransit;
using MediatR;

namespace GolfService.Application.Reports.ReportRevenueFromHlvBySbdd;
public class ReportRevenueFromHlvReverseExportExcelQueries : IRequest<CustomReturnDataExcel<List<ReportRevenueFromHlvBySdddReverseDtos>>>
{
    public string topic { get; set; }
    public string by_month_or_precious { get; set; } /* 2025-07 or 2025-Q1 */
    public int id_hlv { get; set; } /* Mã HLV để lọc */
}

public class ReportRevenueFromHlvReverseExportExcelHandler : IRequestHandler<ReportRevenueFromHlvReverseExportExcelQueries, CustomReturnDataExcel<List<ReportRevenueFromHlvBySdddReverseDtos>>>
{
    private readonly IReportRevenueFromHlvRepositories _reportRevenueFromHlvRepositories;
    private readonly TenantProvider _tenantProvider;
    private readonly IMapper _mapper;
    private readonly IBus _bus;
    public ReportRevenueFromHlvReverseExportExcelHandler(IReportRevenueFromHlvRepositories reportRevenueFromHlvRepositories, IBus bus, TenantProvider tenantProvider, IMapper mapper)
    {
        _reportRevenueFromHlvRepositories = reportRevenueFromHlvRepositories;
        _tenantProvider = tenantProvider;
        _mapper = mapper;
        _bus = bus;
    }
    public async Task<CustomReturnDataExcel<List<ReportRevenueFromHlvBySdddReverseDtos>>> Handle(ReportRevenueFromHlvReverseExportExcelQueries request, CancellationToken cancellationToken)
    {
        var result = await _reportRevenueFromHlvRepositories.ExportReportRevenueFromHlvBySdddReverseAsync(
            request.topic,
            request.by_month_or_precious,
            request.id_hlv,
            cancellationToken);
        if(result != null)
        {
            var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);
            var tenant_code = await _tenantProvider.ExcuteGetTenantCode(tenantId, cancellationToken);
            var mapper = _mapper.Map<ReportRevenueFromHlvBySbddReverseMessage>(result);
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
