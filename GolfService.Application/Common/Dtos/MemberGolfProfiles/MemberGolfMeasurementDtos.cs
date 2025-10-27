using System;

namespace GolfService.Application.Common.Dtos.MemberGolfProfiles
{
    public static class ClubTypeCatalog
    {
        public static readonly string[] Allowed = {
            "Driver",
            "Gỗ 2","Gỗ 3","Gỗ 4","Gỗ 5","Gỗ 6","Gỗ 7","Gỗ 8","Gỗ 9",
            "Rescue 1","Rescue 2","Rescue 3","Rescue 4","Rescue 5","Rescue 6","Rescue 7","Rescue 8","Rescue 9",
            "Sắt 1","Sắt 2","Sắt 3","Sắt 4","Sắt 5","Sắt 6","Sắt 7","Sắt 8","Sắt 9",
            "48","50","52","54","56","58","60"
        };
    }

    public class MemberGolfMeasurementCreateDto
    {
        public int MemberId { get; set; }
        public DateTime? MeasurementDate { get; set; }
        public string? ClubType { get; set; }
        public int? CarryYards { get; set; }
        public int? TotalYards { get; set; }
        public decimal? AngleAttack { get; set; }
        public decimal? HeightFt { get; set; }
        public decimal? ClubPath { get; set; }
        public decimal? SwingDirection { get; set; }
        public decimal? FaceAngle { get; set; }
        public decimal? SpinRate { get; set; }
    }

    public class MemberGolfMeasurementUpdateDto
    {
        public int Id { get; set; }
        public DateTime? MeasurementDate { get; set; }
        public string? ClubType { get; set; }
        public int? CarryYards { get; set; }
        public int? TotalYards { get; set; }
        public decimal? AngleAttack { get; set; }
        public decimal? HeightFt { get; set; }
        public decimal? ClubPath { get; set; }
        public decimal? SwingDirection { get; set; }
        public decimal? FaceAngle { get; set; }
        public decimal? SpinRate { get; set; }
    }

    public class MemberGolfMeasurementResponseDto
    {
        public int Id { get; set; }
        public int MemberId { get; set; }
        public DateTime MeasurementDate { get; set; }
        public string? ClubType { get; set; }
        public int? CarryYards { get; set; }
        public int? TotalYards { get; set; }
        public decimal? AngleAttack { get; set; }
        public decimal? HeightFt { get; set; }
        public decimal? ClubPath { get; set; }
        public decimal? SwingDirection { get; set; }
        public decimal? FaceAngle { get; set; }
        public decimal? SpinRate { get; set; }
        public string? TrackmanImageUrl { get; set; } // Computed Trackman image URL
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
