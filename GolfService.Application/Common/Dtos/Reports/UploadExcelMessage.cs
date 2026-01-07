using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GolfService.Application.Common.Dtos.Reports
{
    public class UploadExcelMessage
    {
        public string FileName { get; set; }
        public string Base64Content { get; set; }
        public string Topic { get; set; } // routing key
    }
}
