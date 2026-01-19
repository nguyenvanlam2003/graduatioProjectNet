using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Swashbuckle.AspNetCore.Annotations;

namespace GolfService.Infrastructure.Dtos.Bkav;
public class EinvoiceBkavDto
{
    [SwaggerSchema(Description = "Danh sách ID hóa đơn.")]
    public List<int> TypeId { get; set; }
    [SwaggerSchema(Description = "Tên loại hóa đơn là  'sell_order' và 'gym_order'.")]
    public string TypeName { get; set; } = "sell_order";

    [SwaggerSchema(Description = "Tên nhà cung cấp hóa đơn điện tử ví dụ Bkav.")]
    public string Provider { get; set; }
    public EinvoiceConfigBkav BkavConfig { get; set; }
    //public string PartnerGUID { get; set; }
    //public string PartnerToken { get; set; }
    //public string InvoiceSerial { get; set; }
    //public string MaCuaCQT { get; set; }
    public int tenant_id { get; set; }
}
