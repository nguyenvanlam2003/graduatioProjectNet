using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GolfService.Application.Common.Dtos.Booking_pitch.Response;
public class CancelAppResDto
{
    public uint id { get; set; }
    public uint? member_id { get; set; }
    public string? code { get; set; } 
    public int? parent_id  { get; set; }
    public int? is_event { get; set; } 
}
