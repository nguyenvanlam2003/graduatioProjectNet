using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GolfService.Application.Common.Dtos.EInvoices;
public class StatusTransaction
{
    public List<int> InvalidIds { get; set; } // Hóa đơn không đủ điều kiện
    public List<int> ReadyToExportIds { get; set; } // Hóa đơn chua xuất
    public List<int> ExportedIds { get; set; } // Hóa đơn đã xuất
}
