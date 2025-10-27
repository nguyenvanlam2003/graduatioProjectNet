using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GolfService.Application.Common.Dtos.Line.RequestDto
{
    public class LineReqDto
    {
        public uint? id{get;set;}
        public string? code { get; set; }
        public string? name { get; set; }
        public uint? tenant_id { get; set; } = 1;
        public uint? branch_id { get; set; } = 1;
        public uint? category_id { get; set; }
        public string? description { get; set; } = "";
    }
}
