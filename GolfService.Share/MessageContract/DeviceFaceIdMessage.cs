using System.Text.Json.Serialization;

namespace GolfService.Share.MessageContract;

// Info object containing device specific data
public class DeviceInfo
{
    [JsonPropertyName("DeviceID")]
    public string DeviceId { get; set; } = string.Empty;
    
    [JsonPropertyName("Overall")]
    public int Overall { get; set; } = 1;
}

// Message published when a FaceID device triggers an event
public class FaceIdDevicePayloadMessage
{
    [JsonPropertyName("Ip")]
    public string DeviceIp { get; set; } = string.Empty;
    [JsonPropertyName("DeviceID")]
    public string DeviceId { get; set; } = string.Empty;
    
    [JsonPropertyName("Action")]
    public string ActionType { get; set; } = "FrontalFaceSnap";
    
    [JsonPropertyName("info")]
    public DeviceInfo Info { get; set; } = new DeviceInfo();
}
