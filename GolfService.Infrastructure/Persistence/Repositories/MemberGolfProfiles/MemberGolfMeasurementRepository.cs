using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Dapper;
using GolfService.Application.Common.Dtos.MemberGolfProfiles;
using GolfService.Application.Common.Interfaces.MemberGolfProfiles;
using GolfService.Share.Handler;

namespace GolfService.Infrastructure.Persistence.Repositories.MemberGolfProfiles
{
    public class MemberGolfMeasurementRepository : IMemberGolfMeasurementRepository
    {
        private readonly IDbConnection _db;
        private const int DefaultTenantId = 1;

        // Still kept for backward compatibility with path-based legacy retrieval logic in GetTrackmanImageAsync.
        private readonly string _trackmanImageDiskFolder =
            Path.Combine(AppContext.BaseDirectory, "uploads", "trackman");

        public MemberGolfMeasurementRepository(IDbConnection db)
        {
            _db = db;
        }

        public async Task<int> CreateAsync(MemberGolfMeasurementCreateDto dto, CancellationToken ct)
        {
            if (dto.MemberId <= 0) throw new BadRequestException("member_id required");
            if (string.IsNullOrWhiteSpace(dto.ClubType)) throw new BadRequestException("club_type required");
            if (!ClubTypeCatalog.Allowed.Contains(dto.ClubType, StringComparer.OrdinalIgnoreCase))
                throw new BadRequestException("club_type invalid");

            var memberExists = await _db.ExecuteScalarAsync<int>(
                "SELECT COUNT(1) FROM members WHERE id=@Id", new { Id = dto.MemberId });
            if (memberExists == 0) throw new BadRequestException("Member not found");

            var id = await _db.ExecuteScalarAsync<int>(@"
                INSERT INTO member_golf_measurements
                (
                    tenant_id,
                    member_id,
                    measurement_date,
                    club_type,
                    carry_yards,
                    total_yards,
                    angle_attack,
                    height_ft,
                    club_path,
                    swing_direction,
                    face_angle,
                    spin_rate,
                    created_at,
                    updated_at
                )
                VALUES
                (
                    @TenantId,
                    @MemberId,
                    @MeasurementDate,
                    @ClubType,
                    @CarryYards,
                    @TotalYards,
                    @AngleAttack,
                    @HeightFt,
                    @ClubPath,
                    @SwingDirection,
                    @FaceAngle,
                    @SpinRate,
                    NOW(),
                    NOW()
                );
                SELECT LAST_INSERT_ID();",
                new
                {
                    TenantId = DefaultTenantId,
                    MemberId = dto.MemberId,
                    MeasurementDate = dto.MeasurementDate ?? DateTime.UtcNow,
                    dto.ClubType,
                    dto.CarryYards,
                    dto.TotalYards,
                    dto.AngleAttack,
                    dto.HeightFt,
                    dto.ClubPath,
                    dto.SwingDirection,
                    dto.FaceAngle,
                    dto.SpinRate
                });

            return id;
        }

        public async Task<MemberGolfMeasurementResponseDto?> GetAsync(int id, CancellationToken ct)
        {
            return await _db.QueryFirstOrDefaultAsync<MemberGolfMeasurementResponseDto>(@"
                SELECT
                    id AS Id,
                    member_id AS MemberId,
                    measurement_date AS MeasurementDate,
                    club_type AS ClubType,
                    carry_yards AS CarryYards,
                    total_yards AS TotalYards,
                    angle_attack AS AngleAttack,
                    height_ft AS HeightFt,
                    club_path AS ClubPath,
                    swing_direction AS SwingDirection,
                    face_angle AS FaceAngle,
                    spin_rate AS SpinRate,
                    created_at AS CreatedAt,
                    updated_at AS UpdatedAt
                FROM member_golf_measurements
                WHERE id=@Id
                LIMIT 1;", new { Id = id });
        }

        public async Task<IEnumerable<MemberGolfMeasurementResponseDto>> GetAllAsync(int? memberId, CancellationToken ct)
        {
            return await _db.QueryAsync<MemberGolfMeasurementResponseDto>(@"
                SELECT
                    id AS Id,
                    member_id AS MemberId,
                    measurement_date AS MeasurementDate,
                    club_type AS ClubType,
                    carry_yards AS CarryYards,
                    total_yards AS TotalYards,
                    angle_attack AS AngleAttack,
                    height_ft AS HeightFt,
                    club_path AS ClubPath,
                    swing_direction AS SwingDirection,
                    face_angle AS FaceAngle,
                    spin_rate AS SpinRate,
                    created_at AS CreatedAt,
                    updated_at AS UpdatedAt
                FROM member_golf_measurements
                WHERE (@MemberId IS NULL OR member_id=@MemberId)
                ORDER BY measurement_date DESC, id DESC;", new { MemberId = memberId });
        }

        public async Task UpdateAsync(MemberGolfMeasurementUpdateDto dto, CancellationToken ct)
        {
            var exists = await _db.ExecuteScalarAsync<int>(
                "SELECT COUNT(1) FROM member_golf_measurements WHERE id=@Id",
                new { dto.Id });
            if (exists == 0) throw new NotFoundException("Measurement not found");

            if (dto.ClubType != null &&
                !ClubTypeCatalog.Allowed.Contains(dto.ClubType, StringComparer.OrdinalIgnoreCase))
                throw new BadRequestException("club_type invalid");

            var sb = new System.Text.StringBuilder("UPDATE member_golf_measurements SET ");
            var p = new DynamicParameters(new { dto.Id });

            void Add(string column, string prop)
            {
                var pi = typeof(MemberGolfMeasurementUpdateDto).GetProperty(prop);
                var val = pi?.GetValue(dto);
                if (val != null)
                {
                    sb.Append($"{column}=@{prop},");
                    p.Add(prop, val);
                }
            }

            Add("measurement_date", "MeasurementDate");
            Add("club_type", "ClubType");
            Add("carry_yards", "CarryYards");
            Add("total_yards", "TotalYards");
            Add("angle_attack", "AngleAttack");
            Add("height_ft", "HeightFt");
            Add("club_path", "ClubPath");
            Add("swing_direction", "SwingDirection");
            Add("face_angle", "FaceAngle");
            Add("spin_rate", "SpinRate");

            if (sb[sb.Length - 1] == ',') sb.Length--;
            sb.Append(", updated_at = NOW() WHERE id=@Id;");

            if (p.ParameterNames.Count() <= 1)
                throw new BadRequestException("No valid fields to update.");

            var affected = await _db.ExecuteAsync(sb.ToString(), p);
            if (affected == 0)
                throw new NotFoundException("Measurement not found");
        }

        public async Task DeleteAsync(int id, CancellationToken ct)
        {
            var rows = await _db.ExecuteAsync(
                "DELETE FROM member_golf_measurements WHERE id=@Id",
                new { Id = id });
            if (rows == 0)
                throw new NotFoundException("Measurement not found");
        }

        // BLOB retrieval kept separate
        public async Task<(byte[] Data, string ContentType)?> GetTrackmanImageAsync(int id, CancellationToken ct)
        {
            var sql = @"SELECT trackman_image, trackman_image_content_type
                        FROM member_golf_measurements
                        WHERE id=@Id
                        LIMIT 1;";
            var row = await _db.QueryFirstOrDefaultAsync(sql, new { Id = id });
            if (row == null) return null;

            object rawImage = row.trackman_image;
            string? dbContentType = row.trackman_image_content_type as string;

            if (rawImage == null || rawImage is DBNull) return null;

            byte[]? data = null;
            switch (rawImage)
            {
                case byte[] bytes:
                    data = bytes;
                    break;
                case string str:
                    if (string.IsNullOrWhiteSpace(str)) return null;
                    if (LooksLikeBase64(str))
                    {
                        try { data = Convert.FromBase64String(NormalizeBase64(str)); } catch { }
                    }
                    if (data == null)
                    {
                        var candidate = Path.IsPathRooted(str)
                            ? str
                            : Path.Combine(_trackmanImageDiskFolder, str);
                        if (File.Exists(candidate))
                            data = File.ReadAllBytes(candidate);
                    }
                    break;
                default:
                    try
                    {
                        if (rawImage is IConvertible conv)
                        {
                            var s2 = conv.ToString(System.Globalization.CultureInfo.InvariantCulture);
                            if (!string.IsNullOrEmpty(s2) && LooksLikeBase64(s2))
                                data = Convert.FromBase64String(NormalizeBase64(s2));
                        }
                    }
                    catch { }
                    break;
            }

            if (data == null) return null;

            var contentType = !string.IsNullOrWhiteSpace(dbContentType)
                ? dbContentType
                : DetectMime(data) ?? "application/octet-stream";

            return (data, contentType);
        }

        public async Task<bool> SetTrackmanImageAsync(int id, byte[] data, string contentType, long size, CancellationToken ct)
        {
            var sql = @"
                UPDATE member_golf_measurements
                SET trackman_image = @Img,
                    trackman_image_content_type = @Ct,
                    trackman_image_size = @Sz,
                    updated_at = NOW()
                WHERE id = @Id;";
            var affected = await _db.ExecuteAsync(sql, new
            {
                Img = data,
                Ct = contentType,
                Sz = size,
                Id = id
            });
            return affected > 0;
        }

        public async Task<bool> RemoveTrackmanImageAsync(int id, CancellationToken ct)
        {
            var sql = @"
                UPDATE member_golf_measurements
                SET trackman_image = NULL,
                    trackman_image_content_type = NULL,
                    trackman_image_size = NULL,
                    updated_at = NOW()
                WHERE id = @Id;";
            var affected = await _db.ExecuteAsync(sql, new { Id = id });
            return affected > 0;
        }

        private static bool LooksLikeBase64(string input)
        {
            input = input.Trim();
            if (input.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            {
                var comma = input.IndexOf(',');
                if (comma > 0) input = input[(comma + 1)..];
            }
            if (input.Length < 8 || input.Length % 4 != 0) return false;
            foreach (var c in input)
            {
                if (!(c == '+' || c == '/' || c == '=' ||
                      (c >= 'A' && c <= 'Z') ||
                      (c >= 'a' && c <= 'z') ||
                      (c >= '0' && c <= '9')))
                    return false;
            }
            return input.Contains('=') || input.Contains('/') || input.Contains('+');
        }

        private static string NormalizeBase64(string input)
        {
            input = input.Trim();
            if (input.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            {
                var comma = input.IndexOf(',');
                if (comma > 0) input = input[(comma + 1)..];
            }
            return input.Replace("\r", "").Replace("\n", "");
        }

        private static string? DetectMime(byte[] data)
        {
            if (data.Length >= 12)
            {
                if (data[0] == 0x89 && data[1] == 0x50 && data[2] == 0x4E && data[3] == 0x47) return "image/png";
                if (data[0] == 0xFF && data[1] == 0xD8) return "image/jpeg";
                if (data[0] == 0x47 && data[1] == 0x49 && data[2] == 0x46) return "image/gif";
                if (data[0] == 0x52 && data[1] == 0x49 && data[2] == 0x46 && data[3] == 0x46 &&
                    data[8] == 0x57 && data[9] == 0x45 && data[10] == 0x42 && data[11] == 0x50) return "image/webp";
            }
            return null;
        }
    }
}
