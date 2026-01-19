using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Application.Common.Dtos.EInvoices.Bkav;

namespace GolfService.Infrastructure.Helper.Einvoices;
public static class TaxRateHandle
{
    public static TaxRateInfo GetTaxRateName(string VATRateName)
    {
        switch (VATRateName)
        {
            case "KCT":
                return new TaxRateInfo { TaxRateID = 4, TaxRate = -1 };
            case "0%":
            case "0.00%":
                return new TaxRateInfo { TaxRateID = 1, TaxRate = 0 };
            case "5%":
            case "5.00%":
                return new TaxRateInfo { TaxRateID = 2, TaxRate = 5 };
            case "8%":
            case "8.00%":
                return new TaxRateInfo { TaxRateID = 9, TaxRate = 8 };
            case "10%":
            case "10.00%":
                return new TaxRateInfo { TaxRateID = 3, TaxRate = 10 };
            default:
                return new TaxRateInfo { TaxRateID = 6, TaxRate = -4 };
        }
    }

}
