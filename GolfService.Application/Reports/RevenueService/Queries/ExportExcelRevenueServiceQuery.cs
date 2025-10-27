
using AutoMapper;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Application.Helper.Common;
using GolfService.Share.MessageContract;
using MassTransit;
using MediatR;

namespace GolfService.Application.Reports.RenenueService.Queries;
public class ExportExcelRevenueServiceQuery : IRequest<CustomReturnDataExcel<List<ReportRevenueServiceResponse>>>
{
    public string topic { get; set; }
    public int year { get; set; }
    public int by_month_or_precious { get; set; }
}

public class ExportExcelRevenueServiceHandler : IRequestHandler<ExportExcelRevenueServiceQuery, CustomReturnDataExcel<List<ReportRevenueServiceResponse>>>
{
    private readonly IRevenueServiceRepositories _revevueServiceRepositories;
    private readonly IBus _bus;
    private readonly IMapper _mapper;
    private readonly TenantProvider _tenantProvider;
    public ExportExcelRevenueServiceHandler(IRevenueServiceRepositories revevueServiceRepositories, IBus bus, IMapper mapper, TenantProvider tenantProvider)
    {
        _revevueServiceRepositories = revevueServiceRepositories;
        _bus = bus;
        _mapper = mapper;
        _tenantProvider = tenantProvider;
    }

    public async Task<CustomReturnDataExcel<List<ReportRevenueServiceResponse>>> Handle(ExportExcelRevenueServiceQuery request, CancellationToken cancellationToken)
    {
        var result =  await _revevueServiceRepositories.ExportReportRevenueServiceAsync(
            request.topic,
            request.year,
            request.by_month_or_precious,
            cancellationToken);
        if(result != null)
        {
            var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);
            var tenant_code = await _tenantProvider.ExcuteGetTenantCode(tenantId, cancellationToken);
            var mapper = _mapper.Map<ExportExcelReportServiceMessage>(result);
            mapper.topic = request.topic;
            mapper.tenant_code = tenant_code;
            mapper.year = request.year;
            mapper.by_month_or_precious = request.by_month_or_precious;
            var sendEndpoint = await _bus.GetSendEndpoint(new Uri("exchange:export_excel_template_worker"));
            await sendEndpoint.Send(mapper, cancellationToken);
        }
        return result;
    }
}
