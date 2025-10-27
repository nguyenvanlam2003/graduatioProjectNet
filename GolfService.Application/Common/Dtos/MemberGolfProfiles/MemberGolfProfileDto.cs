namespace GolfService.Application.Common.Dtos.MemberGolfProfiles
{
    public class MemberGolfProfileCreateDto
    {
        public int MemberId { get; set; }

        public string? Course { get; set; }
        public string? CoachEpga { get; set; }
        public string? CoachOther { get; set; }

        public DateTime? StartDate { get; set; }
        public string? Handicap { get; set; }
        public string? Level { get; set; }  // 'Mới học Golf' | 'Đã biết Golf'

        /* Shared */
        public string? Goal { get; set; }
        public int? CoachFreq { get; set; }
        public int? SelfFreq { get; set; }
        public string? HealthNotes { get; set; }

        /* Beginner-only */
        public string? Handedness { get; set; }
        public string? OtherSports { get; set; }
        public string? GolfSet { get; set; }
        public string? FitnessLevel { get; set; }

        /* Experienced-only */
        public string? YearsExperience { get; set; }
        public string? ImprovementAspects { get; set; }
        public string? Frustrations { get; set; }
        public string? DetailDesc { get; set; }
        public string? HandicapCurrent { get; set; }
        public string? HandicapTarget { get; set; }
        public string? Distance7Iron { get; set; }
        public string? DistanceDriver { get; set; }
        public string? TrainingRoutine { get; set; }
        public string? FavoriteGamePart { get; set; }
    }

    public class MemberGolfProfileUpdateDto
    {
        public int Id { get; set; }
        public string? Level { get; set; } /* level change allowed */
        /* Any field may appear; validation will restrict by level */
        public string? Course { get; set; }
        public string? CoachEpga { get; set; }
        public string? CoachOther { get; set; }
        public DateTime? StartDate { get; set; }
        public string? Handicap { get; set; }
        public string? Goal { get; set; }
        public int? CoachFreq { get; set; }
        public int? SelfFreq { get; set; }
        public string? HealthNotes { get; set; }

        public string? Handedness { get; set; }
        public string? OtherSports { get; set; }
        public string? GolfSet { get; set; }
        public string? FitnessLevel { get; set; }

        public string? YearsExperience { get; set; }
        public string? ImprovementAspects { get; set; }
        public string? Frustrations { get; set; }
        public string? DetailDesc { get; set; }
        public string? HandicapCurrent { get; set; }
        public string? HandicapTarget { get; set; }
        public string? Distance7Iron { get; set; }
        public string? DistanceDriver { get; set; }
        public string? TrainingRoutine { get; set; }
        public string? FavoriteGamePart { get; set; }
    }

    public class MemberGolfProfileResponseDto
    {
        public int Id { get; set; }
        public int MemberId { get; set; }

        public string? FullName { get; set; }
        public string? Gender { get; set; }
        public DateTime? Date_Of_Birth { get; set; }
        public string? Mobile { get; set; }
        public string? Email { get; set; }

        public string? Course { get; set; }
        public string? CoachEpga { get; set; }
        public string? CoachOther { get; set; }
        public DateTime? StartDate { get; set; }
        public string? Handicap { get; set; }
        public string? Level { get; set; }

        public string? Goal { get; set; }
        public int? CoachFreq { get; set; }
        public int? SelfFreq { get; set; }
        public string? HealthNotes { get; set; }

        public string? Handedness { get; set; }
        public string? OtherSports { get; set; }
        public string? GolfSet { get; set; }
        public string? FitnessLevel { get; set; }

        public string? YearsExperience { get; set; }
        public string? ImprovementAspects { get; set; }
        public string? Frustrations { get; set; }
        public string? DetailDesc { get; set; }
        public string? HandicapCurrent { get; set; }
        public string? HandicapTarget { get; set; }
        public string? Distance7Iron { get; set; }
        public string? DistanceDriver { get; set; }
        public string? TrainingRoutine { get; set; }
        public string? FavoriteGamePart { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
