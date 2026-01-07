using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GolfService.Share.SeeWork
{
    public class RequestReportMessageQueue
    {
        public string? report_type { get; set; }
        public string? topic { get; set; }
        public dynamic? param { get; set; }
    }
}
