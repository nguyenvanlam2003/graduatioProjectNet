using System;
using System.Data;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Dapper;
using GolfService.Application.Common.Dtos.MemberGolfProfiles;
using GolfService.Application.Common.Interfaces.MemberGolfProfiles;
using GolfService.Share.Handler;

namespace GolfService.Infrastructure.Persistence.Repositories.MemberGolfProfiles
{
    public class MemberGolfProfileRepository : IMemberGolfProfileRepository
    {
        private readonly IDbConnection _db;
        private const int DefaultTenantId = 1;

        private static readonly string[] BeginnerOnly = { "Handedness", "OtherSports", "FitnessLevel" };
        private static readonly string[] ExperiencedOnly = {
            "YearsExperience","ImprovementAspects","Frustrations","DetailDesc",
            "HandicapCurrent","HandicapTarget","Distance7Iron","DistanceDriver",
            "TrainingRoutine","FavoriteGamePart"
        };

        public MemberGolfProfileRepository(IDbConnection db /* removed TenantProvider */)
        {
            _db = db;
        }

        public async Task<int> CreateAsync(MemberGolfProfileCreateDto dto, CancellationToken ct)
        {
            if (dto.MemberId <= 0) throw new BadRequestException("member_id required");
            if (string.IsNullOrWhiteSpace(dto.Level)) throw new BadRequestException("level required");

            var member = await _db.QueryFirstOrDefaultAsync(@"
                SELECT m.id,
                       m.full_name AS full_name,
                       m.sex       AS gender,
                       m.birthday  AS date_of_birth,
                       m.tel       AS mobile,
                       m.email     AS email
                FROM members m
                WHERE m.id = @MemberId
                LIMIT 1;",
                new { MemberId = dto.MemberId });

            if (member == null) throw new BadRequestException("Member not found");

            // Mỗi một id chỉ có một profile duy nhất
            var existingProfileId = await _db.ExecuteScalarAsync<int>(
                "SELECT id FROM member_golf_profiles WHERE member_id=@MemberId LIMIT 1;",
                new { MemberId = dto.MemberId });
            if (existingProfileId > 0)
                throw new BadRequestException("Profile already exists for this member");

            const string sql = @"
                INSERT INTO member_golf_profiles
                (
                    tenant_id, member_id,
                    full_name, gender, date_of_birth, mobile, email,
                    course, coach_epga, coach_other,
                    start_date, handicap, level,
                    goal, coach_freq, self_freq, health_notes,
                    handedness, other_sports, golf_set, fitness_level,
                    years_experience, improvement_aspects, frustrations, detail_desc,
                    handicap_current, handicap_target, distance_7iron, distance_driver,
                    training_routine, favorite_game_part,
                    created_at, updated_at
                )
                VALUES
                (
                    @TenantId, @MemberId,
                    @FullName, @Gender, @DateOfBirth, @Mobile, @Email,
                    @Course, @CoachEpga, @CoachOther,
                    @StartDate, @Handicap, @Level,
                    @Goal, @CoachFreq, @SelfFreq, @HealthNotes,
                    @Handedness, @OtherSports, @GolfSet, @FitnessLevel,
                    @YearsExperience, @ImprovementAspects, @Frustrations, @DetailDesc,
                    @HandicapCurrent, @HandicapTarget, @Distance7Iron, @DistanceDriver,
                    @TrainingRoutine, @FavoriteGamePart,
                    NOW(), NOW()
                );
                SELECT LAST_INSERT_ID();";

            var id = await _db.ExecuteScalarAsync<int>(sql, new
            {
                TenantId = DefaultTenantId,
                MemberId = dto.MemberId,
                FullName = (string?)member.full_name,
                Gender = member.gender is bool b ? (b ? "Male" : "Female") : member.gender?.ToString(),
                DateOfBirth = (DateTime?)member.date_of_birth,
                Mobile = (string?)member.mobile,
                Email = (string?)member.email,
                dto.Course,
                CoachEpga = dto.CoachEpga,
                CoachOther = dto.CoachOther,
                dto.StartDate,
                dto.Handicap,
                dto.Level,
                dto.Goal,
                dto.CoachFreq,
                dto.SelfFreq,
                HealthNotes = dto.HealthNotes,
                dto.Handedness,
                OtherSports = dto.OtherSports,
                GolfSet = dto.GolfSet,
                FitnessLevel = dto.FitnessLevel,
                dto.YearsExperience,
                dto.ImprovementAspects,
                dto.Frustrations,
                dto.DetailDesc,
                dto.HandicapCurrent,
                dto.HandicapTarget,
                Distance7Iron = dto.Distance7Iron,
                DistanceDriver = dto.DistanceDriver,
                dto.TrainingRoutine,
                dto.FavoriteGamePart
            });

            return id;
        }

        public async Task<MemberGolfProfileResponseDto?> GetAsync(int id, CancellationToken ct)
        {
            var data = await _db.QueryFirstOrDefaultAsync<MemberGolfProfileResponseDto>(@"
                SELECT
                    id AS Id,
                    tenant_id AS TenantId,
                    member_id AS MemberId,
                    full_name AS FullName,
                    gender AS Gender,
                    date_of_birth AS Date_Of_Birth,
                    mobile AS Mobile,
                    email AS Email,
                    course AS Course,
                    coach_epga AS CoachEpga,
                    coach_other AS CoachOther,
                    start_date AS StartDate,
                    handicap AS Handicap,
                    level AS Level,
                    goal AS Goal,
                    coach_freq AS CoachFreq,
                    self_freq AS SelfFreq,
                    health_notes AS HealthNotes,
                    handedness AS Handedness,
                    other_sports AS OtherSports,
                    golf_set AS GolfSet,
                    fitness_level AS FitnessLevel,
                    years_experience AS YearsExperience,
                    improvement_aspects AS ImprovementAspects,
                    frustrations AS Frustrations,
                    detail_desc AS DetailDesc,
                    handicap_current AS HandicapCurrent,
                    handicap_target AS HandicapTarget,
                    distance_7iron AS Distance7Iron,
                    distance_driver AS DistanceDriver,
                    training_routine AS TrainingRoutine,
                    favorite_game_part AS FavoriteGamePart,
                    created_at AS CreatedAt,
                    updated_at AS UpdatedAt
                FROM member_golf_profiles
                WHERE id = @Id
                LIMIT 1;",
                new { Id = id });

            if (data == null) return null;

            bool isBeginner = data.Level != null &&
                              data.Level.IndexOf("Mới học", StringComparison.OrdinalIgnoreCase) >= 0;

            if (isBeginner)
            {
                foreach (var prop in ExperiencedOnly)
                    typeof(MemberGolfProfileResponseDto).GetProperty(prop)?.SetValue(data, null);
            }
            else
            {
                foreach (var prop in BeginnerOnly)
                    typeof(MemberGolfProfileResponseDto).GetProperty(prop)?.SetValue(data, null);
            }

            return data;
        }

        public async Task<IEnumerable<MemberGolfProfileResponseDto>> GetAllAsync(CancellationToken ct)
        {
            var rows = (await _db.QueryAsync<MemberGolfProfileResponseDto>(@"
                SELECT
                    id AS Id,
                    tenant_id AS TenantId,
                    member_id AS MemberId,
                    full_name AS FullName,
                    gender AS Gender,
                    date_of_birth AS Date_Of_Birth,
                    mobile AS Mobile,
                    email AS Email,
                    course AS Course,
                    coach_epga AS CoachEpga,
                    coach_other AS CoachOther,
                    start_date AS StartDate,
                    handicap AS Handicap,
                    level AS Level,
                    goal AS Goal,
                    coach_freq AS CoachFreq,
                    self_freq AS SelfFreq,
                    health_notes AS HealthNotes,
                    handedness AS Handedness,
                    other_sports AS OtherSports,
                    golf_set AS GolfSet,
                    fitness_level AS FitnessLevel,
                    years_experience AS YearsExperience,
                    improvement_aspects AS ImprovementAspects,
                    frustrations AS Frustrations,
                    detail_desc AS DetailDesc,
                    handicap_current AS HandicapCurrent,
                    handicap_target AS HandicapTarget,
                    distance_7iron AS Distance7Iron,
                    distance_driver AS DistanceDriver,
                    training_routine AS TrainingRoutine,
                    favorite_game_part AS FavoriteGamePart,
                    created_at AS CreatedAt,
                    updated_at AS UpdatedAt
                FROM member_golf_profiles
                ORDER BY created_at DESC;")).ToList();

            foreach (var item in rows)
            {
                bool isBeginner = item.Level != null &&
                                  item.Level.IndexOf("Mới học", StringComparison.OrdinalIgnoreCase) >= 0;
                if (isBeginner)
                {
                    foreach (var prop in ExperiencedOnly)
                        typeof(MemberGolfProfileResponseDto).GetProperty(prop)?.SetValue(item, null);
                }
                else
                {
                    foreach (var prop in BeginnerOnly)
                        typeof(MemberGolfProfileResponseDto).GetProperty(prop)?.SetValue(item, null);
                }
            }

            return rows;
        }

        public async Task UpdateAsync(MemberGolfProfileUpdateDto dto, CancellationToken ct)
        {
            var exists = await _db.ExecuteScalarAsync<int>(
                "SELECT COUNT(1) FROM member_golf_profiles WHERE id=@Id",
                new { dto.Id });
            if (exists == 0)
                throw new NotFoundException("Profile not found");

            var sb = new System.Text.StringBuilder("UPDATE member_golf_profiles SET ");
            var p = new DynamicParameters(new { dto.Id });

            void Add(string column, string propName)
            {
                var pi = typeof(MemberGolfProfileUpdateDto).GetProperty(propName);
                var val = pi?.GetValue(dto);
                if (val != null)
                {
                    sb.Append($"{column}=@{propName},");
                    p.Add(propName, val);
                }
            }

            Add("course", "Course");
            Add("coach_epga", "CoachEpga");
            Add("coach_other", "CoachOther");
            Add("start_date", "StartDate");
            Add("handicap", "Handicap");
            Add("level", "Level");
            Add("goal", "Goal");
            Add("coach_freq", "CoachFreq");
            Add("self_freq", "SelfFreq");
            Add("health_notes", "HealthNotes");

            Add("handedness", "Handedness");
            Add("other_sports", "OtherSports");
            Add("golf_set", "GolfSet");
            Add("fitness_level", "FitnessLevel");

            Add("years_experience", "YearsExperience");
            Add("improvement_aspects", "ImprovementAspects");
            Add("frustrations", "Frustrations");
            Add("detail_desc", "DetailDesc");
            Add("handicap_current", "HandicapCurrent");
            Add("handicap_target", "HandicapTarget");
            Add("distance_7iron", "Distance7Iron");
            Add("distance_driver", "DistanceDriver");
            Add("training_routine", "TrainingRoutine");
            Add("favorite_game_part", "FavoriteGamePart");

            if (sb[sb.Length - 1] == ',')
                sb.Length--;

            sb.Append(", updated_at = NOW() WHERE id=@Id;");

            if (p.ParameterNames.Count() <= 1)
                throw new BadRequestException("No valid fields to update.");

            var affected = await _db.ExecuteAsync(sb.ToString(), p);
            if (affected == 0)
                throw new NotFoundException("Profile not found");
        }

        public async Task DeleteAsync(int id, CancellationToken ct)
        {
            var rows = await _db.ExecuteAsync(
                "DELETE FROM member_golf_profiles WHERE id=@Id",
                new { Id = id });
            if (rows == 0) throw new NotFoundException("Profile not found");
        }
    }
}
