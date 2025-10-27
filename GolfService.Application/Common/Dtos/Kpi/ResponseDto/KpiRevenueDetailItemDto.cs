using System.Text.Json.Serialization;

namespace GolfService.Application.Common.Dtos.Kpi.ResponseDto;

public class KpiRevenueDetailItemDto
{
    [JsonPropertyName("stt")]
    public int STT { get; set; }

    [JsonPropertyName("contract_code")]
    public string ContractCode { get; set; } = string.Empty;

    [JsonPropertyName("order_date")]
    public DateTime OrderDate { get; set; }

    [JsonPropertyName("customer_name")]
    public string CustomerName { get; set; } = string.Empty;

    [JsonPropertyName("unit_price")]
    public decimal UnitPrice { get; set; }
}