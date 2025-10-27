using GolfService.Application.Common.Dtos.Kpi.RequestDto;
using GolfService.Application.Common.Dtos.Kpi.ResponseDto;
using GolfService.Application.Common.Dtos.Reports.ReportRevenueService;

namespace GolfService.Application.Common.Interfaces.Kpi;

public interface IKpiRepositories
{
    Task<CreateKpiResponseDto> CreateKpiAsync(CreateKpiRequestDto request, CancellationToken cancellationToken);
    Task<UpdateKpiResponseDto> UpdateKpiAsync(int id, UpdateKpiRequestDto request, CancellationToken cancellationToken);
    Task<DeleteKpiResponseDto> DeleteKpiAsync(int id, CancellationToken cancellationToken);
    Task<GetKpisResponseDto> GetKpisAsync(GetKpisRequestDto request, CancellationToken cancellationToken);
    Task<CustomReportResponse<List<KpiReportItemDto>>> GetKpiReportAsync(KpiReportRequestDto request, CancellationToken cancellationToken);
    Task<CustomReturnDataExcel<List<KpiReportItemDto>>> ExportKpiReportToExcelAsync(KpiReportExportExcelRequestDto request, CancellationToken cancellationToken);
    
    // KPI Detail Export Methods
    Task<CustomReturnDataExcel<List<KpiNewMemberDetailItemDto>>> ExportKpiNewMembersDetailAsync(KpiNewMembersDetailRequestDto request, CancellationToken cancellationToken);
    Task<CustomReturnDataExcel<List<KpiContractDetailItemDto>>> ExportKpiContractsDetailAsync(KpiContractsDetailRequestDto request, CancellationToken cancellationToken);
    Task<CustomReturnDataExcel<List<KpiRevenueDetailItemDto>>> ExportKpiRevenueDetailAsync(KpiRevenueDetailRequestDto request, CancellationToken cancellationToken);
    Task<CustomReturnDataExcel<List<KpiTeachingSessionDetailItemDto>>> ExportKpiTeachingSessionsDetailAsync(KpiTeachingSessionsDetailRequestDto request, CancellationToken cancellationToken);
    
    // KPI Detail JSON Response Methods
    Task<CustomReportResponse<List<KpiNewMemberDetailItemDto>>> GetKpiNewMembersDetailAsync(KpiNewMembersDetailRequestDto request, CancellationToken cancellationToken);
    Task<CustomReportResponse<List<KpiContractDetailItemDto>>> GetKpiContractsDetailAsync(KpiContractsDetailRequestDto request, CancellationToken cancellationToken);
    Task<CustomReportResponse<List<KpiRevenueDetailItemDto>>> GetKpiRevenueDetailAsync(KpiRevenueDetailRequestDto request, CancellationToken cancellationToken);
    Task<CustomReportResponse<List<KpiTeachingSessionDetailItemDto>>> GetKpiTeachingSessionsDetailAsync(KpiTeachingSessionsDetailRequestDto request, CancellationToken cancellationToken);
}