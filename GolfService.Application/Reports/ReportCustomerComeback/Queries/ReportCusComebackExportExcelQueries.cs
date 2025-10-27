using AutoMapper;
using GolfService.Application.Common.Dtos.Reports.ReportCustomerComeback;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Application.Helper.Common;
using GolfService.Share.MessageContract;
using MassTransit;
using MediatR;

namespace GolfService.Application.Reports.ReportCustomerComeback.Queries;
public class ReportCusComebackExportExcelQueries : IRequest<CustomReturnDataExcel<List<ReportCustomerComebackDtos>>>
{
    public string topic { get; set; }
    public int year { get; set; }
    public int by_month_or_precious { get; set; } // 1 for month, 2 for quarter
}

public class ReportCusComebackExportExcelQueriesHandler : IRequestHandler<ReportCusComebackExportExcelQueries, CustomReturnDataExcel<List<ReportCustomerComebackDtos>>>
{
    private readonly IReportCustomerComebackRepositories _reportCustomerComebackRepositories;
    private readonly TenantProvider _tenantProvider;
    private readonly IMapper _mapper;
    private readonly IBus _bus;
    public ReportCusComebackExportExcelQueriesHandler(
        IReportCustomerComebackRepositories reportCustomerComebackRepositories,
        TenantProvider tenantProvider,
        IMapper mapper,
        IBus bus
        )
    {
        _reportCustomerComebackRepositories = reportCustomerComebackRepositories;
        _tenantProvider = tenantProvider;
        _mapper = mapper;
        _bus = bus;
    }
    public async Task<CustomReturnDataExcel<List<ReportCustomerComebackDtos>>> Handle(ReportCusComebackExportExcelQueries request, CancellationToken cancellationToken)
    {
        var result = await _reportCustomerComebackRepositories.ReportCustomerCombackExportExcelAsync(request.topic, request.year, request.by_month_or_precious, cancellationToken);
        if(result != null)
        {
            var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);
            var tenant_code = await _tenantProvider.ExcuteGetTenantCode(tenantId, cancellationToken);
            var mapper = _mapper.Map<ReportCustomerComebackMessage>(result);
            mapper.topic = request.topic;
            mapper.tenant_code = tenant_code;
            mapper.year = request.year;
            mapper.by_month_or_precious = request.by_month_or_precious;
            var sendEndpoint = await _bus.GetSendEndpoint(new Uri("exchange:export_excel_template_worker"));
            await sendEndpoint.Send(mapper, cancellationToken);
        }
        return result;
    }
}
