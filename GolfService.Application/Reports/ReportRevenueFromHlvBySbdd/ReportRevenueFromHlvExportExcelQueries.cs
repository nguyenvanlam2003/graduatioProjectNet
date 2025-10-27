using AutoMapper;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueFromHlv;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Application.Helper.Common;
using GolfService.Share.MessageContract;
using MassTransit;
using MediatR;

namespace GolfService.Application.Reports.ReportRevenueFromHlvBySbdd;
public class ReportRevenueFromHlvExportExcelQueries : IRequest<CustomReturnDataExcel<List<ReportRevenueFromHvlBySbddDtos>>>
{
    public string topic { get; set; }
    public int year { get; set; }
    public int by_month_or_precious { get; set; } // 1 for month, 2 for quarter
    public int[]? employeeIds { get; set; } // Optional filter by employee IDs
}
public class ReportRevenueFromHlvExportExcelHandler : IRequestHandler<ReportRevenueFromHlvExportExcelQueries, CustomReturnDataExcel<List<ReportRevenueFromHvlBySbddDtos>>>
{
    private readonly IReportRevenueFromHlvRepositories _reportRevenueFromHlvRepositories;
    private readonly IBus _bus;
    private readonly TenantProvider _tenantProvider;
    private readonly IMapper _mapper;
    public ReportRevenueFromHlvExportExcelHandler(IReportRevenueFromHlvRepositories reportRevenueFromHlvRepositories, IBus bus, TenantProvider tenantProvider, IMapper mapper)
    {
        _reportRevenueFromHlvRepositories = reportRevenueFromHlvRepositories;
        _bus = bus;
        _tenantProvider = tenantProvider;
        _mapper = mapper;
    }
    public async Task<CustomReturnDataExcel<List<ReportRevenueFromHvlBySbddDtos>>> Handle(ReportRevenueFromHlvExportExcelQueries request, CancellationToken cancellationToken)
    {
        var result = await _reportRevenueFromHlvRepositories.ExportReportRevenueFromHvlBySbddAsync(
            request.topic,
            request.year,
            request.by_month_or_precious,
            request.employeeIds,
            cancellationToken);
        if(result !=  null)
        {
            var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);
            var tenant_code = await _tenantProvider.ExcuteGetTenantCode(tenantId, cancellationToken);
            var mapper = _mapper.Map<ReportRevenueFromHlvBySbddMessage>(result);
            mapper.topic = request.topic;
            mapper.tenant_code = tenant_code;
            mapper.year = request.year;
            mapper.by_month_or_precious = request.by_month_or_precious;
            mapper.employeeIds = request.employeeIds;
            var sendEndpoint = await _bus.GetSendEndpoint(new Uri("exchange:export_excel_template_worker"));
            await sendEndpoint.Send(mapper, cancellationToken);
        }
        return result;
    }
}
