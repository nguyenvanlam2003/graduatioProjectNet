namespace GolfService.Application.Common.Dtos.Reports.ReportTeachingAssistantDailySchedule
{
    /// <summary>
    /// Dòng dữ liệu cho báo cáo chi tiết lịch học Trợ giảng theo ngày.
    /// </summary>
    public class ReportTeachingAssistantDailyScheduleDto
    {
        /// <summary>Ngày (yyyy-MM-dd)</summary>
        public string? Date { get; set; }

        /// <summary>Tên Trợ giảng (Teaching Assistant)</summary>
        public string? Assistant { get; set; }

        /// <summary>Tên Huấn luyện viên (HLV)</summary>
        public string? Coach { get; set; }

        /// <summary>Tên học viên</summary>
        public string? Member { get; set; }

        /// <summary>Tên gói tập (từ tableprices.name)</summary>
        public string? Package { get; set; }

        /// <summary>Giờ vào (HH:mm:ss)</summary>
        public string? TimeIn { get; set; }

        /// <summary>Giờ ra (HH:mm:ss)</summary>
        public string? TimeOut { get; set; }

        /// <summary>Số giờ luyện tập (làm tròn 2 chữ số thập phân)</summary>
        public decimal? Hours { get; set; }

        /// <summary>Trạng thái: "Đã hủy" | "Khách không đến" | "Đã tập"</summary>
        public string? Status { get; set; }
    }
}