using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GolfService.Application.Common.Dtos.Booking_pitch.RequestDto
{
    public class PaymentBookingScheduleReqDto
    {
        public uint? booking_id { get; set; } // Id của lịch đặt sân, mặc định là null (không lọc theo id)
        public string? code { get; set; } // Mã đặt sân, mặc định là null (không lọc theo mã)
        public decimal? member_payment { get; set; } = 0; // Số tiền thanh toán của thành viên, mặc định là 0
        public string? payment_method { get; set; } 
        public string? payment_type { get; set; } // phương thức thanh toán
        public uint? user_id { get; set; } = 21; // Id của người dùng, mặc định là 21
        public uint? tenant_id { get; set; } = 1; // Id của tenant, mặc định là 1
        public uint? branch_id { get; set; } 
        public uint? employee_id { get; set; } // Id của nhân viên, mặc định là null
        public uint? member_id { get; set; } // Id của thành viên, mặc định là null
        public List<Income>? payment_methods { get; set; }
        public List<PaymentProductReqDto>? products { get; set; } // Danh sách sản phẩm dịch vụ, mặc định là null (không lọc theo sản phẩm dịch vụ)
    }

    public class PaymentProductReqDto
    {
        public decimal? f_convert { get; set; } = 1;// Chuyển đổi, mặc định là null
        public int? id_sort { get; set; } = 0; // Id sắp xếp, mặc định là null
        public decimal? line_discount_amount { get; set; } = 0; // Số tiền giảm giá của dòng sản phẩm, mặc định là 0
        public string? line_discount_type { get; set; } = "fixed"; // Loại giảm giá của dòng sản phẩm, mặc định là null
        public uint? product_id { get; set; } // Id của sản phẩm, mặc định là null
        public string? product_type { get; set; } = "single"; // Tên sản phẩm, mặc định là null
        public decimal? quantity { get; set; } = 1; // Số lượng sản phẩm, mặc định là 1
        public string? sell_line_note { get; set; } = "";
        public uint? unit_id { get; set; } // Id của đơn vị, mặc định là null
        public decimal? unit_price { get; set; } = 0; // Giá đơn vị của sản phẩm, mặc định là 0
        public uint? variation_id { get; set; } 
        public uint? tax_id { get; set; }
        public decimal? tax_amount { get; set; } 

    }

    public class Income
    {
        public uint? id { get; set; }
        public string? text { get; set; }
        public decimal? value { get; set; }
        public uint? bank_acount_id { get; set; }
        public string? description { get; set; }
    }
}
