using System.Text.Json.Serialization;

namespace GolfService.Share.MessageContract;

public class DeviceDeletePersonInfo
{
    [JsonPropertyName("DeviceID")]
    public string DeviceId { get; set; } = string.Empty;
    [JsonPropertyName("TotalNum")]
    public int TotalNum { get; set; } = 2;
    [JsonPropertyName("IdType")]
    public int IdType { get; set; } = 2;
    [JsonPropertyName("PersonUUID")]
    public List<string> PersonUUID { get; set; } = new List<string>(); 
}

public class DeviceDeletePersonMessage
{
    [JsonPropertyName("Action")]
    public string Action { get; set; } = "DeletePerson";
    [JsonPropertyName("Ip")]
    public string Ip { get; set; } = string.Empty;
    [JsonPropertyName("DeviceID")]
    public string DeviceId { get; set; } = string.Empty;
    [JsonPropertyName("info")]
    public DeviceDeletePersonInfo Info { get; set; } = new DeviceDeletePersonInfo();
}