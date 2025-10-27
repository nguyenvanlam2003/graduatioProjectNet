using System.Text.Json.Serialization;
using Microsoft.VisualBasic;

namespace GolfService.Share.MessageContract;

public class DeviceEditPersonInfo
{
    [JsonPropertyName("DeviceID")]
    public string DeviceId { get; set; } = string.Empty;
    [JsonPropertyName("IdType")]
    public int IdType { get; set; } = 2;
    [JsonPropertyName("PersonType")]
    public int PersonType { get; set; } = 0;
    [JsonPropertyName("PersonUUID")]
    public string PersonUUID { get; set; } = string.Empty;
    [JsonPropertyName("Name")]
    public string Name { get; set; } = string.Empty;
    [JsonPropertyName("Gender")]
    public int Gender { get; set; }
    [JsonPropertyName("Nation")]
    public int Nation { get; set; }
    [JsonPropertyName("CardType")]
    public int CardType { get; set; }
    [JsonPropertyName("IdCard")]
    public string IdCard { get; set; } = string.Empty;
    [JsonPropertyName("Birthday")]
    public string Birthday { get; set; } = string.Empty;
    [JsonPropertyName("Telnum")]
    public string Telnum { get; set; } = string.Empty;
    [JsonPropertyName("Native")]
    public string Native { get; set; } = string.Empty;
    [JsonPropertyName("Address")]
    public string Address { get; set; } = string.Empty;
    [JsonPropertyName("Notes")]
    public string Notes { get; set; } = string.Empty;
    [JsonPropertyName("ValidBegin")]
    public DateTime ValidBegin { get; set; }
    [JsonPropertyName("ValidEnd")]
    public DateTime ValidEnd { get; set; }
}

public class DeviceEditPersonMessage
{
    [JsonPropertyName("Action")]
    public string Action { get; set; } = "EditPerson";
    [JsonPropertyName("Ip")]
    public string Ip { get; set; } = string.Empty;
    [JsonPropertyName("DeviceID")]
    public string DeviceId { get; set; } = string.Empty;
    [JsonPropertyName("info")]
    public DeviceEditPersonInfo Info { get; set; } = new DeviceEditPersonInfo();
    [JsonPropertyName("picinfo")]
    public string PicInfo
    { get; set; } = "";
}