using System;

namespace GolfService.Application.Common.Dtos.Notifications
{
    public class RegisterDeviceTokenRequest
    {
        public uint MemberId { get; set; }
        public uint TenantId { get; set; }
        public string DeviceToken { get; set; } = string.Empty;
    }
}
