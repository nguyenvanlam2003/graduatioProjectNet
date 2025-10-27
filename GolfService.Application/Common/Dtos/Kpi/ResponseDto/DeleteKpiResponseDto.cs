namespace GolfService.Application.Common.Dtos.Kpi.ResponseDto;

public class DeleteKpiResponseDto
{
    public int Id { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}