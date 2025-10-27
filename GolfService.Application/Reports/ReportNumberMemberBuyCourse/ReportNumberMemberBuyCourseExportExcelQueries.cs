using System.Diagnostics.Metrics;
using AutoMapper;
using GolfService.Application.Common.Dtos.Reports.ReportNumberMemberBuyCourse;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Application.Helper.Common;
using GolfService.Share.MessageContract;
using MassTransit;
using MediatR;

namespace GolfService.Application.Reports.ReportNumberMemberBuyCourse;
public class ReportNumberMemberBuyCourseExportExcelQueries : IRequest<CustomReturnDataExcel<List<ReportNumberMemberBuyCourseDtos>>>
{
    public string topic { get; set; }
    public int year { get; set; }
}

public class ReportNumberMemberBuyCourseExportExcelHandler : IRequestHandler<ReportNumberMemberBuyCourseExportExcelQueries, CustomReturnDataExcel<List<ReportNumberMemberBuyCourseDtos>>>
{
    private readonly IReportMemberBuyCourseRepositories _reportMemberBuyCourseRepositories;
    private readonly IBus _bus;
    private readonly TenantProvider _tenantProvider;
    private readonly IMapper _mapper;
    public ReportNumberMemberBuyCourseExportExcelHandler(IReportMemberBuyCourseRepositories reportMemberBuyCourseRepositories
        , IBus bus
        , TenantProvider tenantProvider
        , IMapper mapper
        )
    {
        _reportMemberBuyCourseRepositories = reportMemberBuyCourseRepositories;
        _bus = bus;
        _tenantProvider = tenantProvider;
        _mapper = mapper;
    }
    public async Task<CustomReturnDataExcel<List<ReportNumberMemberBuyCourseDtos>>> Handle(ReportNumberMemberBuyCourseExportExcelQueries request, CancellationToken cancellationToken)
    {
        var result =  await _reportMemberBuyCourseRepositories.GetListMemberBuyCourseAsync(request.topic, request.year, cancellationToken);
        if (result != null)
        {
            var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);
            var tenant_code = await _tenantProvider.ExcuteGetTenantCode(tenantId, cancellationToken);
            var mapper = _mapper.Map<ReportNumberMemberBuyCourseMessage>(result);
            mapper.topic = request.topic;
            mapper.tenant_code = tenant_code;
            mapper.year = request.year;
            var sendEndpoint = await _bus.GetSendEndpoint(new Uri("exchange:export_excel_template_worker"));
            await sendEndpoint.Send(mapper, cancellationToken);
        }
        return result;
    }
}
