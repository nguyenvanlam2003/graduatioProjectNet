using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GolfService.Application.Common.Dtos.EInvoices.Viettels
{
    public class ItemInfoDto
    {
        public string itemCode { get; set; }
        public string itemName { get; set; }
        public string unitName { get; set; }
        public decimal quantity { get; set; }
        public decimal unitPrice { get; set; }
        public decimal discount { get; set; }
        public decimal itemTotalAmountWithoutTax { get; set; }
        public decimal taxPercentage { get; set; }
        public decimal taxAmount { get; set; }
    }
}
