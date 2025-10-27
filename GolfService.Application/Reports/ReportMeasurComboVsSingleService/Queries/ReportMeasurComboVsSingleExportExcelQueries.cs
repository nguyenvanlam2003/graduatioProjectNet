using AutoMapper;
using GolfService.Application.Common.Dtos.Reports.ReportMeasurComboVsSingleService;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Application.Helper.Common;
using GolfService.Share.MessageContract;
using MassTransit;
using MediatR;

namespace GolfService.Application.Reports.ReportMeasurComboVsSingleService.Queries;
public class ReportMeasurComboVsSingleExportExcelQueries : IRequest<CustomReturnDataExcel<List<ReportMeasurComboVsSingleServiceDtos>>>
{
    public string topic { get; set; }
    public int year { get; set; }
    public int by_month_or_precious { get; set; } // 1: theo tháng, 2: theo quý
}

public class ReportMeasurComboVsSingleExportExcelHandler : IRequestHandler<ReportMeasurComboVsSingleExportExcelQueries, CustomReturnDataExcel<List<ReportMeasurComboVsSingleServiceDtos>>>
{
    private readonly IReportMeasurComboVsSingleServiceRepositories _reportMeasurComboVsSingleRepositories;
    private readonly TenantProvider _tenantProvider;
    private readonly IMapper _mapper;
    private readonly IBus _bus;
    public ReportMeasurComboVsSingleExportExcelHandler(IReportMeasurComboVsSingleServiceRepositories reportMeasurComboVsSingleRepositories, TenantProvider tenantProvider, IMapper mapper, IBus bus
        )
    {
        _reportMeasurComboVsSingleRepositories = reportMeasurComboVsSingleRepositories;
        _tenantProvider = tenantProvider;
        _mapper = mapper;
        _bus = bus;
    }
    public async Task<CustomReturnDataExcel<List<ReportMeasurComboVsSingleServiceDtos>>> Handle(ReportMeasurComboVsSingleExportExcelQueries request, CancellationToken cancellationToken)
    {
        var result = await _reportMeasurComboVsSingleRepositories.GetReportMeasurComboVsSingleServiceExportExcelAsync(request.topic, request.year, request.by_month_or_precious, cancellationToken);
        if (result != null)
        {
            var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);
            var tenant_code = await _tenantProvider.ExcuteGetTenantCode(tenantId, cancellationToken);
            var mapper = _mapper.Map<ReportMeasurComboVsSingleServiceMessage>(result);
            mapper.topic = request.topic;
            mapper.tenant_code = tenant_code;
            mapper.by_month_or_precious = request.by_month_or_precious;
            mapper.year = request.year;
            var sendEndpoint = await _bus.GetSendEndpoint(new Uri("exchange:export_excel_template_worker"));
            await sendEndpoint.Send(mapper, cancellationToken);
        }
        return result;
    }
}
