using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Swashbuckle.AspNetCore.Annotations;

namespace GolfService.Application.Common.Dtos.Booking_pitch.RequestDto
{
    public class BookingScheduleFilterDto : BaseRequestDto
    {
        [SwaggerParameter("lấy lịch ngày")]
        public bool is_day { get; set; } = false;
        [SwaggerParameter("lấy lịch tháng")]
        public bool is_fixed { get; set; } = false;
        [SwaggerParameter("lấy lịch sự kiện")]
        public bool is_event { get; set; } = false;
        public List<uint>? member_ids { get; set; } 
        public List<uint>? branch_ids { get; set; }
    }
}
