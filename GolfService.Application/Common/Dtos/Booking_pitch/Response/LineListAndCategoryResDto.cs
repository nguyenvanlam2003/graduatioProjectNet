using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GolfService.Application.Common.Dtos.Booking_pitch.Response
{
    public class LineListResDto
    {
        public uint? id { get; set; }
        public string? name { get; set; }   
        public uint? category_id { get; set; }
    }
    public class CategoryResDto
    {
        public uint? id { get; set; }
        public string? name { get; set; }
        public List<LineListResDto> detail_line { get; set; } = new List<LineListResDto>();
    }
}
