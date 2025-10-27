using AutoMapper;
using GolfService.Application.Common.Dtos.Reports.RatioNewRenew;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Interfaces.Report;
using GolfService.Application.Helper.Common;
using GolfService.Share.MessageContract;
using MassTransit;
using MediatR;

namespace GolfService.Application.Reports.RatioNewRenew.Queries;
public class ReportProportionNRReverseExportExcelQueries : IRequest<CustomReturnDataExcel<List<ReportProportionNewRenewReverseDto>>>
{
    public string topic { get; set; }
    public int id_hlv { get; set; }
    public string by_month_or_precious { get; set; } // "month" or "quarter"
    public string type_package { get; set; } // "new" or "renew"
}

public class ReportProportionNRReverseExportExcelQueriesHandler : IRequestHandler<ReportProportionNRReverseExportExcelQueries, CustomReturnDataExcel<List<ReportProportionNewRenewReverseDto>>>
{
    private readonly IRatioNewRenewRepositories _ratioNewRenewRepositories;
    private readonly IMapper _mapper;
    private readonly TenantProvider _tenantProvider;
    private readonly IBus _bus;
    public ReportProportionNRReverseExportExcelQueriesHandler(IRatioNewRenewRepositories ratioNewRenewRepositories, IMapper mapper, TenantProvider tenantProvider, IBus bus)
    {
        _ratioNewRenewRepositories = ratioNewRenewRepositories;
        _mapper = mapper;
        _tenantProvider = tenantProvider;
        _bus = bus;
    }
    public async Task<CustomReturnDataExcel<List<ReportProportionNewRenewReverseDto>>> Handle(ReportProportionNRReverseExportExcelQueries request, CancellationToken cancellationToken)
    {
        var result = await _ratioNewRenewRepositories.ReportProportionNewRenewReverseExportExcelAsync(request.topic, request.id_hlv, request.by_month_or_precious, request.type_package, cancellationToken);
        if (result != null)
        {
            var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);
            var tenant_code = await _tenantProvider.ExcuteGetTenantCode(tenantId, cancellationToken);
            var mapper = _mapper.Map<ReportProportionNewRenewReverseMessage>(result);
            mapper.topic = request.topic;
            mapper.tenant_code = tenant_code;
            mapper.id_hlv = request.id_hlv;
            mapper.by_month_or_precious = request.by_month_or_precious;
            mapper.type_package = request.type_package;
            var sendEndpoint = await _bus.GetSendEndpoint(new Uri("exchange:export_excel_template_worker"));
            await sendEndpoint.Send(mapper, cancellationToken);
        }
        return result;
    }
}
