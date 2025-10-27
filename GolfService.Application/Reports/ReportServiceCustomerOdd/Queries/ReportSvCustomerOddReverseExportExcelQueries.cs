using AutoMapper;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Dtos.Reports.ReportServiceCustomerOdd;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Application.Helper.Common;
using GolfService.Share.MessageContract;
using MassTransit;
using MediatR;

namespace GolfService.Application.Reports.ReportServiceCustomerOdd.Queries;
public class ReportSvCustomerOddReverseExportExcelQueries : IRequest<CustomReturnDataExcel<List<ReportServiceCustomerOddReverseDto>>>
{
    public string topic { get; set; } // Topic for the export
    public string by_month_or_precious { get; set; } // 2025-07 or 2025-Q1
}
public class ReportSvCustomerOddReverseExportExcelQueriesHandler : IRequestHandler<ReportSvCustomerOddReverseExportExcelQueries, CustomReturnDataExcel<List<ReportServiceCustomerOddReverseDto>>>
{
    private readonly IReportServiceCustomerOddRepositories _reportServiceCustomerOddRepositories;
    private readonly IMapper _mapper;
    private readonly TenantProvider _tenantProvider;
    private readonly IBus _bus;
    public ReportSvCustomerOddReverseExportExcelQueriesHandler(IReportServiceCustomerOddRepositories reportServiceCustomerOddRepositories, TenantProvider tenantProvider, IMapper mapper, IBus bus)
    {
        _reportServiceCustomerOddRepositories = reportServiceCustomerOddRepositories;
        _mapper = mapper;
        _tenantProvider = tenantProvider;
        _bus = bus;
    }
    public async Task<CustomReturnDataExcel<List<ReportServiceCustomerOddReverseDto>>> Handle(ReportSvCustomerOddReverseExportExcelQueries request, CancellationToken cancellationToken)
    {
        var result =  await _reportServiceCustomerOddRepositories.GetReportServiceCustomerOddReverseExportExcelAsync(request.topic, request.by_month_or_precious, cancellationToken);
        if (result != null)
        {
            var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);
            var tenant_code = await _tenantProvider.ExcuteGetTenantCode(tenantId, cancellationToken);
            var mapper = _mapper.Map<ReportSvCustomerOddReverseMessage>(result);
            mapper.topic = request.topic;
            mapper.tenant_code = tenant_code;
            mapper.by_month_or_precious = request.by_month_or_precious;
            var sendEndpoint = await _bus.GetSendEndpoint(new Uri("exchange:export_excel_template_worker"));
            await sendEndpoint.Send(mapper, cancellationToken);
        }
        return result;
    }
}
