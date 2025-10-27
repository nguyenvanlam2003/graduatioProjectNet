using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;
using Dapper;
using GolfService.Application.Common.Dtos.Booking_pitch.RequestDto;
using GolfService.Application.Common.Interfaces.Booking_pitch;
using GolfService.Infrastructure.Helper.Common;
using GolfService.Share.SeeWork;

namespace GolfService.Infrastructure.Persistence.Repositories.Booking_pitch
{
    public partial class BookingScheduleAppRepositories : IBookingScheduleAppRepositories
    {
        public async Task<string> ListAppBookingScheduleAppAsync(BookingScheduleFilterDto baseRequestDto, CancellationToken cancellation)
        {
            MetaRespones metaResponse = new MetaRespones();
            try
            {
                var req = _httpContextAccessor.HttpContext?.Request;
                var header = GetValueHeader.GetData(req);
                bool isLocalhost = req?.Host.Host.Contains("localhost") == true;

                // 1) TenantId: header > query > localhost default (non-localhost must have one)
                if (string.IsNullOrEmpty(header.TenantId) && baseRequestDto.tenant_id <= 0 && !isLocalhost)
                {
                    metaResponse.status_code = 1;
                    metaResponse.message = "tenant_Id is required.";
                    return JsonSerializer.Serialize(new { meta = metaResponse, data = new List<object>() });
                }
                if (baseRequestDto.tenant_id <= 0 && !string.IsNullOrEmpty(header.TenantId))
                    baseRequestDto.tenant_id = int.Parse(header.TenantId);
                if (baseRequestDto.tenant_id <= 0 && isLocalhost)
                    baseRequestDto.tenant_id = 1;

                //// 2) MemberId: support both query names (member_ids, member_id) when header is absent
                //if ((baseRequestDto.member_ids == null || baseRequestDto.member_ids.Count == 0))
                //{
                //    // try singular member_id from query
                //    if (req?.Query.TryGetValue("member_id", out var qMid) == true &&
                //        uint.TryParse(qMid.ToString(), out var midVal))
                //    {
                //        baseRequestDto.member_ids = new List<uint> { midVal };
                //    }
                //    // try header
                //    else if (!string.IsNullOrEmpty(header.MemberId))
                //    {
                //        baseRequestDto.member_ids = new List<uint> { uint.Parse(header.MemberId) };
                //    }
                //    // localhost fallback
                //    else if (isLocalhost)
                //    {
                //        baseRequestDto.member_ids = new List<uint> { 1492817u };
                //    }
                //    else
                //    {
                //        metaResponse.status_code = 1;
                //        metaResponse.message = " member_Id is required.";
                //        return JsonSerializer.Serialize(new { meta = metaResponse, data = new List<object>() });
                //    }
                //}

                var request = _httpContextAccessor.HttpContext.Request;
                string fullUrl = $"{request.Scheme}://{request.Host}{request.Path}";

                int offset = (baseRequestDto.page - 1) * baseRequestDto.pageLimit;

                var where = new StringBuilder(@" WHERE bp.tenant_id = @TenantId AND bp.is_app = 1 and (bp.parent_id  is null or bp.booking_type ='event_booking') 
                                                 AND bp.payment_status_app = 'pending' and bp.member_id is not null");
                if (!string.IsNullOrEmpty(baseRequestDto.fromDate) && !string.IsNullOrEmpty(baseRequestDto.toDate))
                {
                    where.Append(" AND bp.created_at >= @StartDate AND bp.created_at <= @EndDate ");
                }
                if (baseRequestDto.is_day && !baseRequestDto.is_fixed && !baseRequestDto.is_event)
                {
                    where.Append(" AND bp.is_day = 1 ");
                }
                if (baseRequestDto.is_fixed && !baseRequestDto.is_day && !baseRequestDto.is_event)
                {
                    where.Append(" AND bp.is_fixed = 1 ");
                }
                if (baseRequestDto.is_event && !baseRequestDto.is_day && !baseRequestDto.is_fixed)
                {
                    where.Append(" AND bp.is_event = 1 ");
                }
                
                if (baseRequestDto.member_ids != null && baseRequestDto.member_ids.Count > 0)
                {
                    where.Append(" AND bp.member_id IN @member_ids ");
                }

                // Đếm số nhóm (root) thỏa điều kiện hiển thị app
                string countGroupsSql = @" select COUNT(bp.id) as total_record 
                                           from booking_pitches bp "+ where;


                string dataSql = @"
                    SELECT 
                        bp.id AS booking_id,
                        bp.code,
                        bp.is_app,
                        bp.parent_id,
                        bp.payment_status_app,
                        bp.member_payment,
                        bp.final_total_amount,
                        bp.booking_type,
                        bp.transfer_proof_image,
                        bp.member_id,
                        CONCAT(m.first_name ,' ', m.last_name ) as member_name,
                        bp.created_at 
                    FROM booking_pitches bp 
                    left join members m  on m.id = bp.member_id " + where + " order by  bp.created_at desc LIMIT @pageSize OFFSET @offset";

                var parameters = new DynamicParameters();
                parameters.Add("@TenantId", int.Parse(string.IsNullOrEmpty(header.TenantId) ? "1" : header.TenantId));
                parameters.Add("@StartDate", $"{baseRequestDto.fromDate} 00:00:00");
                parameters.Add("@EndDate", $"{baseRequestDto.toDate} 23:59:59");
                parameters.Add("@member_ids", baseRequestDto.member_ids);
                parameters.Add("@pageSize", baseRequestDto.pageLimit);
                parameters.Add("@offset", offset);

                int totalGroups = await _dbConnection.ExecuteScalarAsync<int>(countGroupsSql, parameters);
                if (totalGroups == 0)
                {
                    return JsonSerializer.Serialize(new
                    {
                        meta = new
                        {
                            status_code = 0,
                            message = "No booking schedules found for the specified filters.",
                            request = baseRequestDto
                        },
                        data = new List<object>()
                    });
                }

                var rows = (await _dbConnection.QueryAsync(dataSql, parameters)).ToList();

                int totalPages = (int)Math.Ceiling((double)totalGroups / baseRequestDto.pageLimit);
                var links = PaginationLinkHelper.GeneratePaginationLinks(fullUrl, baseRequestDto, totalPages);

                var result = new
                {
                    meta = new
                    {
                        metaResponse.status_code,
                        metaResponse.message,
                        pagination = new
                        {
                            total = totalGroups,
                            count = rows.Count,
                            per_page = baseRequestDto.pageLimit,
                            total_pages = totalPages,
                            links
                        }
                    },
                    request = baseRequestDto,
                    data = rows
                };

                return JsonSerializer.Serialize(result);
            }
            catch (Exception ex)
            {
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
