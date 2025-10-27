using GolfService.Application.Common.Dtos.Kpi.RequestDto;
using GolfService.Application.Common.Dtos.Kpi.ResponseDto;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;
using GolfService.Application.Common.Interfaces.Kpi;
using GolfService.Share.SeeWork;
using GolfService.Share.MessageContract;
using GolfService.Application.Helper.Common;
using MediatR;
using AutoMapper;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace GolfService.Application.Kpi.Queries;

public class KpiReportExportExcelQuery : IRequest<CustomReturnDataExcel<List<KpiReportItemDto>>>
{
    public required KpiReportExportExcelRequestDto KpiReportExportExcelRequestDto { get; set; }
    public CancellationToken CancellationToken { get; set; }
}

public class KpiReportExportExcelQueryHandler : IRequestHandler<KpiReportExportExcelQuery, CustomReturnDataExcel<List<KpiReportItemDto>>>
{
    private readonly IKpiRepositories _kpiRepositories;
    private readonly IMapper _mapper;
    private readonly TenantProvider _tenantProvider;
    private readonly IBus _bus;
    private readonly ILogger<KpiReportExportExcelQueryHandler> _logger;

    public KpiReportExportExcelQueryHandler(
        IKpiRepositories kpiRepositories, 
        IMapper mapper, 
        TenantProvider tenantProvider, 
        IBus bus,
        ILogger<KpiReportExportExcelQueryHandler> logger)
    {
        _kpiRepositories = kpiRepositories;
        _mapper = mapper;
        _tenantProvider = tenantProvider;
        _bus = bus;
        _logger = logger;
    }

    public async Task<CustomReturnDataExcel<List<KpiReportItemDto>>> Handle(KpiReportExportExcelQuery request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Starting KPI report export excel process");
        
        var result = await _kpiRepositories.ExportKpiReportToExcelAsync(request.KpiReportExportExcelRequestDto, cancellationToken);
        
        _logger.LogInformation($"Repository returned result: {result != null}");
        
        if (result != null)
        {
            try
            {
                var tenantId = await _tenantProvider.GetTenantIdAsync(cancellationToken);
                var tenant_code = await _tenantProvider.ExcuteGetTenantCode(tenantId, cancellationToken);
                
                _logger.LogInformation($"Tenant info - ID: {tenantId}, Code: {tenant_code}");
                
                var mapper = _mapper.Map<KpiReportMessage>(result);
                mapper.topic = request.KpiReportExportExcelRequestDto.Topic;
                mapper.tenant_code = tenant_code;
                mapper.branch_ids = request.KpiReportExportExcelRequestDto.BranchIds;
                mapper.start_date = request.KpiReportExportExcelRequestDto.StartDate;
                mapper.end_date = request.KpiReportExportExcelRequestDto.EndDate;
                mapper.employee_ids = request.KpiReportExportExcelRequestDto.EmployeeIds;
                
                _logger.LogInformation($"Mapped message - Topic: {mapper.topic}, Config: {mapper.config != null}, Data count: {mapper.data?.Count ?? 0}");
                
                var sendEndpoint = await _bus.GetSendEndpoint(new Uri("exchange:export_excel_template_worker"));
                await sendEndpoint.Send(mapper, cancellationToken);
                
                _logger.LogInformation("Message sent successfully to RabbitMQ");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while sending message to RabbitMQ");
                throw;
            }
        }
        else
        {
            _logger.LogWarning("Result is null, not sending message to RabbitMQ");
        }
        
        return result ?? new CustomReturnDataExcel<List<KpiReportItemDto>>();
    }
}