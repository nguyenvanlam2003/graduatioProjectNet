using System.Text.Json.Serialization;

namespace GolfService.Share.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum KpiStatus
{
    Active,     // Hiệu lực
    Inactive    // Không hiệu lực
}