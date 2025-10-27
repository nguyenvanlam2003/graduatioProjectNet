using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GolfService.Application.Common.Dtos.Booking_pitch.RequestDto
{
    public class BookingScheduleDto
    {
        public uint? id { get; set; } // Id của lịch đặt sân, mặc định là null (không lọc theo id)
        public string ? code { get; set; }
        public string? member_name { get; set; }
        public string? member_code { get; set; }
        public uint? parent_id { get; set; } // Id của lịch đặt sân cha, mặc định là null (không lọc theo lịch đặt sân cha)
        public string? tel { get; set; } 
        public uint? order_id { get; set; } // Id của đơn hàng, mặc định là null (không lọc theo đơn hàng)
        //public uint? daily_id { get; set; } // Id của lịch hàng ngày, mặc định là null (không lọc theo lịch hàng ngày)
        public uint? member_id { get; set; }   // id của thành viên, mặc định là 0 (tất cả thành viên)
        public string? note { get; set; } // Ghi chú, mặc định là null (không lọc theo ghi chú)
        public uint? tenant_id { get; set; } = 1; // id của tenant, mặc định là 1
        public string? start_date { get; set; }  // Ngày bắt đầu, định dạng yyyy-MM-dd
        public string? end_date { get; set; }  // Ngày kết thúc, định dạng yyyy-MM-dd
        public string? label { get; set; } // Nhãn, mặc định là null (không lọc theo nhãn)
        public string? level { get; set; }
        public decimal? discount { get; set; }   // Giảm giá, mặc định là 0 (không giảm giá)
        public string? discount_type { get; set; }  // Loại giảm giá, mặc định là null (không lọc theo loại giảm giá)
        public uint? is_mon { get; set; } = null; // Mặc định là 0 (không lọc theo ngày)
        public uint? is_tus { get; set; } = null; // Mặc định là 0 (không lọc theo ngày)
        public uint? is_wed { get; set; } = null;
        public uint? is_thurs { get; set; } = null;
        public uint? is_fri { get; set; } = null;
        public uint? is_sat { get; set; } = null;
        public uint? is_sun { get; set; } = null;
        public decimal? member_payment { get; set; } = 0;
        public decimal? deposit_amount { get; set; } = 0;
        public string? payment_method { get; set; } // Phương thức thanh toán, mặc định là null, debit
        public string? payment_type { get; set; } // Trạng thái thanh toán, mặc định là null, cash
        public string? payment_reason { get; set; }
        public decimal? total_amount { get; set; } = 0;
        public decimal? final_total_amount { get; set; } = 0; // tổng tiền cuối cung mà khách phải thanh toán 
        public uint? branch_id { get; set; } 
        public uint? employee_id { get; set; }  // Id của nhân viên, mặc định là null (không lọc theo nhân viên)
        public uint? user_id { get; set; } = 21; // Id của người dùng, mặc định là null (không lọc theo người dùng)
        // cac truong khac
        public int? is_month { get; set; } = 0; // Ghi chú, mặc định là null (không lọc theo ghi chú)
        public int? is_day { get; set; } = 0;
        public int? is_event { get; set; } = 0;
        public int? is_cycle { get; set; } = 0;
        public int? is_fixed { get; set; } = 0;
        public List<uint>? line_ids { get; set; }
        public decimal? unit_price { get; set; } // Giá đơn vị, mặc định là null (không lọc theo giá đơn vị)
        public string? time_start { get; set; }  // Thời gian bắt đầu, định dạng HH:mm:ss
        public string? time_end { get; set; }// Thời gian kết thúc, định dạng HH:mm:ss
        public decimal? max_hour { get; set; } // Số giờ tối đa, mặc định là 0 (không giới hạn số giờ)
        public int? quantity_ticket_max { get; set; } // Số lượng vé tối đa, mặc định là 0 (không giới hạn số lượng vé)
        public int? quantity_ticket_min { get; set; } // Số lượng vé tối thiểu, mặc định là 0 (không giới hạn số lượng vé)
        public string? booking_type { get; set; } // Loại đặt sân, mặc định là null (không lọc theo loại đặt sân)
        //public decimal? total_service_amount { get; set; } = 0; // Tổng tiền dịch vụ, mặc định là 0 (không có dịch vụ)
        //public uint? transaction_id { get; set; } // Id của giao dịch, mặc định là null (không lọc theo giao dịch)
        public int? quantity_ticket { get; set; }
        public decimal? revenue_max { get; set; }
        public uint? tax_id { get; set; } 
        public decimal? tax_amount { get; set; }  // Số tiền thuế, mặc định là 0 (không có thuế)
        public uint? is_app { get; set; } = 0;// Id của sự kiện, mặc định là null (không lọc theo sự kiện)
        public string? payment_status_app { get; set; } // Trạng thái thanh toán trên app, mặc định là null (không lọc theo trạng thái thanh toán trên app)
        public uint? is_discount_area { get; set; } = 0;
        public uint? transaction_id { get; set; } 
        public uint? transfer_id { get; set; }
        public List<MemberEventsDto>? member_events { get; set; } // Danh sách id của thành viên, mặc định là null (không lọc theo thành viên)
        public List<VisualDayScheduleDetailDto>? detail { get; set; }
        //public List<BookingScheduleDto>? detail { get; set; } // Danh sách chi tiết đặt sân, mặc định là null (không lọc theo chi tiết đặt sân)
        public List<PaymentProductReqDto>? products { get; set; } // Danh sách sản phẩm dịch vụ, mặc định là null (không lọc theo sản phẩm dịch vụ)
    }
    public class VisualDayScheduleDetailDto
    {
        public uint? id { get; set; } // Id của chi tiết đặt sân, mặc định là null (không lọc theo id)
        public string? code { get; set; }
        public uint? parent_id { get; set; }
        public uint? order_id { get; set; }
        public uint? member_id { get; set; }  // id của thành viên, mặc định là 0 (tất cả thành viên)
        public string? note { get; set; } // Ghi chú, mặc định là null (không lọc theo ghi chú)
        public uint? tenant_id { get; set; } = 1; // id của tenant, mặc định là 1
        public string? start_date { get; set; }  // Ngày bắt đầu, định dạng yyyy-MM-dd
        public string? end_date { get; set; }  // Ngày kết thúc, định dạng yyyy-MM-dd
        public string? label { get; set; } // Nhãn, mặc định là null (không lọc theo nhãn)
        public string? level { get; set; }
        public decimal? discount { get; set; }   // Giảm giá, mặc định là 0 (không giảm giá)
        public string? discount_type { get; set; }  // Loại giảm giá, mặc định là null (không lọc theo loại giảm giá)
        public uint? is_mon { get; set; } = null; // Mặc định là 0 (không lọc theo ngày)
        public uint? is_tus { get; set; } = null; // Mặc định là 0 (không lọc theo ngày)
        public uint? is_wed { get; set; } = null;
        public uint? is_thurs { get; set; } = null;
        public uint? is_fri { get; set; } = null;
        public uint? is_sat { get; set; } = null;
        public uint? is_sun { get; set; } = null;
        public decimal? member_payment { get; set; } = 0;
        public decimal? deposit_amount { get; set; } = 0;
        public string? payment_method { get; set; } // Phương thức thanh toán, mặc định là null, debit
        public string? payment_type { get; set; } // Trạng thái thanh toán, mặc định là null, cash
        public string? payment_reason { get; set; }
        public decimal? total_amount { get; set; } = 0;
        public decimal? final_total_amount { get; set; } = 0; // tổng tiền cuối cùng mà khách phải thanh toán
        public uint? branch_id { get; set; }
        public uint? employee_id { get; set; }  // Id của nhân viên, mặc định là null (không lọc theo nhân viên)
        public uint? user_id { get; set; } = 21; // Id của người dùng, mặc định là null (không lọc theo người dùng)
        // cac truong khac
        public int? is_month { get; set; } = 0; // Ghi chú, mặc định là null (không lọc theo ghi chú)
        public int? is_day { get; set; } = 0;
        public int? is_event { get; set; } = 0;
        public int? is_cycle { get; set; } = 0;
        public int? is_fixed { get; set; } = 0;
        public uint? line_id { get; set; }
        public int? quantity_ticket { get; set; }
        public decimal? unit_price { get; set; } // Giá đơn vị, mặc định là null (không lọc theo giá đơn vị)
        public string? time_start { get; set; }  // Thời gian bắt đầu, định dạng HH:mm:ss
        public string? time_end { get; set; }// Thời gian kết thúc, định dạng HH:mm:ss
        public decimal? max_hour { get; set; } // Số giờ tối đa, mặc định là 0 (không giới hạn số giờ)
        public int? quantity_ticket_max { get; set; } // Số lượng vé tối đa, mặc định là 0 (không giới hạn số lượng vé)
        public int? quantity_ticket_min { get; set; } // Số lượng vé tối thiểu, mặc định là 0 (không giới hạn số lượng vé)
        public string? booking_type { get; set; } // Loại đặt sân, mặc định là null (không lọc theo loại đặt sân)
        public uint? tax_id { get; set; }
        public decimal? tax_amount { get; set; }  // Số tiền thuế, mặc định là 0 (không có thuế)
        public uint? is_app { get; set; } = 0; // Id của sự kiện, mặc định là null (không lọc theo sự kiện)
        public string? payment_status_app { get; set; }// Trạng thái thanh toán trên app, mặc định là null (không lọc theo trạng thái thanh toán trên app)
        public uint? is_discount_area { get; set; } = 0;
        public uint? transaction_id { get; set; }
        public uint? transfer_id { get; set; }
      
    }
    public class  MemberEventsDto 
    {
        public uint? id { get; set; } // Id của sự kiện, mặc định là null (không lọc theo id)
        public string? tel { get; set; } // Mã sự kiện, mặc định là null (không lọc theo mã)
        public string? member_name { get; set; } // Tên sự kiện, mặc định là null (không lọc theo tên)
        public string? member_code { get; set; } // Mã thành viên, mặc định là null (không lọc theo mã thành viên)
        public int? quantity_ticket { get; set; } // Số lượng vé, mặc định là 0 (không giới hạn số lượng vé)
        public decimal? member_payment { get; set; } = 0; // Số tiền thanh toán của thành viên, mặc định là 0
        public string? payment_method { get; set; } // Phương thức thanh toán, mặc định là null (có thể là debit, credit, cash, v.v.)
        public string? payment_type { get; set; } // Trạng thái thanh toán, mặc định là null (có thể là cash, credit, v.v.)
        public string? note { get; set; } // Ghi chú, mặc định là null (không lọc theo ghi chú)
        public uint? tax_id { get; set; }
        public decimal? tax_amount { get; set; } // Số tiền thuế, mặc định là 0 (không có thuế)
        public decimal? discount { get; set; }  // Giảm giá, mặc định là 0 (không giảm giá)
        public string? discount_type { get; set; } // Loại giảm giá, mặc định là null (không lọc theo loại giảm giá)
        public uint? is_app { get; set; } = 0;// Id của sự kiện, mặc định là null (không lọc theo sự kiện)
        public string? payment_status_app { get; set; } // Trạng thái thanh toán trên app, mặc định là null (không lọc theo trạng thái thanh toán trên app)

    }
}
