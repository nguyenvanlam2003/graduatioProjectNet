using GolfService.Application.Common.Dtos.Reports.ReportProgramPromotion;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Share.Handler;
using MediatR;

namespace GolfService.Application.Reports.ReportProgramPromotion;
public class ReportProgramPromotionQueries : IRequest<MethodCommon.ResponseData<List<ReportProgramPromotionDtos>>>
{
    public int year { get; set; }
    public List<int>? promotionIds { get; set; }
    public int page { get; set; }
    public int page_limit { get; set; }
}

public class ReportProgramPromotionQueriesHandler : IRequestHandler<ReportProgramPromotionQueries, MethodCommon.ResponseData<List<ReportProgramPromotionDtos>>>
{
    private readonly IReportProgramPromotionRepositories _reportProgramPromotionRepositories;
    public ReportProgramPromotionQueriesHandler(IReportProgramPromotionRepositories reportProgramPromotionRepositories)
    {
        _reportProgramPromotionRepositories = reportProgramPromotionRepositories;
    }
    public async Task<MethodCommon.ResponseData<List<ReportProgramPromotionDtos>>> Handle(ReportProgramPromotionQueries request, CancellationToken cancellationToken)
    {
        return await _reportProgramPromotionRepositories.ReportProgramPromotionAsync(
            request.year,
            request.promotionIds,
            request.page,
            request.page_limit,
            cancellationToken
        );
    }
}
