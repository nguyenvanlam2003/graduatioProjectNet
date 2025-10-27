using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Swashbuckle.AspNetCore.Annotations;

namespace GolfService.Application.Common.Dtos
{
    public class BaseRequestDto
    {
        public int page { get; set; } = 1; // trang hiện tại
        public int pageLimit { get; set; } = 15; // số lượng bản ghi trên mỗi trang
        public int tenant_id { get; set; } = 1; // id của tenant, mặc định là 1
        [SwaggerParameter("Ngày bắt đầu, định dạng yyyy-MM-dd")]
        public string? fromDate { get; set; } = "";
        [SwaggerParameter("Ngày kết thúc, định dạng yyyy-MM-dd")]
        public string? toDate { get; set; } = "";
    }
}
