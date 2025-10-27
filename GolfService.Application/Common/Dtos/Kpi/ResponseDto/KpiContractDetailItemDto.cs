using System.Text.Json.Serialization;

namespace GolfService.Application.Common.Dtos.Kpi.ResponseDto;

public class KpiContractDetailItemDto
{
    [JsonPropertyName("stt")]
    public int STT { get; set; }

    [JsonPropertyName("contract_code")]
    public string ContractCode { get; set; } = string.Empty;

    [JsonPropertyName("created_date")]
    public DateTime CreatedDate { get; set; }

    [JsonPropertyName("customer_name")]
    public string CustomerName { get; set; } = string.Empty;
}