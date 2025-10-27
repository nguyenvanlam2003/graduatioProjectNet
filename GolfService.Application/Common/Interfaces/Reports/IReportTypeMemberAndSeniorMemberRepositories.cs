using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Dtos.Reports.ReportTypeMemberAndSeniorMember;
using GolfService.Share.Handler;

namespace GolfService.Application.Common.Interfaces.Reports;
public interface IReportTypeMemberAndSeniorMemberRepositories
{
    Task<MethodCommon.ResponseData<List<ReportTypeMemberAndSeniorMemberDtos>>> GetReportTypeMemberAndSeniorMemberAsync(
        int year,
        int by_month_or_precious,
        decimal? from_type_member,
        decimal? to_type_member,
        decimal? from_number_year_continue_is_member,
        decimal? to_number_year_continue_is_member,
        int page,
        int page_limit,
        CancellationToken cancellationToken
        );
    Task<CustomReturnDataExcel<List<ReportTypeMemberAndSeniorMemberDtos>>> GetReportTypeMemberAndSeniorMemberExportExcelAsync(
        string topic,
        int year,
        int by_month_or_precious,
        decimal? from_type_member,
        decimal? to_type_member,
        decimal? from_number_year_continue_is_member,
        decimal? to_number_year_continue_is_member,
        CancellationToken cancellationToken
        );
}
