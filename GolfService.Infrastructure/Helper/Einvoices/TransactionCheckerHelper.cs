using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Dapper;
using GolfService.Application.Common.Dtos.EInvoices;
using GolfService.Application.Common.Dtos.ResponseDtos;

namespace GolfService.Infrastructure.Helper.Einvoices;
public static class TransactionCheckerHelper
{
    public static async Task<StatusTransaction> CheckStatusTransactionAsync(IDbConnection _dbConnection, List<int> TypeId, string TypeName, RoundResDto roundResDto)
    {
        try
        {
            // lấy hóa đơn đủ diều kiện xuất điện tử 
            string sqlTypeId = "";
            if (TypeName == "sell_order")
            {
                sqlTypeId = $@"select t.id from transactions t
                                where t.sub_type = 'sell_order'   
                                and t.payment_status ='paid' and t.status ='final'
                                and t.transfer_parent_id is null 
                                and t.id in @TypeIds
                                order by t.transaction_date asc";
            }
            if (TypeName == "gym_order")
            {
                //        sqlTypeId = $@"
                //                with  FirstMethod AS (
                //SELECT gi.order_id, gi.payment_type 
                //FROM gym_incomes gi
                //                     where gi.tenant_id  = @tenant_id
                //GROUP BY gi.order_id )
                //                select o.id from orders o 
                //                where o.total_order <= o.order_payment 
                //                and o.id in @TypeIds
                //                order by o.order_date asc";
                sqlTypeId = $@"with  FirstMethod AS (
							 		    SELECT gi.order_id, sum(gi.total_money) as total_money   
							 			FROM gym_incomes gi
     									where gi.order_id  in @TypeIds
								 		GROUP BY gi.order_id )
								select o.id from orders o 
								join FirstMethod fm on o.id = fm.order_id 
								where ROUND(o.total_order,@roundPrice)  <=ROUND(fm.total_money,@roundPrice) 
									and o.id in @TypeIds
							    order by o.order_date asc";
            }
            // danh sách đủ điều kiện
            var validIds = await _dbConnection.QueryAsync<int>(sqlTypeId, new { TypeIds = TypeId, roundPrice = roundResDto.price_round_of_number });

            // Hóa đơn không đủ điều kiện
            var invalidIds = TypeId.Where(id => !validIds.Contains(id)).ToList();
            // Hóa đơn đã xuất
            string sqlExported = @"SELECT ei.type_id FROM electronic_invoice ei
                           WHERE ei.type_id IN @TypeIds";
            var exportedIds = await _dbConnection.QueryAsync<int>(sqlExported, new { TypeIds = validIds });

            var readyToExportIds = validIds.Where(id => !exportedIds.Contains(id)).ToList();

            var Result = new StatusTransaction
            {
                ExportedIds = exportedIds.ToList(), // Hóa đơn dda
                InvalidIds = invalidIds, // Hóa đơn không đủ điều kiện
                ReadyToExportIds = readyToExportIds // Hóa đơn chưa xuất

            };
            Console.WriteLine("ExportedIds: " + string.Join(", ", Result.ExportedIds));
            Console.WriteLine("InvalidIds: " + string.Join(", ", Result.InvalidIds));
            Console.WriteLine("ReadyToExportIds: " + string.Join(", ", Result.ReadyToExportIds));

            return Result;
        }
        catch (Exception ex)
        {
            throw new Exception("Error in GetGroupedInvoicesAsync: " + ex.Message);
        }
    }
}
