using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GolfService.Application.Common.Dtos.Booking_pitch.Response
{
    public class DetailBookingScheduleResDto
    {
        public uint? id { get; set; }
        public string? code { get; set; }
        public string? member_name { get; set; }
        public string? member_code { get; set; }
        public string? note { get; set; }
        public uint? member_id { get; set; }
        public string? tel { get; set; }
        public uint? user_id { get; set; }
        public uint? tenant_id { get; set; }
        public uint? branch_id { get; set; }
        public uint? employee_id { get; set; }
        public string? user_name { get; set; }
        public string? line { get; set; }
        public uint? line_id { get; set; }
        public string? start_date { get; set; }
        public string? end_date { get; set; }
        public TimeSpan? time_start { get; set; }
        public TimeSpan? time_end { get; set; }
        public decimal? max_hour { get; set; }
        public string? booking_type { get; set; }
        public string? status { get; set; }
        public string? sub_type { get; set; }
        public uint? parent_id { get; set; }
        public decimal? member_payment { get; set; }
        public decimal? final_total_amount { get; set; }
        public decimal? deposit_amount { get; set; }
        public decimal? discount { get; set; }
        public string? discount_type { get; set; }
        public uint? category_id { get; set; }
        public decimal? unit_price { get; set; }
        public decimal? service_amount { get; set; }
        public decimal? customer_due_amount { get; set; }
        public uint? transaction_id { get; set; }
        public decimal? total_amount { get; set; }
        public string? created_at { get; set; }
        public string? updated_at { get; set; }
        public uint? is_mon { get; set; } = 0; // Mặc định là 0 (không lọc theo ngày)
        public uint? is_tus { get; set; } = 0; // Mặc định là 0 (không lọc theo ngày)
        public uint? is_wed { get; set; } = 0;
        public uint? is_thurs { get; set; } = 0;
        public uint? is_fri { get; set; } = 0;
        public uint? is_sat { get; set; } = 0;
        public uint? is_sun { get; set; } = 0;
        public string? level { get; set; } // Cấp độ, mặc định là null (không lọc theo cấp độ)
        public string? label { get; set; } // Nhãn, mặc định là null (không lọc theo nhãn)
        public int? quantity_ticket_min { get; set; }
        public int? quantity_ticket_max { get; set; }
        public int? quantity_ticket { get; set; }
        public decimal? revenue_max { get; set; }
        public uint? price_id { get; set; }
        public string? price_name { get; set; }
        public string? price_line { get; set; }
        public TimeSpan? time_from { get; set; } // Thời gian bắt đầu áp dụng bảng giá
        public TimeSpan? time_to { get; set; } // Thời gian kết thúc áp dụng bảng giá
        public uint? is_mon_price { get; set; }
        public uint? is_tus_price { get; set; }
        public uint? is_wed_price { get; set; }
        public uint? is_thurs_price { get; set; }
        public uint? is_fri_price { get; set; }
        public uint? is_sat_price { get; set; }
        public uint? is_sun_price { get; set; }
        public uint? tax_id { get; set; }
        public decimal? tax_amount { get; set; }
        public int? is_export {  get; set; }
        public uint? order_id { get; set; }
        public uint? is_cancel { get; set; }
        public uint? is_discount_area { get; set; }
        public uint? transfer_id { get; set; }
        public decimal? member_service_paid { get; set; }
        public uint? member_level { get; set; }
    }

    public class transaction
    {
        public int? transaction_id  { get; set; }
        public string? invoice_no { get; set; }
        public decimal? final_total { get; set; }
    }
}
