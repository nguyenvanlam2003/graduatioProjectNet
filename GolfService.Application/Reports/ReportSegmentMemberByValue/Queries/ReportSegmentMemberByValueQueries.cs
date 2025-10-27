using GolfService.Application.Common.Dtos.Reports.ReportSegmentMemberByValue;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Share.Handler;
using MediatR;

namespace GolfService.Application.Reports.ReportSegmentMemberByValue.Queries;
public class ReportSegmentMemberByValueQueries : IRequest<MethodCommon.ResponseData<List<ReportSegmentMemberByValueDtos>>>
{ 
    public List<int>? member_ids { get; set; } // Danh sách ID thành viên
    public string? member_name { get; set; } 
    public decimal? level_spending { get; set; } // Mức chi tiêu tối thiểu
    public DateTime start_date { get; set; }
    public DateTime end_date { get; set; }
    public int page { get; set; } // Số trang hiện tại
    public int page_limit { get; set; } // Giới hạn số bản ghi trên mỗi trang
}


public class ReportSegmentMemberByValueQueriesHandler : IRequestHandler<ReportSegmentMemberByValueQueries, MethodCommon.ResponseData<List<ReportSegmentMemberByValueDtos>>>
{
    private readonly IReportSegmentMemberByValueRepositories _reportSegmentMemberByValueRepositories;
    public ReportSegmentMemberByValueQueriesHandler(IReportSegmentMemberByValueRepositories reportSegmentMemberByValueRepositories)
    {
        _reportSegmentMemberByValueRepositories = reportSegmentMemberByValueRepositories;
    }
    public async Task<MethodCommon.ResponseData<List<ReportSegmentMemberByValueDtos>>> Handle(ReportSegmentMemberByValueQueries request, CancellationToken cancellationToken)
    {
        return await _reportSegmentMemberByValueRepositories.GetReportSegmentMemberByValueAsync(
            request.member_ids,
            request.member_name,
            request.level_spending,
            request.start_date,
            request.end_date,
            request.page,
            request.page_limit,
            cancellationToken);
    }
}
