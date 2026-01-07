using GolfService.Application.Common.Dtos.Kpi.RequestDto;
using GolfService.Application.Common.Dtos.Kpi.ResponseDto;

namespace GolfService.Application.Common.Interfaces.Kpi;

public interface IKpiRepositories
{
    Task<CreateKpiResponseDto> CreateKpiAsync(CreateKpiRequestDto request, CancellationToken cancellationToken);
    Task<UpdateKpiResponseDto> UpdateKpiAsync(int id, UpdateKpiRequestDto request, CancellationToken cancellationToken);
    Task<DeleteKpiResponseDto> DeleteKpiAsync(int id, CancellationToken cancellationToken);
    Task<GetKpisResponseDto> GetKpisAsync(GetKpisRequestDto request, CancellationToken cancellationToken);
  }
