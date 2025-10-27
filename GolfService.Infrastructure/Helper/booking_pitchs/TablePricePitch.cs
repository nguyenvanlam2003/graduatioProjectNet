using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Dapper;

namespace GolfService.Infrastructure.Helper.booking_pitchs
{
    public static class TablePricePitch
    {
        public static async Task<IEnumerable<dynamic>> GetTablePricePitchSql(List<int> lineIds, IDbConnection _dbConnection)
        {
            string pricesQuery = @"select ll.id AS line_id, bpp.id as price_id, bpp.price
                                from line_list ll 
                                JOIN categories c ON c.id = ll.category_id 
                                JOIN booking_pitch_prices bpp  ON bpp.category_id = c.id
                                WHERE ll.id IN @lineIds";

            var rawPrices = await _dbConnection.QueryAsync(pricesQuery, new { lineIds });
            return rawPrices;
        }
    }
}
