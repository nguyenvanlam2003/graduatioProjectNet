using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GolfService.Application.Common.Dtos.Booking_pitch.Response
{
    public class TablePriceResDto
    { 
        public uint? id { get; set; } // Id của bảng giá
        public string? name { get; set; } // Tên của bảng giá
        public decimal? price { get; set; } // bảng giá
        public uint? category_id { get; set; }
        public TimeSpan? time_from { get; set; } // Thời gian bắt đầu áp dụng bảng giá
        public TimeSpan? time_to { get; set; } // Thời gian kết thúc áp dụng bảng giá
        public uint? is_mon { get; set; }  
        public uint? is_tus { get; set; } 
        public uint? is_wed { get; set; } 
        public uint? is_thurs { get; set; }
        public uint? is_fri { get; set; } 
        public uint? is_sat { get; set; }
        public uint? is_sun { get; set; }
    }
}
