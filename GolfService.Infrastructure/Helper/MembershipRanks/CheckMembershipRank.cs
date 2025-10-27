using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Dapper;
using GolfService.Application.Common.Dtos.Booking_pitch.RequestDto;
using GolfService.Application.Common.Dtos.MembershipRanks.RequestDto;
using GolfService.Share.SeeWork;

namespace GolfService.Infrastructure.Helper.MembershipRanks
{
   public static class CheckMembershipRank
   {
        public static async Task<string> CheckAsync(MemberShipRankReqDto membershipRank, IDbConnection _dbConnection)
        {
            MetaRespones metaResponse = new MetaRespones();
            try
            {
                string memberRankQuery = @"select mr.id , mr.name ,mr.min_amount, mr.max_amount
                                            from membership_rank mr ";
                var whereQuery = new StringBuilder(@" where mr.tenant_id = @TenantId and mr.is_active = 1 
                                             and (mr.min_amount < @maxAmount
                                             and mr.max_amount > @minAmount
                                             and mr.min_amount <mr.max_amount) ");
                var parameters = new DynamicParameters();
                parameters.Add("@minAmount", $"{membershipRank.min_amount}");
                parameters.Add("@maxAmount", $"{membershipRank.max_amount}");
                parameters.Add("@TenantId", membershipRank.tenant_id); // Giả sử tenant_id là 1, có thể thay đổi theo yêu cầu
                if(membershipRank.id != null && membershipRank.id != 0)
                {
                    whereQuery.Append(" and mr.id != @id ");
                    parameters.Add("@id", membershipRank.id);
                }
                var memberRanks = await _dbConnection.QueryAsync<MemberShipRankReqDto>(memberRankQuery + whereQuery.ToString(), parameters);
                if (memberRanks.Any() && memberRanks !=null)
                {
                    metaResponse.status_code = 1;
                    metaResponse.message = $"Hạng hội viên '{membershipRank.name}' đã tồn tại với số tiền tối thiểu và tối đa trong khoảng từ {memberRanks.First().min_amount} đến {memberRanks.First().max_amount}.";

                    var errorResult = new
                    {
                        meta = metaResponse,
                        request= membershipRank,
                        data = memberRanks
                    };

                    return JsonSerializer.Serialize(errorResult);
                }
                return "ok";
            }
            catch (Exception ex)
            {
                // Gán giá trị cho metaResponse
                metaResponse.status_code = 1;
                metaResponse.message = ex.Message;

                var errorResult = new
                {
                    meta = metaResponse,
                    data = new List<object>()
                };


                return JsonSerializer.Serialize(errorResult);
            }
        }
    }
}
