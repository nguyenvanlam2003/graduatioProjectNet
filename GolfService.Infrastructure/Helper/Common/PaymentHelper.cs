using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GolfService.Infrastructure.Helper.Common
{
    public static class PaymentHelper
    {
        public static string GetPaymentMethodName(uint id)
        {
            return id switch
            {
                1355 => "cash",
                1356 => "bank_transfer",
                8018 => "pos",
                9473 => "card",
                30492 => "point",
                31586 => "wallet",
                33278 => "card2",
                41877 => "viettin",
                _ => "other"
            };
        }
    }

}
