using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GolfService.Application.Common.Dtos.Booking_pitch.RequestDto
{
    public class VerifyPaymentAppReqDto
    {
         public uint? booking_parent_id { get; set; }
         public string? code { get; set; }
        public uint? member_id { get; set; } = 46574; // Id của thành viên, mặc định là null
         public string? transfer_proof_image { get; set; }
         public uint? tenant_id { get; set; } = 1; // Id của tenant, mặc định là 1

    }
}
