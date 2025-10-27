using AutoMapper;
using GolfService.Application.Common.Dtos.Reports.ReportAnalyzePeakHourRetail;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Application.Helper.Common;
using GolfService.Share.MessageContract;
using MassTransit;
using MediatR;

namespace GolfService.Application.Reports.ReportAnalyzePeakHourRetail.Queries;
public class ReportAnalyzePeakHourRetailExportExcelQueries : IRequest<CustomReturnDataExcel<List<ReportAnalyzePeakHourRetailDtos>>>
{
    public string topic { get; set; }
    public DateTime start_date { get; set; }
    public DateTime end_date { get; set; }
}

public class ReportAnalyzePeakHourRetailExportExcelHandler : IRequestHandler<ReportAnalyzePeakHourRetailExportExcelQueries, CustomReturnDataExcel<List<ReportAnalyzePeakHourRetailDtos>>>
{
    private readonly IReportAnalyzePeakHourRetailRepositories _reportAnalyzePeakHourRetailRepositories;
    private readonly TenantProvider _tenantProvider;
    private readonly IMapper _mapper;
    private readonly IBus _bus;
    public ReportAnalyzePeakHourRetailExportExcelHandler(IReportAnalyzePeakHourRetailRepositories reportAnalyzePeakHourRetailRepositories
        , TenantProvider tenantProvider
        , IMapper mapper
        , IBus bus
        )
    {
        _reportAnalyzePeakHourRetailRepositories = reportAnalyzePeakHourRetailRepositories;
        _tenantProvider = tenantProvider;
        _bus = bus;
        _mapper = mapper;
    }
    public async Task<CustomReturnDataExcel<List<ReportAnalyzePeakHourRetailDtos>>> Handle(ReportAnalyzePeakHourRetailExportExcelQueries request, CancellationToken cancellationToken)
    {
        var result =  await _reportAnalyzePeakHourRetailRepositories.GetReportAnalyzePeakHourRetailExportExcelAsync(request.topic, request.start_date, request.end_date, cancellationToken);
        if(result != null)
        {
            var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);
            var tenant_code = await _tenantProvider.ExcuteGetTenantCode(tenantId, cancellationToken);
            var mapper = _mapper.Map<ReportAnalyzePeakHourRetailMessage>(result);
            mapper.topic = request.topic;
            mapper.tenant_code = tenant_code;
            mapper.start_date = request.start_date;
            mapper.end_date = request.end_date;
            var sendEndpoint = await _bus.GetSendEndpoint(new Uri("exchange:export_excel_template_worker"));
            await sendEndpoint.Send(mapper, cancellationToken);
        }
        return result;
    }
}
