using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GolfService.Infrastructure.Dtos.Bkav;
public class EinvoiceConfigBkav
{
    public string PartnerGUID { get; set; }
    public string PartnerToken { get; set; }
    public string InvoiceSerial { get; set; }
    public string InvoiceForm { get; set; }
}
