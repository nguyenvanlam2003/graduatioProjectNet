using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Dapper;
using GolfService.Application.Common.Dtos.ResponseDtos;

namespace GolfService.Infrastructure.Helper.Common
{
    public class RoundHepler
    {
        public async Task<RoundResDto> GetRoundAsync(int tenant_id, IDbConnection _dbConnection)
        {
            var query = "SELECT * FROM pos_configs WHERE tenant_id = @tenant_id";
            var roundResDto = await _dbConnection.QueryFirstOrDefaultAsync<RoundResDto>(query, new { tenant_id });
            if (roundResDto == null)
            {
                // If no configuration is found, return default values
                roundResDto = new RoundResDto
                {
                    price_round_of_number = 0,
                    quality_round_of_number = 0
                };
            }
            return roundResDto;
        }
    }
}
