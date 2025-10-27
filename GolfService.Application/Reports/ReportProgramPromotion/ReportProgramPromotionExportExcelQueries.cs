using System.Diagnostics.Metrics;
using System.Runtime.Intrinsics.X86;
using AutoMapper;
using GolfService.Application.Common.Dtos.Reports.ReportProgramPromotion;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Application.Helper.Common;
using GolfService.Share.MessageContract;
using MassTransit;
using MediatR;

namespace GolfService.Application.Reports.ReportProgramPromotion;
public class ReportProgramPromotionExportExcelQueries : IRequest<CustomReturnDataExcel<List<ReportProgramPromotionDtos>>>
{
    public string topic { get; set; }
    public int year { get; set; }
    public List<int>? promotionIds { get; set; }
}

public class ReportProgramPromotionExportExcelQueriesHandler : IRequestHandler<ReportProgramPromotionExportExcelQueries, CustomReturnDataExcel<List<ReportProgramPromotionDtos>>>
{
    private readonly IReportProgramPromotionRepositories _reportProgramPromotionRepositories;
    private readonly TenantProvider _tenantProvider;
    private readonly IMapper _mapper;
    private readonly IBus _bus;
    public ReportProgramPromotionExportExcelQueriesHandler(IReportProgramPromotionRepositories reportProgramPromotionRepositories, TenantProvider tenantProvider, IMapper mapper, IBus bus)
    {
        _reportProgramPromotionRepositories = reportProgramPromotionRepositories;
        _tenantProvider = tenantProvider;
        _mapper = mapper;
        _bus = bus;
    }
    public async Task<CustomReturnDataExcel<List<ReportProgramPromotionDtos>>> Handle(ReportProgramPromotionExportExcelQueries request, CancellationToken cancellationToken)
    {
        var result = await _reportProgramPromotionRepositories.ReportProgramPromotionExportExcelAsync(
            request.topic,
            request.year,
            request.promotionIds,
            cancellationToken
        );
        if(result != null)
        {
            var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);
            var tenant_code = await _tenantProvider.ExcuteGetTenantCode(tenantId, cancellationToken);
            var mapper = _mapper.Map<ReportProgramPromotionMessage>(result);
            mapper.topic = request.topic;
            mapper.tenant_code = tenant_code;
            mapper.promotionIds = request.promotionIds;
            var sendEndpoint = await _bus.GetSendEndpoint(new Uri("exchange:export_excel_template_worker"));
            await sendEndpoint.Send(mapper, cancellationToken);
        }
        return result;
    }
}
