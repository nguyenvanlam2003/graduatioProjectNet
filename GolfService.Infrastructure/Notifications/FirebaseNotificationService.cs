using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Dapper;
using FirebaseAdmin;
using FirebaseAdmin.Messaging;
using GolfService.Application.Common.Dtos.Notifications;
using GolfService.Application.Common.Interfaces.Notifications;
using Google.Apis.Auth.OAuth2;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace GolfService.Infrastructure.Notifications
{
    public class FirebaseNotificationService : INotificationService
    {
        private static readonly object _fbLock = new();
        private static FirebaseApp? _firebaseStaticApp;

        private readonly IDbConnection _db;
        private readonly IConfiguration _config;
        private readonly ILogger<FirebaseNotificationService>? _logger;

        public FirebaseNotificationService(
            IDbConnection dbConnection,
            IConfiguration configuration,
            ILogger<FirebaseNotificationService>? logger = null)
        {
            _db = dbConnection;
            _config = configuration;
            _logger = logger;
            EnsureFirebaseInitialized();
        }

        private void EnsureFirebaseInitialized()
        {
            if (_firebaseStaticApp != null) return;
            lock (_fbLock)
            {
                if (_firebaseStaticApp != null) return;

                if (FirebaseApp.DefaultInstance != null)
                {
                    _firebaseStaticApp = FirebaseApp.DefaultInstance;
                    _logger?.LogInformation("Reusing existing Firebase DefaultInstance.");
                    return;
                }

                var credPath = _config["Firebase:CredentialsPath"];
                var inlineJson = _config["Firebase:ServiceAccountJson"];
                try
                {
                    GoogleCredential credential;
                    if (!string.IsNullOrWhiteSpace(credPath))
                    {
                        if (!System.IO.Path.IsPathRooted(credPath))
                        {
                            var baseDir = AppContext.BaseDirectory;
                            var combined = System.IO.Path.Combine(baseDir, credPath);
                            if (System.IO.File.Exists(combined))
                                credPath = combined;
                        }
                        if (!System.IO.File.Exists(credPath))
                        {
                            _logger?.LogError("Firebase credential file not found at path: {Path}", credPath);
                            return;
                        }
                        credential = GoogleCredential.FromFile(credPath);
                    }
                    else if (!string.IsNullOrWhiteSpace(inlineJson))
                    {
                        credential = GoogleCredential.FromJson(inlineJson);
                    }
                    else
                    {
                        var envPath = Environment.GetEnvironmentVariable("GOOGLE_APPLICATION_CREDENTIALS");
                        if (!string.IsNullOrEmpty(envPath) && System.IO.File.Exists(envPath))
                            credential = GoogleCredential.FromFile(envPath);
                        else
                        {
                            _logger?.LogWarning("No Firebase credentials found. Push disabled.");
                            return;
                        }
                    }

                    _firebaseStaticApp = FirebaseApp.Create(new AppOptions { Credential = credential });
                    _logger?.LogInformation("Firebase app initialized successfully.");
                }
                catch (Exception ex)
                {
                    _logger?.LogError(ex, "Failed to initialize Firebase app.");
                }
            }
        }

        public async Task<ulong> SendBookingCreatedAsync(uint bookingId, uint memberId, uint causerUserId, string title, string body, CancellationToken ct = default)
            => await CreateAndSendAsync(BuildBookingRequest(bookingId, memberId, causerUserId, title, body), ct);

        public async Task<ulong> SendBookingCanceledAsync(uint bookingId, uint memberId, uint causerUserId, string title, string body, CancellationToken ct = default)
            => await CreateAndSendAsync(BuildBookingRequest(bookingId, memberId, causerUserId, title, body), ct);

        public async Task<ulong> SendBookingConfirmedAsync(uint bookingId, uint memberId, uint causerUserId, string title, string body, CancellationToken ct = default)
            => await CreateAndSendAsync(BuildBookingRequest(bookingId, memberId, causerUserId, title, body), ct);

        private static CreateNotificationRequest BuildBookingRequest(uint bookingId, uint memberId, uint causerId, string title, string body)
            => new()
            {
                SubjectId = memberId,
                SubjectType = "member",
                CauserId = causerId,
                Title = title,
                Body = body,
                ReferId = bookingId
            };

        public async Task<ulong> CreateAndSendAsync(CreateNotificationRequest request, CancellationToken ct = default)
        {
            if (request.SubjectId == 0)
                throw new ArgumentException("SubjectId (member target) is required and must be > 0.");

            static string? NormalizeText(string? s) =>
                string.IsNullOrWhiteSpace(s) || string.Equals(s, "string", StringComparison.OrdinalIgnoreCase)
                    ? null
                    : s;

            var normSubjectType = NormalizeText(request.SubjectType);
            uint? normReferId = request.ReferId.HasValue && request.ReferId.Value > 0 ? request.ReferId : null;
            string? normReferIds = null;
            if (request.ReferIds != null)
            {
                var filtered = request.ReferIds.Where(x => x > 0).ToArray();
                if (filtered.Length > 0)
                    normReferIds = JsonSerializer.Serialize(filtered);
            }

            var user = await _db.QueryFirstOrDefaultAsync<dynamic>(
                "SELECT id, tenant_id FROM users WHERE id=@id LIMIT 1", new { id = request.CauserId });
            if (user == null) throw new InvalidOperationException("Causer user not found.");
            uint tenantId = (uint)user.tenant_id;

            // build topic
            var topic = await BuildTopicAsync(tenantId, request.SubjectId, ct);

            const string insertNotificationSql = @"INSERT INTO notifications
                (topic, title, body, causer_id, causer_type, subject_id, subject_type, tenant_id, type, refer_id, refer_ids, created_at, updated_at)
                VALUES (@topic,@title,@body,@causer_id,@causer_type,@subject_id,@subject_type,@tenant_id,@type,@refer_id,@refer_ids,NOW(),NOW());
                SELECT LAST_INSERT_ID();";

            const string DefaultCauserType = "App\\Models\\Access\\User\\User";

            var newIdLong = await _db.ExecuteScalarAsync<long>(insertNotificationSql, new
            {
                topic,
                title = request.Title,
                body = request.Body,
                causer_id = request.CauserId,
                causer_type = DefaultCauserType,
                subject_id = request.SubjectId,
                subject_type = normSubjectType,
                tenant_id = tenantId,
                type = "booking_notification",
                refer_id = normReferId,
                refer_ids = normReferIds
            });

            ulong newId = (ulong)newIdLong;

            const string insertMemberRel = @"INSERT INTO member_notifications
                    (member_id, notification_id, sender_id, `read`, created_at, updated_at)
                    VALUES (@member_id, @notification_id, @sender_id, 0, NOW(), NOW());";

            await _db.ExecuteAsync(insertMemberRel, new
            {
                member_id = request.SubjectId,
                notification_id = newIdLong,
                sender_id = request.CauserId
            });

            var sent = await TrySendFirebaseAsync(topic!, request.Title, request.Body, ct);
            _logger?.LogInformation("Push result for notificationId={Id}: sent={Sent}", newId, sent);
            return newId;
        }

        // Cho API GetTopic dùng lại
        public async Task<string?> BuildTopicAsync(uint tenantId, uint memberId, CancellationToken ct = default)
        {
            var tenantCode = await ResolveTenantCodeAsync(tenantId) ?? tenantId.ToString();

            var member = await _db.QueryFirstOrDefaultAsync<dynamic>(
                "SELECT id, tel FROM members WHERE id=@id LIMIT 1", new { id = memberId });
            var userName = member?.tel ?? "unknown";

            var topicPrefix = _config["Firebase:DefaultTopicPrefix"] ?? "loyalty.notification";
            return $"{topicPrefix}.{tenantCode}.{userName}";
        }

        public async Task<PagedResult<NotificationListItem>> ListAsync(NotificationListQuery query, CancellationToken ct = default)
        {
            if (query.MemberId == 0)
            {
                int offset = (query.Page - 1) * query.PageSize;
                const string countAllSql = @"SELECT COUNT(*) FROM notifications";
                const string listAllSql = @"
                    SELECT
                        n.id         AS Id,
                        n.title      AS Title,
                        n.body       AS Body,
                        n.topic      AS Topic,
                        n.causer_id  AS CauserId,
                        n.causer_type AS CauserType,
                        n.subject_id AS SubjectId,
                        n.subject_type AS SubjectType,
                        n.created_at AS CreatedAt,
                        0            AS `Read`
                    FROM notifications n
                    ORDER BY n.created_at DESC
                    LIMIT @pageSize OFFSET @offset";

                var totalAll = await _db.ExecuteScalarAsync<long>(countAllSql);
                var rowsAll = await _db.QueryAsync<NotificationListItem>(listAllSql, new
                {
                    pageSize = query.PageSize,
                    offset
                });
                return new PagedResult<NotificationListItem>
                {
                    Page = query.Page,
                    PageSize = query.PageSize,
                    Total = totalAll,
                    Data = rowsAll
                };
            }

            int memberOffset = (query.Page - 1) * query.PageSize;
            const string countSql = @"SELECT COUNT(*) FROM member_notifications mn
                                      JOIN notifications n ON n.id = mn.notification_id
                                      WHERE mn.member_id=@memberId";
            const string listSql = @"
            SELECT
                n.id           AS Id,
                n.title        AS Title,
                n.body         AS Body,
                n.topic        AS Topic,
                n.causer_id    AS CauserId,
                n.causer_type  AS CauserType,
                n.subject_id   AS SubjectId,
                n.subject_type AS SubjectType,
                n.created_at   AS CreatedAt,
                mn.`read`      AS `Read`
            FROM member_notifications mn
            JOIN notifications n ON n.id = mn.notification_id
            WHERE mn.member_id = @memberId
            ORDER BY n.created_at DESC
            LIMIT @pageSize OFFSET @offset";

            var total = await _db.ExecuteScalarAsync<long>(countSql, new { memberId = query.MemberId });
            var rows = await _db.QueryAsync<NotificationListItem>(listSql, new
            {
                memberId = query.MemberId,
                pageSize = query.PageSize,
                offset = memberOffset
            });
            return new PagedResult<NotificationListItem>
            {
                Page = query.Page,
                PageSize = query.PageSize,
                Total = total,
                Data = rows
            };
        }

        public async Task<NotificationDetail?> GetDetailAsync(ulong id, uint memberId, CancellationToken ct = default)
        {
            if (memberId == 0)
            {
                const string sqlAll = @"
                SELECT
                    n.id           AS Id,
                    n.title        AS Title,
                    n.body         AS Body,
                    n.topic        AS Topic,
                    n.causer_id    AS CauserId,
                    n.causer_type  AS CauserType,
                    n.subject_id   AS SubjectId,
                    n.subject_type AS SubjectType,
                    n.tenant_id    AS TenantId,
                    n.refer_id     AS ReferId,
                    n.refer_ids    AS ReferIds,
                    n.created_at   AS CreatedAt,
                    0              AS `Read`
                FROM notifications n
                WHERE n.id = @id
                LIMIT 1";
                return await _db.QueryFirstOrDefaultAsync<NotificationDetail>(sqlAll, new { id });
            }

            const string sql = @"
            SELECT
                n.id           AS Id,
                n.title        AS Title,
                n.body         AS Body,
                n.topic        AS Topic,
                n.causer_id    AS CauserId,
                n.causer_type  AS CauserType,
                n.subject_id   AS SubjectId,
                n.subject_type AS SubjectType,
                n.tenant_id    AS TenantId,
                n.refer_id     AS ReferId,
                n.refer_ids    AS ReferIds,
                n.created_at   AS CreatedAt,
                mn.`read`      AS `Read`
            FROM member_notifications mn
            JOIN notifications n ON n.id = mn.notification_id
            WHERE mn.member_id = @memberId
              AND n.id = @id
            LIMIT 1";
            return await _db.QueryFirstOrDefaultAsync<NotificationDetail>(sql, new { id, memberId });
        }

        public async Task<bool> MarkReadAsync(ulong notificationId, uint memberId, CancellationToken ct = default)
        {
            if (memberId == 0) return false;
            const string sql = @"UPDATE member_notifications
                                 SET `read` = 1, updated_at = NOW()
                                 WHERE member_id=@memberId AND notification_id=@notificationId";
            var affected = await _db.ExecuteAsync(sql, new { notificationId, memberId });
            return affected > 0;
        }

        public async Task<bool> MarkReadByMemberNotificationRowAsync(ulong memberNotificationRowId, CancellationToken ct = default)
        {
            const string sql = @"UPDATE member_notifications
                                 SET `read` = 1, updated_at = NOW()
                                 WHERE id=@id";
            var affected = await _db.ExecuteAsync(sql, new { id = memberNotificationRowId });
            return affected > 0;
        }

        private async Task<string?> ResolveTenantCodeAsync(uint tenantId)
        {
            const string probeSql = @"SELECT COLUMN_NAME 
                                      FROM information_schema.COLUMNS 
                                      WHERE TABLE_SCHEMA = DATABASE() 
                                        AND TABLE_NAME='tenants'
                                        AND COLUMN_NAME IN ('code','tenant_code','slug')";
            var cols = (await _db.QueryAsync<string>(probeSql)).ToHashSet(StringComparer.OrdinalIgnoreCase);
            string? column = cols.Contains("code") ? "code"
                            : cols.Contains("tenant_code") ? "tenant_code"
                            : cols.Contains("slug") ? "slug"
                            : null;
            if (column == null)
            {
                _logger?.LogWarning("No tenant code column found; using tenantId.");
                return null;
            }
            var sql = $"SELECT {column} FROM tenants WHERE id=@id LIMIT 1";
            try
            {
                return await _db.ExecuteScalarAsync<string>(sql, new { id = tenantId });
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Failed to fetch tenant code using column {Column}", column);
                return null;
            }
        }

        private async Task<bool> TrySendFirebaseAsync(string topic, string title, string body, CancellationToken ct)
        {
            try
            {
                if (_firebaseStaticApp == null)
                {
                    _logger?.LogWarning("Firebase app not initialized, skip push.");
                    return false;
                }

                var messaging = FirebaseMessaging.GetMessaging(_firebaseStaticApp);
                var message = new Message
                {
                    Topic = topic,
                    Notification = new FirebaseAdmin.Messaging.Notification
                    {
                        Title = title,
                        Body = body
                    },
                    Data = new Dictionary<string, string>
                    {
                        { "title", title },
                        { "body", body }
                    }
                };

                var messageId = await messaging.SendAsync(message, ct);
                _logger?.LogInformation("FCM sent. topic={Topic}, messageId={MessageId}", topic, messageId);
                return true;
            }
            catch (FirebaseMessagingException fcmEx)
            {
                _logger?.LogError(fcmEx, "FCM send failed. topic={Topic}, error={Error}", topic, fcmEx.MessagingErrorCode);
                return false;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Send Firebase notification failed. topic={Topic}", topic);
                return false;
            }
        }

        public async Task<bool> RegisterDeviceTokenAsync(RegisterDeviceTokenRequest req, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(req.DeviceToken))
                return false;

            if (_firebaseStaticApp == null && FirebaseApp.DefaultInstance == null)
            {
                _logger?.LogWarning("Firebase not initialized; cannot subscribe token.");
                return false;
            }

            var tenantCode = await ResolveTenantCodeAsync(req.TenantId) ?? req.TenantId.ToString();
            var tel = await _db.ExecuteScalarAsync<string>(
                "SELECT tel FROM members WHERE id=@id LIMIT 1", new { id = req.MemberId });
            var userName = tel ?? req.MemberId.ToString();
            var topicPrefix = _config["Firebase:DefaultTopicPrefix"] ?? "loyalty.notification";
            var topic = $"{topicPrefix}.{tenantCode}.{userName}";

            try
            {
                var messaging = FirebaseMessaging.GetMessaging(_firebaseStaticApp ?? FirebaseApp.DefaultInstance);
                var resp = await messaging.SubscribeToTopicAsync(new[] { req.DeviceToken }, topic);
                bool ok = resp.SuccessCount > 0;
                if (ok)
                    _logger?.LogInformation("Subscribed token. topic={Topic} success={Succ} fail={Fail}", topic, resp.SuccessCount, resp.FailureCount);
                else
                    _logger?.LogWarning("Subscribe failed. topic={Topic} success={Succ} fail={Fail}", topic, resp.SuccessCount, resp.FailureCount);
                return ok;
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Failed to subscribe token to topic {Topic}", topic);
                return false;
            }
        }
    }
}
