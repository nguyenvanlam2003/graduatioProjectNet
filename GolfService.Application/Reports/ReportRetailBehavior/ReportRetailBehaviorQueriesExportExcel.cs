using AutoMapper;
using GolfService.Application.Common.Dtos.Reports.ReportRetailBehavior;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Application.Helper.Common;
using GolfService.Share.MessageContract;
using MassTransit;
using MediatR;

namespace GolfService.Application.Reports.ReportRetailBehavior;
public class ReportRetailBehaviorQueriesExportExcel : IRequest<CustomReturnDataExcel<List<ReportRetailBehaviorDtos>>>
{
    public string topic { get; set; }
    public int year { get; set; }
    public int by_month_or_precious { get; set; } // 1: tháng, 2: quý
}
public class ReportRetailBehaviorQueriesExportExcelHandler : IRequestHandler<ReportRetailBehaviorQueriesExportExcel, CustomReturnDataExcel<List<ReportRetailBehaviorDtos>>>
{
    private readonly IReportRetailBehaviorRepositories _reportRetailBehaviorRepositories;
    private readonly TenantProvider _tenantProvider;
    private readonly IMapper _mapper;
    private readonly IBus _bus;
    public ReportRetailBehaviorQueriesExportExcelHandler(IReportRetailBehaviorRepositories reportRetailBehaviorRepositories
        , TenantProvider tenantProvider
        , IMapper mapper
        , IBus bus
        )
    {
        _reportRetailBehaviorRepositories = reportRetailBehaviorRepositories;
        _tenantProvider = tenantProvider;
        _mapper = mapper;
        _bus = bus;
    }

    public async Task<CustomReturnDataExcel<List<ReportRetailBehaviorDtos>>> Handle(ReportRetailBehaviorQueriesExportExcel request, CancellationToken cancellationToken)
    {
        var result =  await _reportRetailBehaviorRepositories.GetReportRetailBehaviorExportExcelAsync(request.topic, request.year, request.by_month_or_precious, cancellationToken);
        if(result != null)
        {
            var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);
            var tenantCode = await _tenantProvider.ExcuteGetTenantCode(tenantId,cancellationToken);
            var mapper = _mapper.Map<ReportRetailBehaviorMessage>(result);
            mapper.topic = request.topic;
            mapper.tenant_code = tenantCode;
            mapper.year = request.year;
            mapper.by_month_or_precious = request.by_month_or_precious;
            var sendEndpoint = await _bus.GetSendEndpoint(new Uri("exchange:export_excel_template_worker"));
            await sendEndpoint.Send(mapper, cancellationToken);
        }

        return result;
    }
}
