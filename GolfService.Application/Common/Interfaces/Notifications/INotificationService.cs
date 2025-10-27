using GolfService.Application.Common.Dtos.Notifications;
using System.Threading.Tasks;

namespace GolfService.Application.Common.Interfaces.Notifications
{
    public interface INotificationService
    {
        Task<ulong> CreateAndSendAsync(CreateNotificationRequest request, CancellationToken ct = default);
        Task<PagedResult<NotificationListItem>> ListAsync(NotificationListQuery query, CancellationToken ct = default);
        Task<NotificationDetail?> GetDetailAsync(ulong id, uint memberId, CancellationToken ct = default);
        Task<bool> MarkReadAsync(ulong id, uint memberId, CancellationToken ct = default);
        Task<bool> MarkReadByMemberNotificationRowAsync(ulong memberNotificationRowId, CancellationToken ct = default);
        Task<ulong> SendBookingCreatedAsync(uint bookingId, uint memberId, uint causerUserId, string title, string body, CancellationToken ct = default);
        Task<ulong> SendBookingCanceledAsync(uint bookingId, uint memberId, uint causerUserId, string title, string body, CancellationToken ct = default);
        Task<ulong> SendBookingConfirmedAsync(uint bookingId, uint memberId, uint causerUserId, string title, string body, CancellationToken ct = default);
        Task<bool> RegisterDeviceTokenAsync(RegisterDeviceTokenRequest req, CancellationToken ct = default);
    }
}
