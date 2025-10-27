using AutoMapper;
using GolfService.Application.Common.Dtos.Reports.ReportNumberProductLastYearThisYear;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Application.Helper.Common;
using GolfService.Share.MessageContract;
using MassTransit;
using MediatR;

namespace GolfService.Application.Reports.ReportNumberPrdSvcThisYearLastyear.Queries;
public class ReportNumberPrdSvcThisYearLastYearExportExcelQueries : IRequest<CustomReturnDataExcel<List<ReportNumberProductLastYearThisYearDtos>>>
{
    public string topic { get; set; }
    public List<int>? type_prd_svc_ids { get; set; }
    public int year { get; set; }
    public int page { get; set; }
    public int page_limit { get; set; }
}

public class ReportNumberPrdSvcThisYearLastYearExportExcelHandler : IRequestHandler<ReportNumberPrdSvcThisYearLastYearExportExcelQueries, CustomReturnDataExcel<List<ReportNumberProductLastYearThisYearDtos>>>
{
    private readonly IReportNumberPrdSvcLastYearThisYearRepositories _reportNumberPrdSvcLastYearThisYearRepositories;
    private readonly IBus _bus;
    private readonly TenantProvider _tenantProvider;
    private readonly IMapper _mapper;
    public ReportNumberPrdSvcThisYearLastYearExportExcelHandler(IReportNumberPrdSvcLastYearThisYearRepositories reportNumberPrdSvcLastYearThisYearRepositories, IBus bus, TenantProvider tenantProvider, IMapper mapper)
    {
        _reportNumberPrdSvcLastYearThisYearRepositories = reportNumberPrdSvcLastYearThisYearRepositories;
        _bus = bus;
        _tenantProvider = tenantProvider;
        _mapper = mapper;
    }
    public async Task<CustomReturnDataExcel<List<ReportNumberProductLastYearThisYearDtos>>> Handle(ReportNumberPrdSvcThisYearLastYearExportExcelQueries request, CancellationToken cancellationToken)
    {
        var result = await _reportNumberPrdSvcLastYearThisYearRepositories.ReportNumberProductLastYearThisYearExportExcelAsync(
            request.topic,
            request.type_prd_svc_ids,
            request.year,
            cancellationToken);
        if (result != null)
        {
            var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);
            var tenant_code = await _tenantProvider.ExcuteGetTenantCode(tenantId, cancellationToken);
            var mapper = _mapper.Map<ReportNumberPrdSvThisyearLastyearMessage>(result);
            mapper.topic = request.topic;
            mapper.tenant_code = tenant_code;
            mapper.year = request.year;
            mapper.type_prd_svc_ids = request.type_prd_svc_ids;
            var sendEndpoint = await _bus.GetSendEndpoint(new Uri("exchange:export_excel_template_worker"));
            await sendEndpoint.Send(mapper, cancellationToken);
        }
        return result;
    }
}
