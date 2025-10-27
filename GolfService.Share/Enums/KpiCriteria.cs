using System.Text.Json.Serialization;

namespace GolfService.Share.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum KpiCriteria
{
    NewMembers,      // Số lượng hội viên mới (Người)
    Contracts,       // Số lượng hợp đồng (Hợp đồng)
    Revenue,         // Doanh số (VNĐ)
    TeachingSessions // Số lượng buổi dạy hàng tháng (Buổi)
}