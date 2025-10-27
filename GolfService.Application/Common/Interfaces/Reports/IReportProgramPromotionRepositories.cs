using GolfService.Application.Common.Dtos.Reports.ReportProgramPromotion;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Share.Handler;

namespace GolfService.Application.Common.Interfaces.Reports;
public interface IReportProgramPromotionRepositories
{
    Task<MethodCommon.ResponseData<List<ReportProgramPromotionDtos>>> ReportProgramPromotionAsync(
        int year,
        List<int>? promotionIds,
        int page,
        int page_limit,
        CancellationToken cancellationToken
        );
    Task<CustomReturnDataExcel<List<ReportProgramPromotionDtos>>> ReportProgramPromotionExportExcelAsync(
        string topic,
        int year,
        List<int>? promotionIds,
        CancellationToken cancellationToken
        );
}
