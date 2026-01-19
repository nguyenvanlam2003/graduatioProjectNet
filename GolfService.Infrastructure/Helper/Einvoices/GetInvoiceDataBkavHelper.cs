using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Dapper;

namespace GolfService.Infrastructure.Helper.Einvoices;
public static class GetInvoiceDataBkavHelper
{
    public static async Task<List<dynamic>> GetInvoiceDataAsync(List<int> typeIds, string TypeName, int tenant_id, IDbConnection _dbConnection)
    {
        try
        {
            string sqlInvoice = "";
            if (TypeName == "sell_order")
            {

                sqlInvoice = $@"with InvoiceDetail as(
                                SELECT tsl.transaction_id , tsl.product_id, p.code ,p.name , u.actual_name , tsl.unit_price, tsl.quantity,
                                tsl.line_discount_type, tsl.line_discount_amount, COALESCE(tr.name, 'KCT') as VATRateName,
                                tsl.quantity*tsl.unit_price as AmountOC,
                                 (CASE 
                                    WHEN tsl.line_discount_type = 'percentage' 
                                    THEN tsl.quantity * tsl.unit_price * tsl.line_discount_amount / 100
                                    ELSE tsl.line_discount_amount
                                  END) AS DiscountAmountOC,
                                  (CASE 
                                    WHEN tsl.line_discount_type = 'percentage' 
                                    THEN tsl.unit_price *tsl.quantity -  tsl.unit_price *tsl.quantity* tsl.line_discount_amount/100
                                    ELSE tsl.unit_price  * tsl.quantity - tsl.line_discount_amount
                                  END) AS AmountWithoutVATOC, 
                                  tsl.item_tax as VATAmountOC 
                                from transaction_sell_lines tsl 
                                JOIN products p on p.id = tsl.product_id and p.tenant_id =@tenant_id
                                left JOIN tax_rates tr on tr.id=tsl.tax_id 
                                Join units u on u.id = p.unit_id  and u.tenant_id =@tenant_id
                                ),
                                Invoice as (
                                select t.id, 
                                sum(invd.AmountOC) as TotalSaleAmountOC,
                                sum(invd.DiscountAmountOC) as TotalDiscountAmountOC,
                                sum(invd.AmountWithoutVATOC) as TotalAmountWithoutVATOC,
                                sum(invd.VATAmountOC) as TotalVATAmountOC,
                                sum(invd.AmountWithoutVATOC) + sum(invd.VATAmountOC) as TotalAmountOC
                                FROM transactions t
                                JOIN InvoiceDetail  invd on invd.transaction_id = t.id
                                where t.tenant_id = @tenant_id
                                group by t.id
                                )
                                select t.id as RefID ,t.invoice_no as BillCode,
                                t.transaction_date as InvDate ,
                                t.customer_id as BuyerCode , c.name as BuyerFullName,
                                c.address as BuyerAddress , c.mobile as BuyerPhoneNumber ,
                                c.email as BuyerEmail,invd.product_id as ItemCode , invd.code  ,
                                invd.name  as ItemName , invd.actual_name as UnitName ,
                                invd.unit_price as UnitPrice, invd.quantity as Quantity,
                                invd.AmountOC,invd.DiscountAmountOC , invd.AmountWithoutVATOC , 
                                invd.VATAmountOC , invd.VATRateName ,inv.TotalSaleAmountOC, inv.TotalDiscountAmountOC,
                                inv.TotalAmountWithoutVATOC, inv.TotalVATAmountOC, inv.TotalAmountOC
                                FROM transactions t
                                JOIN InvoiceDetail  invd on invd.transaction_id = t.id
                                Join Invoice inv on inv.id = t.id
                                JOIN customers c on c.id =t.customer_id and c.tenant_id =@tenant_id 
                                Where t.id in @TypeIds  and t.tenant_id = @tenant_id";
            }
            if (TypeName == "gym_order")
            {
                sqlInvoice = $@"select o.id as RefID,o.order_date as InvDate,
                                o.order_code as BillCode,      
                                m.id as BuyerCode ,m.full_name as BuyerFullName,
                                m.tel as BuyerPhoneNumber,
                                m.email as BuyerEmail, m.address as BuyerAddress, 
                                t.id as ItemCode, t.name  as  ItemName,
                                o.total_order_discount as UnitPrice ,o.total_order_discount as AmountOC, 
                                (o.total_order_discount*o.f_discount/100 + o.m_discount) as DiscountAmountOC ,
                                (o.total_order_discount - (o.total_order_discount*o.f_discount/100 + o.m_discount) )as AmountWithoutVATOC,
                                o.m_vat as VATAmountOC, CONCAT(o.f_vat, '%') as VATRateName,  o.total_order_discount as TotalSaleAmountOC ,
                                (o.total_order_discount*o.f_discount/100 + o.m_discount) as TotalDiscountAmountOC ,
                                (o.total_order_discount - (o.total_order_discount*o.f_discount/100 + o.m_discount) )as TotalAmountWithoutVATOC,
                                o.m_vat as TotalVATAmountOC,  o.total_order as TotalAmountOC
                                from orders o
                                Join members m on m.id = o.member_id 
                                Join tableprices t on t.id= o.table_price_id 
                                where o.total_order <= o.order_payment 
                                and o.tenant_id =@tenant_id  and o.id in @TypeIds";
            }
            var invoiceData = await _dbConnection.QueryAsync<dynamic>(sqlInvoice, new { TypeIds = typeIds, tenant_id });

            return invoiceData.ToList();
        }
        catch (Exception ex)
        {
            throw new Exception("Error in GetGroupedInvoicesAsync: " + ex.Message);
        }

    }
}
