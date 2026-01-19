using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Infrastructure.Dtos.Bkav;

namespace GolfService.Application.Common.Interfaces.EInvoices;
public interface IEinvoiceBkav
{
    Task<string> ExportEinvoiceBkav(EinvoiceBkavDto einvoiceBkav, CancellationToken cancellationToken);
}
