using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GolfService.Application.Common.Dtos.Booking_pitch.Response
{
    public class VisualDayResDto
    {

        public uint? id { get; set; }
        public string? code { get; set; }
        public uint? line_id { get; set; }
        public string? day_of_week { get; set; }
        public DateTime? start_date { get; set; }
        public DateTime? end_date { get; set; }
        public uint? parent_id { get; set; }
        public TimeSpan? time_start { get; set; }
        public TimeSpan? time_end { get; set; }
        public decimal? max_hour { get; set; }  
        public string? member_name { get; set; }
        public string? tel { get; set; }
        public decimal? member_payment { get; set; }
        public decimal? final_total_amount { get; set; }
        public string? payment_status { get; set; }
        public string? booking_type { get; set; }
        public string? note { get; set; }
        public int? quantity_ticket_max { get; set; }
        public int? total_quantity_ticket { get; set; }
        public string? label { get; set; }
        public string? level { get; set; }

    }
}
