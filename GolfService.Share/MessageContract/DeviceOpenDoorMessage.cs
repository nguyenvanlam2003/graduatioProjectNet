using System.Text.Json.Serialization;

namespace GolfService.Share.MessageContract;

public class DeviceOpenDoorInfo
{
    [JsonPropertyName("DeviceID")]
    public string DeviceId { get; set; } = string.Empty;
    [JsonPropertyName("status")]
    public int Status { get; set; } = 1;
}

public class DeviceOpenDoorMessage
{
    [JsonPropertyName("Action")]
    public string Action { get; set; } = "OpenDoor";
    [JsonPropertyName("Ip")]
    public string Ip { get; set; } = string.Empty;
    [JsonPropertyName("DeviceID")]
    public string DeviceId { get; set; } = string.Empty;
    [JsonPropertyName("info")]
    public DeviceOpenDoorInfo Info { get; set; } = new DeviceOpenDoorInfo();
}