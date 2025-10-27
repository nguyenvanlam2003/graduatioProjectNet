using AutoMapper;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Dtos.Reports.ReportSegmentMemberByValue;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Application.Helper.Common;
using GolfService.Share.MessageContract;
using MassTransit;
using MediatR;

namespace GolfService.Application.Reports.ReportSegmentMemberByValue.Queries;
public class ReportSegmentMemberByValueExportExcelQueries : IRequest<CustomReturnDataExcel<List<ReportSegmentMemberByValueDtos>>>
{
    public string topic { get; set; } // Tiêu đề của báo cáo
    public List<int>? member_ids { get; set; } // Danh sách ID thành viên
    public string? member_name { get; set; } // Tên thành viên (có thể dùng để lọc)
    public decimal? level_spending { get; set; } // Mức chi tiêu tối thiểu
    public DateTime start_date { get; set; } // Ngày bắt đầu
    public DateTime end_date { get; set; } // Ngày kết thúc
}

public class ReportSegmentMemberByValueExportExcelQueriesHandler : IRequestHandler<ReportSegmentMemberByValueExportExcelQueries, CustomReturnDataExcel<List<ReportSegmentMemberByValueDtos>>>
{
    private readonly IReportSegmentMemberByValueRepositories _reportSegmentMemberByValueRepositories;
    private readonly TenantProvider _tenantProvider;
    private readonly IBus _bus;
    private readonly IMapper _mapper;
    public ReportSegmentMemberByValueExportExcelQueriesHandler(IReportSegmentMemberByValueRepositories reportSegmentMemberByValueRepositories,
        TenantProvider tenantProvider,
        IBus bus,
        IMapper mapper
        )
    {
        _reportSegmentMemberByValueRepositories = reportSegmentMemberByValueRepositories;
        _tenantProvider = tenantProvider;
        _bus = bus;
        _mapper = mapper;
    }
    public async Task<CustomReturnDataExcel<List<ReportSegmentMemberByValueDtos>>> Handle(ReportSegmentMemberByValueExportExcelQueries request, CancellationToken cancellationToken)
    {
        var result = await _reportSegmentMemberByValueRepositories.GetReportSegmentMemberByValueExportExcelAsync(
            request.topic,
            request.member_ids,
            request.member_name,
            request.level_spending,
            request.start_date,
            request.end_date,
            cancellationToken);
        if(result != null)
        {
            var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);
            var tenant_code = await _tenantProvider.ExcuteGetTenantCode(tenantId, cancellationToken);
            var mapper = _mapper.Map<ReportSegmentMemberByValueMessage>(result);
            mapper.topic = request.topic;
            mapper.tenant_code = tenant_code;
            mapper.start_date = request.start_date;
            mapper.end_date = request.end_date;
            mapper.member_ids = request.member_ids;
            mapper.member_name = request.member_name;
            mapper.level_spending = request.level_spending;
            var sendEndpoint = await _bus.GetSendEndpoint(new Uri("exchange:export_excel_template_worker"));
            await sendEndpoint.Send(mapper, cancellationToken);
        }
        return result;
    }
}
