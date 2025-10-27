using Swashbuckle.AspNetCore.Annotations;

namespace GolfService.Application.Common.Dtos.Reports.CourseMembershipSummary.RequestDto
{
    public class CourseMemberFilterDto : BaseRequestDto
    {
        [SwaggerParameter("Tháng bắt đầu, định dạng yyyy-MM")]
        public new string fromDate { get; set; } = "";
        [SwaggerParameter("Tháng kết thúc, định dạng yyyy-MM")]
        public new string toDate { get; set; } = "";
        [SwaggerParameter("Danh sách id chi nhánh")]
        public List<int>? branches { get; set; } = new List<int>();
        [SwaggerParameter("Loại gói: 0-thẻ hội viên, 2- gói khóa học , mặc định tất cả")]
        public int? order_type { get; set; }
        [SwaggerParameter("Trạng thái dịch vụ: 0-còn hiệu lực, 1-hết hiệu lực, mặc định lấy tất cả.")]
        public int? order_status { get; set; }
    }
}
