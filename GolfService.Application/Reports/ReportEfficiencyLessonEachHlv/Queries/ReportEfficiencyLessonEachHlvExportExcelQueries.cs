using AutoMapper;
using GolfService.Application.Common.Dtos.Reports.ReportEfficiencyLessonEachHlv;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Application.Helper.Common;
using GolfService.Share.MessageContract;
using MassTransit;
using MediatR;

namespace GolfService.Application.Reports.ReportEfficiencyLessonEachHlv.Queries;
public class ReportEfficiencyLessonEachHlvExportExcelQueries : IRequest<CustomReturnDataExcel<List<ReportEfficiencyLessonEachHlvDtos>>>
{
    public string topic { get; set; }
    public int year { get; set; }
    public int by_month_or_precious { get; set; }
    public List<int>? employee_ids { get; set; }
}

public class ReportEfficiencyLessonEachHlvExportExcelQueriesHandler : IRequestHandler<ReportEfficiencyLessonEachHlvExportExcelQueries, CustomReturnDataExcel<List<ReportEfficiencyLessonEachHlvDtos>>>
{
    private readonly IReportEfficiencyLessonEachHlvRepositories _reportEfficiencyLessonEachHlvRepositories;
    private readonly IMapper _mapper;
    private readonly TenantProvider _tenantProvider;
    private readonly IBus _bus;
    public ReportEfficiencyLessonEachHlvExportExcelQueriesHandler(IReportEfficiencyLessonEachHlvRepositories reportEfficiencyLessonEachHlvRepositories,
        IMapper mapper,
        TenantProvider tenantProvider,
        IBus bus
        )
    {
        _reportEfficiencyLessonEachHlvRepositories = reportEfficiencyLessonEachHlvRepositories;
        _mapper = mapper;
        _tenantProvider = tenantProvider;
        _bus = bus;
    }
    public async Task<CustomReturnDataExcel<List<ReportEfficiencyLessonEachHlvDtos>>> Handle(ReportEfficiencyLessonEachHlvExportExcelQueries request, CancellationToken cancellationToken)
    {
        var result =  await _reportEfficiencyLessonEachHlvRepositories.ReportEfficiencyLessonEachHlvExportExcel(
            request.topic,
            request.year,
            request.by_month_or_precious,
            request.employee_ids,
            cancellationToken);
        if (result == null) {
            var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);
            var tenant_code = await _tenantProvider.ExcuteGetTenantCode(tenantId, cancellationToken);
            var mapper = _mapper.Map<ReportEfficienLessonEachHlvMessage>(result);
            mapper.topic = request.topic;
            mapper.tenant_code = tenant_code;
            mapper.year = request.year;
            mapper.by_month_or_precious = request.by_month_or_precious;
            mapper.employee_ids = request.employee_ids;
            var sendEndpoint = await _bus.GetSendEndpoint(new Uri("exchange:export_excel_template_worker"));
            await sendEndpoint.Send(mapper, cancellationToken);
        }
        return result;
    }
}
