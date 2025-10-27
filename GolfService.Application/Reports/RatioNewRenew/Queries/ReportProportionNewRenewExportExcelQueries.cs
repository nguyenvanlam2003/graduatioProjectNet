using AutoMapper;
using GolfService.Application.Common.Dtos.Reports.RatioNewRenew;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Interfaces.Report;
using GolfService.Application.Helper.Common;
using GolfService.Share.MessageContract;
using MassTransit;
using MediatR;

namespace GolfService.Application.Reports.RatioNewRenew.Queries;
public class ReportProportionNewRenewExportExcelQueries : IRequest<CustomReturnDataExcel<List<ReportProportionNewRenewDto>>>
{
    public string topic { get; set; }
    public int year { get; set; }
    public int by_month_or_precious { get; set; } // 1: tháng, 2: quý
    public List<int>? employeeIds { get; set; }
    public int? type_package { get; set; } // 1: new, 2: renew
}
public class ReportProportionNewRenewExportExcelQueriesHandler : IRequestHandler<ReportProportionNewRenewExportExcelQueries, CustomReturnDataExcel<List<ReportProportionNewRenewDto>>>
{
    private readonly IRatioNewRenewRepositories _ratioNewRenewRepositories;
    private readonly IMapper _mapper;
    private readonly TenantProvider _tenantProvider;
    private readonly IBus _bus;
    public ReportProportionNewRenewExportExcelQueriesHandler(IRatioNewRenewRepositories ratioNewRenewRepositories, IMapper mapper, TenantProvider tenantProvider, IBus bus)
    {
        _ratioNewRenewRepositories = ratioNewRenewRepositories;
        _mapper = mapper;
        _tenantProvider = tenantProvider;
        _bus = bus;
    }
    public async Task<CustomReturnDataExcel<List<ReportProportionNewRenewDto>>> Handle(ReportProportionNewRenewExportExcelQueries request, CancellationToken cancellationToken)
    {
        var result = await _ratioNewRenewRepositories.ReportProportionNewRenewExportExcelAsync(request.topic, request.year, request.by_month_or_precious, request.employeeIds, request.type_package, cancellationToken);
        if (result != null)
        {
            var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);
            var tenant_code = await _tenantProvider.ExcuteGetTenantCode(tenantId, cancellationToken);
            var mapper = _mapper.Map<ReportProportionNewRenewMessage>(result);
            mapper.topic = request.topic;
            mapper.tenant_code = tenant_code;
            mapper.year = request.year;
            mapper.by_month_or_precious = request.by_month_or_precious;
            mapper.employeeIds = request.employeeIds;
            mapper.type_package = request.type_package;
            var sendEndpoint = await _bus.GetSendEndpoint(new Uri("exchange:export_excel_template_worker"));
            await sendEndpoint.Send(mapper, cancellationToken);
        }
        return result;
    }
}
