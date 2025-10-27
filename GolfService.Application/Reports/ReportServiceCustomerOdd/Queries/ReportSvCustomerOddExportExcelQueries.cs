
using AutoMapper;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Dtos.Reports.ReportServiceCustomerOdd;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Application.Helper.Common;
using GolfService.Share.MessageContract;
using MassTransit;
using MediatR;

namespace GolfService.Application.Reports.ReportServiceCustomerOdd.Queries;
public class ReportSvCustomerOddExportExcelQueries : IRequest<CustomReturnDataExcel<List<ReportServiceCustomerOddDto>>>
{
    public string topic { get; set; } // Topic for the export
    public int year { get; set; } // Year for the report
    public int by_month_or_precious { get; set; } // Month or quarter for the report
}

public class ReportSvCustomerOddExportExcelQueriesHandler : IRequestHandler<ReportSvCustomerOddExportExcelQueries, CustomReturnDataExcel<List<ReportServiceCustomerOddDto>>>
{
    private readonly IReportServiceCustomerOddRepositories _reportServiceCustomerOddRepositories;
    private readonly IMapper _mapper;
    private readonly TenantProvider _tenantProvider;
    private readonly IBus _bus;
    public ReportSvCustomerOddExportExcelQueriesHandler(IReportServiceCustomerOddRepositories reportServiceCustomerOddRepositories, IMapper mapper, TenantProvider tenantProvider, IBus bus)
    {
        _reportServiceCustomerOddRepositories = reportServiceCustomerOddRepositories;
        _mapper = mapper;
        _tenantProvider = tenantProvider;
        _bus = bus;
    }
    public async Task<CustomReturnDataExcel<List<ReportServiceCustomerOddDto>>> Handle(ReportSvCustomerOddExportExcelQueries request, CancellationToken cancellationToken)
    {
        var result = await _reportServiceCustomerOddRepositories.GetReportServiceCustomerOddReverseExportExcelAsync(request.topic, request.year, request.by_month_or_precious, cancellationToken);
        if (result != null)
        {
            var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);
            var tenant_code = await _tenantProvider.ExcuteGetTenantCode(tenantId, cancellationToken);
            var mapper = _mapper.Map<ReportSvCustomerOddMessage>(result);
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
