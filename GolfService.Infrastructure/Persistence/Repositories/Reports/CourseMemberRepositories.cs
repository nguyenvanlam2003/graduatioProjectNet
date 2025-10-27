using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Dapper;
using GolfService.Application.Common.Dtos.Reports.CourseMembershipSummary.RequestDto;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Infrastructure.Helper.Common;
using GolfService.Share.SeeWork;

namespace GolfService.Infrastructure.Persistence.Repositories.Reports
{
    public class CourseMemberRepositories : ICourseMemberRepositories
    {
        private readonly IDbConnection _dbConnection;
        public CourseMemberRepositories(IDbConnection dbConnection)
        {
            _dbConnection = dbConnection ;
        }

        public async Task<ExportExcellMessage> ExportListAsync(ExportCourseMemberFilterDto courseMemberFilterDto, CancellationToken cancellationToken)
        {
            var courseMemberQuery = new StringBuilder(@"select DATE_FORMAT(o.order_date, '%Y-%m') AS month_year, tp.name,
                                                            count(o.id) as quantity , sum(o.total_order)  as total_revenue,
                                                            COALESCE(tp.total_price / NULLIF(SUM(o.total_order), 0)*100, 0) AS performance,
                                                            DENSE_RANK() OVER (
                                                                ORDER BY ROUND(COALESCE(tp.total_price / NULLIF(SUM(o.total_order), 0) * 100, 0), 2) DESC
                                                              ) AS rank
                                                            from orders o
                                                            join tableprices tp on tp.id = o.table_price_id
                                                            join members m on m.id = o.member_id
                                                            where o.order_payment = o.total_order 
                                                            and o.tenant_id = @TenantId ");
            var summaryQuery = new StringBuilder(@"SELECT SUM(quantity) AS total_quantity,
                                                      SUM(total_revenue) AS total_revenue,
                                                      SUM(performance) AS total_performance
                                                  --     COUNT(*) AS total_record
                                                    FROM (
                                                      SELECT 
                                                        COUNT(o.id) AS quantity,
                                                        SUM(o.total_order) AS total_revenue,
                                                        COALESCE(tp.total_price / NULLIF(SUM(o.total_order), 0) * 100, 0) AS performance
                                                      FROM orders o
                                                      JOIN tableprices tp ON tp.id = o.table_price_id
                                                      join members m on m.id = o.member_id
                                                      WHERE o.order_payment = o.total_order and  o.tenant_id = @TenantId ");
            var parameters = new DynamicParameters();
            parameters.Add("@TenantId", courseMemberFilterDto.tenant_id);
            if (!string.IsNullOrEmpty(courseMemberFilterDto.fromDate) && !string.IsNullOrEmpty(courseMemberFilterDto.toDate))
            {
                courseMemberQuery.Append(" AND DATE_FORMAT(o.order_date, '%Y-%m') BETWEEN @FromDate AND @ToDate");
                summaryQuery.Append(" AND DATE_FORMAT(o.order_date, '%Y-%m') BETWEEN @FromDate AND @ToDate");
                parameters.Add("@FromDate", courseMemberFilterDto.fromDate);
                parameters.Add("@ToDate", courseMemberFilterDto.toDate);
            }
            // Xử lý điều kiện order_type
            if (courseMemberFilterDto.order_type == 0)
            {
                courseMemberQuery.Append(" AND tp.order_type= 0");
                summaryQuery.Append(" AND tp.order_type= 0");
            }
            else if (courseMemberFilterDto.order_type == 2)
            {
                courseMemberQuery.Append(" AND tp.order_type = 2");
                summaryQuery.Append(" AND tp.order_type = 2");
            }
            else
            {
                courseMemberQuery.Append(" AND (tp.order_type = 2 or tp.order_type=0)");
                summaryQuery.Append(" AND (tp.order_type = 2 or tp.order_type=0)");
            }

            // Xử lý điều kiện order_status
            if (courseMemberFilterDto.order_status == 0)
            {
                courseMemberQuery.Append(" and o.is_disable = 0  and (o.is_active= 0 OR o.expire_date >=now())");
                summaryQuery.Append(" and o.is_disable = 0  and (o.is_active= 0 OR o.expire_date >=now())");
            }
            else if (courseMemberFilterDto.order_status == 1)
            {
                courseMemberQuery.Append(" and (o.is_disable = 1  or (o.is_active= 1 and o.expire_date < now()))");
                summaryQuery.Append(" and (o.is_disable = 1  or (o.is_active= 1 and o.expire_date < now()))");
            }

            // Xử lý điều kiện branches
            if (courseMemberFilterDto.branches != null && courseMemberFilterDto.branches.Any())
            {
                courseMemberQuery.Append(" and m.branch_id in @Branches");
                summaryQuery.Append(" and m.branch_id in @Branches");
                parameters.Add("@Branches", courseMemberFilterDto.branches);
            }
            courseMemberQuery.Append(@" group by tp.name, DATE_FORMAT(o.order_date, '%Y-%m') 
                                            ORDER BY performance DESC");
            summaryQuery.Append(@" GROUP BY tp.name, DATE_FORMAT(o.order_date, '%Y-%m')) AS t;");

            // thực thi truy vấn
            var rawCourseMember = await _dbConnection.QueryAsync(courseMemberQuery.ToString(), parameters);
            var rawSummary = await _dbConnection.QuerySingleAsync(summaryQuery.ToString(), parameters);


            var dataWithIndex = rawCourseMember.Select((item, index) =>
            {
                item.stt = index + 1; // đánh số từ 1
                return item;
            }).ToList();

            return new ExportExcellMessage
            {
                config = new
                {
                    template_file = "BA_Bao_cao_loai_khoa_hoc_va_the_hoi_vien_duoc_ban_trong_thang_nay.xlsx",
                    file_name = $"CourseMemberReport_{courseMemberFilterDto.tenant_id}_{DateTime.UtcNow.Ticks}.xlsx",
                    template_level = 1.0,
                    dir_template = "\\/var\\/www\\/nextcrm-worker\\/storage\\/app\\/public\\/excel_templates",
                    dir_tmp = "\\/var\\/www\\/nextcrm-worker\\/storage\\/app\\/public\\/excel_tmp",
                },
                global_marker = new
                {
                    StartDate = courseMemberFilterDto.fromDate,
                    EndDate = courseMemberFilterDto.toDate,
                },
                data = new
                {
                    Summaries= rawSummary,
                    CourseMembers = dataWithIndex
                }
            };

        }

        public async Task<string> GetListAsync(CourseMemberFilterDto courseMemberFilterDto, string fullUrl, CancellationToken cancellationToken)
        {
            MetaRespones metaResponse = new MetaRespones();
            try
            {
                int offset = (courseMemberFilterDto.page - 1) * courseMemberFilterDto.pageLimit;
                var courseMemberQuery = new StringBuilder(@"select DATE_FORMAT(o.order_date, '%Y-%m') AS month_year, tp.name,
                                                            count(o.id) as quantity , sum(o.total_order)  as total_revenue,
                                                            COALESCE(tp.total_price / NULLIF(SUM(o.total_order), 0)*100, 0) AS performance,
                                                            DENSE_RANK() OVER (
                                                                ORDER BY ROUND(COALESCE(tp.total_price / NULLIF(SUM(o.total_order), 0) * 100, 0), 2) DESC
                                                              ) AS rank
                                                            from orders o
                                                            join tableprices tp on tp.id = o.table_price_id
                                                            join members m on m.id = o.member_id
                                                            where o.order_payment = o.total_order 
                                                            and o.tenant_id = @TenantId ");
                var summaryQuery = new StringBuilder(@"SELECT SUM(quantity) AS total_quantity,
                                                      SUM(total_revenue) AS total_revenue,
                                                      SUM(performance) AS total_performance,
                                                       COUNT(*) AS total_record
                                                    FROM (
                                                      SELECT 
                                                        COUNT(o.id) AS quantity,
                                                        SUM(o.total_order) AS total_revenue,
                                                        COALESCE(tp.total_price / NULLIF(SUM(o.total_order), 0) * 100, 0) AS performance
                                                      FROM orders o
                                                      JOIN tableprices tp ON tp.id = o.table_price_id
                                                      join members m on m.id = o.member_id
                                                      WHERE o.order_payment = o.total_order and  o.tenant_id = @TenantId ");
                var parameters = new DynamicParameters();
                parameters.Add("@TenantId", courseMemberFilterDto.tenant_id);
                if (!string.IsNullOrEmpty(courseMemberFilterDto.fromDate) && !string.IsNullOrEmpty(courseMemberFilterDto.toDate))
                {
                    courseMemberQuery.Append(" AND DATE_FORMAT(o.order_date, '%Y-%m') BETWEEN @FromDate AND @ToDate");
                    summaryQuery.Append(" AND DATE_FORMAT(o.order_date, '%Y-%m') BETWEEN @FromDate AND @ToDate");
                    parameters.Add("@FromDate", courseMemberFilterDto.fromDate);
                    parameters.Add("@ToDate", courseMemberFilterDto.toDate);
                }
                // Xử lý điều kiện order_type
                if (courseMemberFilterDto.order_type == 0)
                {
                    courseMemberQuery.Append(" AND tp.order_type= 0");
                    summaryQuery.Append(" AND tp.order_type= 0");
                }
                else if (courseMemberFilterDto.order_type == 2)
                {
                    courseMemberQuery.Append(" AND tp.order_type = 2");
                    summaryQuery.Append(" AND tp.order_type = 2");
                }
                else
                {
                    courseMemberQuery.Append(" AND (tp.order_type = 2 or tp.order_type=0)");
                    summaryQuery.Append(" AND (tp.order_type = 2 or tp.order_type=0)");
                }

                // Xử lý điều kiện order_status
                if (courseMemberFilterDto.order_status == 0)
                {
                    courseMemberQuery.Append(" and o.is_disable = 0  and (o.is_active= 0 OR o.expire_date >=now())");
                    summaryQuery.Append(" and o.is_disable = 0  and (o.is_active= 0 OR o.expire_date >=now())");
                }
                else if (courseMemberFilterDto.order_status == 1)
                {
                    courseMemberQuery.Append(" and (o.is_disable = 1  or (o.is_active= 1 and o.expire_date < now()))");
                    summaryQuery.Append(" and (o.is_disable = 1  or (o.is_active= 1 and o.expire_date < now()))");
                }

                // Xử lý điều kiện branches
                if (courseMemberFilterDto.branches != null && courseMemberFilterDto.branches.Any())
                {
                    courseMemberQuery.Append(" and m.branch_id in @Branches");
                    summaryQuery.Append(" and m.branch_id in @Branches");
                    parameters.Add("@Branches", courseMemberFilterDto.branches);
                }
                courseMemberQuery.Append(@" group by tp.name, DATE_FORMAT(o.order_date, '%Y-%m') 
                                            ORDER BY performance DESC
                                            LIMIT @pageSize OFFSET @offset");
                summaryQuery.Append(@" GROUP BY tp.name, DATE_FORMAT(o.order_date, '%Y-%m')) AS t;");
                // phân trang  Thêm LIMIT/OFFSET
                parameters.Add("@pageSize", courseMemberFilterDto.pageLimit);
                parameters.Add("@offset", offset);

                // thực thi truy vấn
                var rawCourseMember = await _dbConnection.QueryAsync(courseMemberQuery.ToString(), parameters);
                var rawSummary = await _dbConnection.QuerySingleAsync(summaryQuery.ToString(), parameters);

                // tổng số bản ghi
                var recordsTotal = rawSummary.total_record ?? 0;
                int totalPages = (int)Math.Ceiling((double)recordsTotal / courseMemberFilterDto.pageLimit);
                var links = PaginationLinkHelper.GeneratePaginationLinks(fullUrl, courseMemberFilterDto, totalPages);
                var dataWithIndex = rawCourseMember.Select((item, index) =>
                {
                    item.stt = index + offset + 1; // đánh số từ 1
                    return item;
                }).ToList();
                var result = new
                {
                    meta = new
                    {
                        metaResponse.status_code,
                        metaResponse.message,
                        pagination = new
                        {
                            total = recordsTotal,
                            count = rawCourseMember.Count(),
                            per_page = courseMemberFilterDto.pageLimit,
                            total_pages = totalPages,
                            links
                        }
                    },
                    request = courseMemberFilterDto,
                    recordsTotal,
                    summary = rawSummary,
                    data = dataWithIndex
                };
                return JsonSerializer.Serialize(result);

            }
            catch (Exception ex)
            {
                // Gán giá trị cho metaResponse
                metaResponse.status_code = 1;
                metaResponse.message = ex.Message;

                var errorResult = new
                {
                    meta = new
                    {
                        metaResponse,
                        pagination = new object()
                    },
                    data = new List<object>()
                };

                return JsonSerializer.Serialize(metaResponse);
            }
            throw new NotImplementedException();
        }
    }
}
