using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GolfService.Application.Common.Dtos.Booking_pitch.RequestDto;
public class MoveScheduleReqDto
{
    public int booking_id { get;set; } // id của lịch con đã hủy 
    public string? start_date { get; set; }  // Ngày bắt đầu, định dạng yyyy-MM-dd
    public string? time_start { get; set; }  // Thời gian bắt đầu, định dạng HH:mm:ss
    public string? time_end { get; set; }// Thời gian kết thúc, định dạng HH:mm:ss
    public uint? line_id { get; set; }
    public uint? user_id { get; set; } = 21u;
    public uint? employee_id { get; set; } = 7u;
    public uint? tenant_id { get; set; } = 1u;
    public uint? branch_id { get; set; } = 1u;
}
