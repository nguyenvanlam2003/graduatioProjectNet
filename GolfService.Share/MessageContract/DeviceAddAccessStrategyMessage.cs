using System.Text.Json.Serialization;

namespace GolfService.Share.MessageContract;

public class TimeRangeDto
{
    [JsonPropertyName("startTime")]
    public TimeOnly StartTime { get; set; }
    [JsonPropertyName("endTime")]
    public TimeOnly EndTime { get; set; }
}

public class DeviceAddAccessStrategyInfo
{
    [JsonPropertyName("strategyID")]
    public int StrategyId { get; set; }
    [JsonPropertyName("strategyName")]
    public string StrategyName { get; set; } = "FullAccess";
    [JsonPropertyName("accessNumLimit")]
    public int AccessNumLimit { get; set; }
    [JsonPropertyName("allowCnt")]
    public int AllowCnt { get; set; }
    [JsonPropertyName("startDate")]
    public DateTime StartDate { get; set; }
    [JsonPropertyName("endDate")]
    public DateTime EndDate { get; set; }
    [JsonPropertyName("monday")]
    public List<TimeRangeDto> Monday { get; set; } = new List<TimeRangeDto>();
    [JsonPropertyName("tuesday")]
    public List<TimeRangeDto> Tuesday { get; set; } = new List<TimeRangeDto>();
    [JsonPropertyName("wednesday")]
    public List<TimeRangeDto> Wednesday { get; set; } = new List<TimeRangeDto>();
    [JsonPropertyName("thursday")]
    public List<TimeRangeDto> Thursday { get; set; } = new List<TimeRangeDto>();
    [JsonPropertyName("friday")]
    public List<TimeRangeDto> Friday { get; set; } = new List<TimeRangeDto>();
    [JsonPropertyName("saturday")]
    public List<TimeRangeDto> Saturday { get; set; } = new List<TimeRangeDto>();
    [JsonPropertyName("sunday")]
    public List<TimeRangeDto> Sunday { get; set; } = new List<TimeRangeDto>();
}

public class DeviceAddAccessStrategyMessage
{
    [JsonPropertyName("Action")]
    public string Action { get; set; } = "AddAccessStrategy";
    [JsonPropertyName("Ip")]
    public string Ip { get; set; } = string.Empty;
    [JsonPropertyName("DeviceID")]
    public string DeviceId { get; set; } = string.Empty;
    [JsonPropertyName("info")]
    public DeviceAddAccessStrategyInfo Info { get; set; } = new DeviceAddAccessStrategyInfo();
}