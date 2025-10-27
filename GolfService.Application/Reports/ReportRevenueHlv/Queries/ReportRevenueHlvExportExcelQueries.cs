using AutoMapper;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueHLV;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Application.Helper.Common;
using GolfService.Share.MessageContract;
using MassTransit;
using MediatR;

namespace GolfService.Application.Reports.ReportRevenueHlv.Queries;
public class ReportRevenueHlvExportExcelQueries : IRequest<CustomReturnDataExcel<List<ReportRevenueHlvResponse>>>
{
    public string topic { get; set; }
    public int year { get; set; }
    public int by_month_or_precious { get; set; } // 1: by month, 2: by quarter
    public int[]? employeeIds { get; set; } // Optional, can be null
}
public class ReportRevenueHlvExportExcelHandler : IRequestHandler<ReportRevenueHlvExportExcelQueries, CustomReturnDataExcel<List<ReportRevenueHlvResponse>>>
{
    private readonly IReportRevenueByHLVRepositories _reportRevenueByHLVRepositories;
    private readonly IMapper _mapper;
    private readonly TenantProvider _tenantProvider;
    private readonly IBus _bus;
    public ReportRevenueHlvExportExcelHandler(IReportRevenueByHLVRepositories reportRevenueByHLVRepositories, IMapper mapper, TenantProvider tenantProvider, IBus bus)
    {
        _reportRevenueByHLVRepositories = reportRevenueByHLVRepositories;
        _mapper = mapper;
        _tenantProvider = tenantProvider;
        _bus = bus;
    }
    public async Task<CustomReturnDataExcel<List<ReportRevenueHlvResponse>>> Handle(ReportRevenueHlvExportExcelQueries request, CancellationToken cancellationToken)
    {
        var result = await _reportRevenueByHLVRepositories.ReportRevenueByHLVExcelAsync(
            request.topic,
            request.year,
            request.by_month_or_precious,
            request.employeeIds,
            cancellationToken);
        if (result != null)
        {
            var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);
            var tenant_code = await _tenantProvider.ExcuteGetTenantCode(tenantId, cancellationToken);
            var mapper = _mapper.Map<ReportRevenueHLVByCashFlowMessage>(result);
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
