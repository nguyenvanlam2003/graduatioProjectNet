using AutoMapper;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Dtos.Reports.ReportTypeMemberAndSeniorMember;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Application.Helper.Common;
using GolfService.Share.MessageContract;
using MassTransit;
using MediatR;
using static MassTransit.ValidationResultExtensions;

namespace GolfService.Application.Reports.ReportTypeMemberAndSeniorMember.Queries;
public class ReportTypeMemberAndSeniorMemberExportExcelQueries : IRequest<CustomReturnDataExcel<List<ReportTypeMemberAndSeniorMemberDtos>>>
{
    public string topic { get; set; }
    public int year { get; set; }
    public int by_month_or_precious { get; set; }
    public decimal? from_type_member { get; set; }
    public decimal? to_type_member { get; set; }
    public decimal? from_number_year_continue_is_member { get; set; }
    public decimal? to_number_year_continue_is_member { get; set; }
}

public class ReportTypeMemberAndSeniorMemberExportExcelQueriesHandler : IRequestHandler<ReportTypeMemberAndSeniorMemberExportExcelQueries, CustomReturnDataExcel<List<ReportTypeMemberAndSeniorMemberDtos>>>
{
    private readonly IReportTypeMemberAndSeniorMemberRepositories _reportRepository;
    private readonly IMapper _mapper;
    private readonly TenantProvider _tenantProvider;
    private readonly IBus _bus;
    public ReportTypeMemberAndSeniorMemberExportExcelQueriesHandler(IReportTypeMemberAndSeniorMemberRepositories reportRepository, TenantProvider tenantProvider, IMapper mapper, IBus bus)
    {
        _reportRepository = reportRepository;
        _mapper = mapper;
        _tenantProvider = tenantProvider;
        _bus = bus;
    }
    public async Task<CustomReturnDataExcel<List<ReportTypeMemberAndSeniorMemberDtos>>> Handle(ReportTypeMemberAndSeniorMemberExportExcelQueries request, CancellationToken cancellationToken)
    {
        var result =  await _reportRepository.GetReportTypeMemberAndSeniorMemberExportExcelAsync(
            request.topic,
            request.year,
            request.by_month_or_precious,
            request.from_type_member,
            request.to_type_member,
            request.from_number_year_continue_is_member,
            request.to_number_year_continue_is_member,
            cancellationToken);
        if (result != null)
        {
            var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);
            var tenant_code = await _tenantProvider.ExcuteGetTenantCode(tenantId, cancellationToken);
            var mapper = _mapper.Map<ReportTypeMemberAndSeniorMemberMessage>(result);
            mapper.topic = request.topic;
            mapper.tenant_code = tenant_code;
            mapper.year = request.year;
            mapper.by_month_or_precious = request.by_month_or_precious;
            mapper.from_type_member = request.from_type_member;
            mapper.to_type_member = request.to_type_member;
            mapper.to_number_year_continue_is_member = request.to_number_year_continue_is_member;
            mapper.from_number_year_continue_is_member = request.from_number_year_continue_is_member;
            var sendEndpoint = await _bus.GetSendEndpoint(new Uri("exchange:export_excel_template_worker"));
            await sendEndpoint.Send(mapper, cancellationToken);
        }
        return result;
    }
}
