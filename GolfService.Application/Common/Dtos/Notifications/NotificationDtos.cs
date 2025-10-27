using System;
using System.Collections.Generic;

namespace GolfService.Application.Common.Dtos.Notifications
{
    public class CreateNotificationRequest
    {
        public uint CauserId { get; set; }
        public uint SubjectId { get; set; }
        public string? SubjectType { get; set; } = null;

        public string Title { get; set; } = "";
        public string Body { get; set; } = "";

        // Giữ refer để ánh xạ id nghiệp vụ (vd: booking_id)
        public uint? ReferId { get; set; } = null;
        public IEnumerable<uint>? ReferIds { get; set; } = null;
    }

    public class NotificationListItem
    {
        public ulong Id { get; set; }
        public string Title { get; set; } = "";
        public string Body { get; set; } = "";
        public string Topic { get; set; } = "";
        public uint CauserId { get; set; }
        public string? CauserType { get; set; }
        public uint SubjectId { get; set; }
        public string? SubjectType { get; set; }
        public DateTime CreatedAt { get; set; }
        public int Read { get; set; }
    }

    public class NotificationDetail : NotificationListItem
    {
        public uint? TenantId { get; set; }
        public uint? ReferId { get; set; }
        public string? ReferIds { get; set; }
    }

    public class NotificationListQuery
    {
        public uint MemberId { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }

    public class PagedResult<T>
    {
        public int Page { get; set; }
        public int PageSize { get; set; }
        public long Total { get; set; }
        public IEnumerable<T> Data { get; set; } = new List<T>();
    }
}
