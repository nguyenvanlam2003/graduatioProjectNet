using GolfService.Application.Common.Dtos.Reports.ReportMeasurComboVsSingleService;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Interfaces.Reports;
using MediatR;

namespace GolfService.Application.Reports.ReportMeasurComboVsSingleService.Queries;
public class ReportMeasurComboVsSingleQueries : IRequest<CustomReportResponse<List<ReportMeasurComboVsSingleServiceDtos>>>
{
    public int year { get; set; }
    public int by_month_or_precious { get; set; } // 1: theo tháng, 2: theo quý
}

public class ReportMeasurComboVsSingleExportHandler : IRequestHandler<ReportMeasurComboVsSingleQueries, CustomReportResponse<List<ReportMeasurComboVsSingleServiceDtos>>>
{
    private readonly IReportMeasurComboVsSingleServiceRepositories _reportMeasurComboVsSingleRepositories;
    public ReportMeasurComboVsSingleExportHandler(IReportMeasurComboVsSingleServiceRepositories reportMeasurComboVsSingleRepositories)
    {
        _reportMeasurComboVsSingleRepositories = reportMeasurComboVsSingleRepositories;
    }
    public async Task<CustomReportResponse<List<ReportMeasurComboVsSingleServiceDtos>>> Handle(ReportMeasurComboVsSingleQueries request, CancellationToken cancellationToken)
    {
        return await _reportMeasurComboVsSingleRepositories.GetReportMeasurComboVsSingleServiceAsync(request.year, request.by_month_or_precious, cancellationToken);
    }
}
