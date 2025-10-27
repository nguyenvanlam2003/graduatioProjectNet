using GolfService.Application.Common.Dtos.Reports.ReportTypeMemberAndSeniorMember;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Share.Handler;
using MediatR;

namespace GolfService.Application.Reports.ReportTypeMemberAndSeniorMember.Queries;
public class ReportTypeMemberAndSeniorMemberQueries : IRequest<MethodCommon.ResponseData<List<ReportTypeMemberAndSeniorMemberDtos>>>
{
    public int year { get; set; }
    public int by_month_or_precious { get; set; }
    public decimal? from_type_member { get; set; }
    public decimal? to_type_member { get; set; }
    public decimal? from_number_year_continue_is_member { get; set; }
    public decimal? to_number_year_continue_is_member { get; set; }
    public int page { get; set; }
    public int page_limit { get; set; }
}

public class ReportTypeMemberAndSeniorMemberQueriesHandler : IRequestHandler<ReportTypeMemberAndSeniorMemberQueries, MethodCommon.ResponseData<List<ReportTypeMemberAndSeniorMemberDtos>>>
{
    private readonly IReportTypeMemberAndSeniorMemberRepositories _reportRepository;
    public ReportTypeMemberAndSeniorMemberQueriesHandler(IReportTypeMemberAndSeniorMemberRepositories reportRepository)
    {
        _reportRepository = reportRepository;
    }
    public async Task<MethodCommon.ResponseData<List<ReportTypeMemberAndSeniorMemberDtos>>> Handle(ReportTypeMemberAndSeniorMemberQueries request, CancellationToken cancellationToken)
    {
        return await _reportRepository.GetReportTypeMemberAndSeniorMemberAsync(
            request.year,
            request.by_month_or_precious,
            request.from_type_member,
            request.to_type_member,
            request.from_number_year_continue_is_member,
            request.to_number_year_continue_is_member,
            request.page,
            request.page_limit,
            cancellationToken);
    }
}
