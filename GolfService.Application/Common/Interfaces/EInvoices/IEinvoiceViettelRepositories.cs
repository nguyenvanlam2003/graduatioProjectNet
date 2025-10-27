using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GolfService.Application.Common.Interfaces.EInvoices
{
    public interface IEinvoiceViettelRepositories
    {
        Task<string> ExportEinvoiceViettel(List<int> invoice_ids, string type_name, int tenant_id, CancellationToken cancellationToken);
    }
}
