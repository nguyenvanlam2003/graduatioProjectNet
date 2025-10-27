using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GolfService.Application.Common.Dtos.Product
{
    public  class ServiceAppResDto
    {
        public uint? booking_pitch_id { get; set; } // Id của sản phẩm
        public uint? transaction_sell_line_id { get; set; } // id detail trong transaction_sell_lines
        public string? code { get; set; } // Mã lich
        public uint? product_id { get; set; } // Id của sản phẩm
        public string? name { get; set; } // Tên sản phẩm
        public decimal? unit_price { get; set; } // Giá đơn vị của sản phẩm
        public string? actual_name { get; set; } // Tên thực tế của sản phẩm
        public int? quantity { get; set; } // Số lượng sản phẩm
        public decimal? f_convert { get; set; } = 1; // Chuyển đổi, mặc định là 1
        public int? id_sort { get; set; } = 0; // Id sắp xếp, mặc định là 0
        public decimal? line_discount_amount { get; set; } = 0; // Số tiền giảm giá của dòng sản phẩm, mặc định là 0
        public string? line_discount_type { get; set; } = "fixed"; // Loại giảm giá của dòng sản phẩm, mặc định là "fixed"
        public string? product_type { get; set; } = "single"; // Tên sản phẩm, mặc định là "single"
        public string? sell_line_note { get; set; } = ""; // Ghi chú dòng bán hàng, mặc định là rỗng
        public uint? variation_id { get; set; } // Id của biến thể sản phẩm, mặc định là null
        public uint? tax_id { get; set; }
        public decimal? tax_amount { get; set; }
        public decimal? final_total { get; set; } 
        public string? payment_status { get; set; }
        public uint? transaction_id { get; set; }
    }
}
