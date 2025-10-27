using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GolfService.Application.Common.Dtos.Line.RequestDto
{
    public class LinePriceReqDto
    {
        public uint? id { get; set; } // Mã định danh duy nhất của dòng giá, có thể là GUID hoặc mã khác
        public string? name { get; set; } 
        public decimal? price { get; set; }
        public uint? category_id { get; set; }
        public uint? tenant_id { get; set; } = 1;
        public uint? branch_id { get; set; } = 1;
        public string? time_from { get; set; }
        public string? time_to { get; set; }
        public uint? is_mon { get; set; } = 0; // Mặc định là 0 (không lọc theo ngày)
        public uint? is_tus { get; set; } = 0; // Mặc định là 0 (không lọc theo ngày)
        public uint? is_wed { get; set; } = 0;
        public uint? is_thurs { get; set; } = 0;
        public uint? is_fri { get; set; } = 0;
        public uint? is_sat { get; set; } = 0;
        public uint? is_sun { get; set; } = 0;

    }
}
