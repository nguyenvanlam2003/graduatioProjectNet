using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Dapper;
using GolfService.Application.Common.Dtos.Reports.ReportDebits.Requests;
using GolfService.Application.Common.Dtos.Reports;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Infrastructure.Helper.Common;
using GolfService.Share.SeeWork;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using GolfService.Application.Common.Dtos.Reports.ReportDebits.Responses;
using FlexCel.Report;

namespace GolfService.Infrastructure.Persistence.Repositories.Reports
{
    public class ReportDebitRepository : IReportDebitRepository
    {
        private readonly IDbConnection _dbConnection;
        private readonly ILogger<ReportDebitRepository> _logger;
        private readonly IHttpContextAccessor _httpContextAccessor;
        public ReportDebitRepository(IDbConnection dbConnection, ILogger<ReportDebitRepository> logger, IHttpContextAccessor httpContextAccessor)
        {
            _dbConnection = dbConnection;
            _logger = logger;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<UploadExcelMessage> ExportReportDebitAsync(ReportDebitFilterDto debitFilterDto, string topic)
        {
            MetaRespones metaResponse = new MetaRespones();
            try
            {

                var CteSql = @"WITH debit_fulls AS (
                                SELECT
                                    m.id,
                                    m.code,
                                    m.full_name,
                                    t.id AS transaction_id,
                                    t.transaction_date AS date,
                                    'sell' AS transaction_type,
                                    COALESCE(CASE 
                                        WHEN tp.payment_type = 'out_come' THEN SUM(COALESCE(tp.amount, 0))
                                        WHEN t.sub_type = 'sell_order' THEN t.final_total
                                    END, 0) AS debit_money,
                                    COALESCE(CASE 
                                        WHEN tp.payment_type = 'in_come' THEN SUM(COALESCE(tp.amount, 0))
                                        WHEN t.sub_type = 'sell_return' THEN t.final_total
                                    END, 0) AS no_debit_money
                                FROM transactions t
                                JOIN customers c ON t.customer_id = c.id AND t.sub_type IN ('sell_order','sell_return')
                                JOIN members m ON m.id = c.subject_id AND c.subject_type = 'App\\Models\\Member\\Member'
                                LEFT JOIN transaction_payments tp ON tp.transaction_id = t.id
                                WHERE t.tenant_id = @tenant_id
                                  AND t.transaction_date <= @toDate
                                  /**branchFilter_t**/
                                  /**whereFullName**/
                                GROUP BY m.id, t.id
                                UNION ALL
                                SELECT
                                    m.id,
                                    m.code,
                                    m.full_name,
                                    o.id AS transaction_id,
                                    o.order_date AS date,
                                    'gym' AS transaction_type,
                                    o.total_order AS debit_money,
                                    SUM(COALESCE(gi.total_money,0)) AS no_debit_money
                                FROM orders o
                                JOIN members m ON m.id = o.member_id
                                LEFT JOIN gym_incomes gi ON gi.refer_id = o.id AND gi.refer_type = 'GYM_ORDER'
                                WHERE o.tenant_id = @tenant_id
                                  AND o.order_date <= @toDate
                                  /**branchFilter_o**/
                                  /**whereFullName**/
                                GROUP BY m.id, o.id
                                UNION ALL
                                SELECT
                                    m.id,
                                    m.code,
                                    m.full_name,
                                    bp.id AS transaction_id,
                                    bp.created_at AS date,
                                    'booking' AS transaction_type,
                                    bp.final_total_amount AS debit_money,
                                    SUM(COALESCE(gi.total_money,0)) AS no_debit_money
                                FROM booking_pitches bp
                                JOIN members m ON m.id = bp.member_id
                                    AND ((bp.parent_id IS NULL AND bp.order_id IS NULL AND bp.is_event = 0)
                                      OR (bp.is_event = 1 AND bp.member_id IS NOT NULL))
                                LEFT JOIN gym_incomes gi ON gi.refer_id = bp.id AND gi.refer_type = 'booking_pitch'
                                WHERE bp.tenant_id = @tenant_id
                                  AND bp.created_at <= @toDate
                                  /**branchFilter_bp**/
                                  /**whereFullName**/
                                GROUP BY m.id, bp.id) ";
                string SelectQuery = @",outstanding_debt as (
                                SELECT
                                   df.id ,
                                   df.code,
                                   df.full_name,
                                sum(case 
	                                when df.date <@prevDate then df.debit_money
	                                else 0
                                end) as prev_debit_money,
                                 sum(case 
	                                when df.date <@prevDate then df.no_debit_money
	                                else 0
                                end) as prev_no_debit_money,
                                sum(case 
	                                when df.date >@fromDate and df.`date` <=@toDate then df.debit_money
	                                else 0
                                end) as during_debit_money,
                                 sum(case 
	                                when df.date >@fromDate and df.`date` <=@toDate then df.no_debit_money
	                                else 0
                                end) as during_no_debit_money
                                FROM debit_fulls df
                                group by df.id )
                                select od.id, od.code as member_code, od.full_name, 
                                case 
	                                when prev_debit_money - prev_no_debit_money > 0 then  prev_debit_money - prev_no_debit_money
	                                else 0
                                end as prev_debit_money,
                                case 
	                                when  prev_no_debit_money - od.prev_debit_money  > 0 then  prev_no_debit_money - od.prev_debit_money 
	                                else 0
                                end as prev_no_debit_money,during_debit_money,  during_no_debit_money , 
                                case 
	                                when (prev_debit_money + during_debit_money)- (prev_no_debit_money + during_no_debit_money ) > 0 then (prev_debit_money + during_debit_money)- (prev_no_debit_money + during_no_debit_money )
	                                else 0
                                end as end_debit_money,
                                case 
	                                when (prev_no_debit_money + during_no_debit_money )- (prev_debit_money + during_debit_money) > 0 then (prev_no_debit_money + during_no_debit_money ) -  (prev_debit_money + during_debit_money)
	                                else 0
                                end as end_no_debit_money
                                FROM outstanding_debt od";


                var parameters = new DynamicParameters();
                parameters.Add("@tenant_id", debitFilterDto.tenant_id);

                if (string.IsNullOrEmpty(debitFilterDto.fromDate) || string.IsNullOrEmpty(debitFilterDto.toDate)
                    || debitFilterDto.fromDate == "string" || debitFilterDto.toDate == "string")
                {
                    var today = DateTime.Now.Date;
                    debitFilterDto.fromDate = today.ToString("yyyy-MM-dd");
                    debitFilterDto.toDate = today.ToString("yyyy-MM-dd");
                }

                // Ép string → DateTime
                if (DateTime.TryParse(debitFilterDto.fromDate, out var fromDateValue))
                {
                    var prevDate = fromDateValue.AddDays(-1);
                    string prevDateStr = prevDate.ToString("yyyy-MM-dd");

                    parameters.Add("@prevDate", $"{prevDateStr} 23:59:59");
                }
                else
                {
                    // Nếu chuỗi fromDate không parse được thì fallback
                    _logger.LogInformation("fromDate không hợp lệ!");
                }

                parameters.Add("@fromDate", $"{debitFilterDto.fromDate} 00:00:00");
                parameters.Add("@toDate", $"{debitFilterDto.toDate} 23:59:59");


                // điều kiện lọc theo chi nhánh hoặc theo tên khách hàng 

                if (!string.IsNullOrEmpty(debitFilterDto.search))
                {
                    CteSql = CteSql.Replace("/**whereFullName**/", "AND m.full_name LIKE CONCAT('%', @fullName, '%')");
                    parameters.Add("@fullName", debitFilterDto.search);
                }
                else
                {
                    CteSql = CteSql.Replace("/**whereFullName**/", "");
                }

                // Thêm danh sách branch
                if (debitFilterDto.branch_ids != null && debitFilterDto.branch_ids.Any())
                {
                    CteSql = CteSql
                        .Replace("/**branchFilter_t**/", "AND t.branch_id IN @BranchIds")
                        .Replace("/**branchFilter_o**/", "AND o.branch_id IN @BranchIds")
                        .Replace("/**branchFilter_bp**/", "AND bp.branch_id IN @BranchIds");
                    parameters.Add("@BranchIds", debitFilterDto.branch_ids);
                }
                else
                {
                    CteSql = CteSql
                        .Replace("/**branchFilter_t**/", "")
                        .Replace("/**branchFilter_o**/", "")
                        .Replace("/**branchFilter_bp**/", "");
                }

                string sql = CteSql + SelectQuery + ";" + "SELECT tenant_code FROM tenants WHERE id = @tenant_id";

                List<ReportDebitResDto> reportDebitResDtos;
                string tenant_code;

                using (var multi = await _dbConnection.QueryMultipleAsync(sql, parameters))
                {
                    reportDebitResDtos = (await multi.ReadAsync<ReportDebitResDto>()).ToList();
                    tenant_code = await multi.ReadSingleOrDefaultAsync<string>();
                }
                var dataWithIndex = reportDebitResDtos.Select((item, index) =>
                {
                    item.stt = index + 1; // đánh số từ 1
                    return item;
                }).ToList();
                DataSet data = new DataSet();
                var json_debit = JsonConvert.SerializeObject(dataWithIndex);
                DataTable table_debit = JsonConvert.DeserializeObject<DataTable>(json_debit);
                table_debit.TableName = "debits";

                data.Tables.Add(table_debit);


                var fileName = $"DebitReport-{DateTime.UtcNow.Ticks}.xlsx";

                var basePath = Directory.GetCurrentDirectory();
                //var privateKeyPath = Path.Combine(basePath, "Keys", "private_key.txt");
                var TemplatePathLocal = Path.Combine(basePath, "Templates", "BA_Bao_cao_cong_no.xlsx");
                var ReportPathLocal = Path.Combine(basePath, "Reports", fileName);

                using (FlexCelReport fr = new FlexCelReport(true))
                {
                    fr.SetValue("startDate", debitFilterDto.fromDate);
                    fr.SetValue("endDate", debitFilterDto.toDate);
                    fr.AddTable(data);
                    fr.Run(TemplatePathLocal, ReportPathLocal);
                }
                metaResponse.message = $"Đã xuất file thành công tại thư mục{ReportPathLocal}";
                _logger.LogInformation(message: metaResponse.message);

                var excelBytes = await File.ReadAllBytesAsync(ReportPathLocal);
                var base64Excel = Convert.ToBase64String(excelBytes);
                UploadExcelMessage uploadExcelMessage = new UploadExcelMessage
                {
                    Base64Content = base64Excel,
                    FileName = fileName,
                    Topic = topic,
                };
                return uploadExcelMessage;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Lỗi catch: {ex}| StackTrace: {ex.StackTrace}");
                return null;
            }
            throw new NotImplementedException();
        }

        public async Task<UploadExcelMessage> ExportReverseReportDebitAsync(ReverseReportDebitFilterDto reqDto, string topic)
        {
            MetaRespones metaResponse = new MetaRespones();
            try
            {

                string cteQuery = @"with debit_fulls as( 
                                SELECT
                                   m.id ,
                                   m.code,
                                   m.full_name,
                                   t.id as transaction_id,
                                   t.invoice_no AS transaction_code,
                                   t.transaction_date as date ,
                                   case 
   	                                 when t.sub_type ='sell_order' then CONCAT('Đơn bán hàng: ',t.invoice_no, 'X',t.final_total)
   	                                 when t.sub_type ='sell_return' then CONCAT('Đơn trả hàng: ',t.invoice_no, 'X',t.final_total)
                                   end as note,
                                   'sell' as transaction_type ,
                                    COALESCE(case 
	                                 when tp.payment_type ='out_come' then sum(COALESCE(tp.amount,0))
   	                                 when t.sub_type ='sell_order' then t.final_total 
                                   end,0) as debit_money,
                                   COALESCE(case 
	                                 when tp.payment_type ='in_come' then sum(COALESCE(tp.amount,0))
   	                                 when t.sub_type ='sell_return' then t.final_total 
                                   end,0) as no_debit_money
                                FROM transactions t 
                                join customers c on t.customer_id  = c.id and t.sub_type in('sell_order' ,'sell_return' ) 
                                join members m on m.id = c.subject_id  and c.subject_type  ='App\\Models\\Member\\Member' 
                                left join transaction_payments tp on tp.transaction_id  = t.id 
                                where t.tenant_id  = @tenant_id and t.transaction_date <= @toDate and m.id = @id /**branchFilter_t**/
                                group by m.id, t.id
                                union all 
                                SELECT
                                   m.id ,
                                   m.code,
                                   m.full_name,
                                   o.id as transaction_id,
                                   o.order_code AS transaction_code,
                                   o.order_date as date,
                                   CONCAT('Hợp đồng: ',o.order_code , 'X',o.total_order ) as note,
                                  'gym' as transaction_type ,
                                   o.total_order as debit_money,
                                   sum(COALESCE(gi.total_money,0)) as no_debit_money
                                FROM orders o 
                                join members m on m.id = o.member_id 
                                left join gym_incomes gi on gi.refer_id = o.id and gi.refer_type = 'GYM_ORDER'
                                where o.tenant_id =@tenant_id and o.order_date <= @toDate  and m.id = @id /**branchFilter_o**/
                                group by  m.id, o.id
                                UNION all
                                SELECT
                                   m.id ,
                                   m.code,
                                   m.full_name,
                                   bp.id as transaction_id,
                                   bp.code AS transaction_code,
                                   bp.created_at as date,
                                   CONCAT('Hóa đơn sân: ',bp.code ,'X',bp.final_total_amount) as note,
                                  'booking' as transaction_type ,
                                   bp.final_total_amount  as debit_money,
                                  sum(COALESCE(gi.total_money,0)) as no_debit_money
                                FROM booking_pitches bp 
                                JOIN members m on m.id = bp.member_id and ((bp.parent_id is null and bp.order_id is null and bp.is_event =0)or(bp.is_event = 1 and bp.member_id is not null))   
                                left join gym_incomes gi on gi.refer_id  = bp.id and gi.refer_type ='booking_pitch' 
                                where bp.tenant_id =@tenant_id and bp.created_at <= @toDate and m.id = @id  /**branchFilter_bp**/
                                GROUP by m.id , bp.id)";
                string SelectDeTailQuery = @" SELECT df.id , df.transaction_code, df.date, df.note , df.debit_money as during_debit_money, df.no_debit_money as during_no_debit_money FROM debit_fulls df where df.date >@fromDate and df.`date` <=@toDate";
                string SelectBalanceQuery = @" ,outstanding_debt as (
                                            SELECT
                                               df.id ,
                                               df.code ,
                                               df.full_name,
                                            sum(case 
	                                            when df.date <@prevDate then df.debit_money
	                                            else 0
                                            end) as prev_debit_money,
                                             sum(case 
	                                            when df.date <@prevDate then df.no_debit_money
	                                            else 0
                                            end) as prev_no_debit_money,
                                            sum(case 
	                                            when df.date >@fromDate and df.`date` <=@toDate then df.debit_money
	                                            else 0
                                            end) as during_debit_money,
                                             sum(case 
	                                            when df.date >@fromDate and df.`date` <=@toDate then df.no_debit_money
	                                            else 0
                                            end) as during_no_debit_money
                                            FROM debit_fulls df
                                            group by df.id )
                                            select od.id, od.code as member_code, od.full_name, 
                                            case 
	                                            when prev_debit_money - prev_no_debit_money > 0 then  prev_debit_money - prev_no_debit_money
	                                            else 0
                                            end as prev_debit_money,
                                            case 
	                                            when  prev_no_debit_money - od.prev_debit_money  > 0 then  prev_no_debit_money - od.prev_debit_money 
	                                            else 0
                                            end as prev_no_debit_money,during_debit_money,  during_no_debit_money , 
                                            case 
	                                            when (prev_debit_money + during_debit_money)- (prev_no_debit_money + during_no_debit_money ) > 0 then (prev_debit_money + during_debit_money)- (prev_no_debit_money + during_no_debit_money )
	                                            else 0
                                            end as end_debit_money,
                                            case 
	                                            when (prev_no_debit_money + during_no_debit_money )- (prev_debit_money + during_debit_money) > 0 then (prev_no_debit_money + during_no_debit_money ) -  (prev_debit_money + during_debit_money)
	                                            else 0
                                            end as end_no_debit_money
                                            FROM outstanding_debt od";


                var parameters = new DynamicParameters();
                parameters.Add("@tenant_id", reqDto.tenant_id);
                parameters.Add("@id", reqDto.id);

                if (string.IsNullOrEmpty(reqDto.fromDate) || string.IsNullOrEmpty(reqDto.toDate)
                    || reqDto.fromDate == "string" || reqDto.toDate == "string")
                {
                    var today = DateTime.Now.Date;
                    reqDto.fromDate = today.ToString("yyyy-MM-dd");
                    reqDto.toDate = today.ToString("yyyy-MM-dd");
                }

                // Ép string → DateTime
                if (DateTime.TryParse(reqDto.fromDate, out var fromDateValue))
                {
                    var prevDate = fromDateValue.AddDays(-1);
                    string prevDateStr = prevDate.ToString("yyyy-MM-dd");

                    parameters.Add("@prevDate", $"{prevDateStr} 23:59:59");
                }
                else
                {
                    // Nếu chuỗi fromDate không parse được thì fallback
                    _logger.LogInformation("fromDate không hợp lệ!");
                }

                parameters.Add("@fromDate", $"{reqDto.fromDate} 00:00:00");
                parameters.Add("@toDate", $"{reqDto.toDate} 23:59:59");
                // Thêm danh sách branch
                if (reqDto.branch_ids != null && reqDto.branch_ids.Any())
                {
                    cteQuery = cteQuery
                        .Replace("/**branchFilter_t**/", "AND t.branch_id IN @BranchIds")
                        .Replace("/**branchFilter_o**/", "AND o.branch_id IN @BranchIds")
                        .Replace("/**branchFilter_bp**/", "AND bp.branch_id IN @BranchIds");
                    parameters.Add("@BranchIds", reqDto.branch_ids);
                }
                else
                {
                    cteQuery = cteQuery
                        .Replace("/**branchFilter_t**/", "")
                        .Replace("/**branchFilter_o**/", "")
                        .Replace("/**branchFilter_bp**/", "");
                }
                List<ReverseReportDebitResDto> reverseReportDebitRes;
                ReportDebitResDto reportDebitResDto;
                string tenant_code;
                string sql = cteQuery + SelectDeTailQuery + ";" + cteQuery + SelectBalanceQuery + ";" + "SELECT tenant_code FROM tenants WHERE id = @tenant_id";
                using (var multi = await _dbConnection.QueryMultipleAsync(sql, parameters))
                {
                    reverseReportDebitRes = (await multi.ReadAsync<ReverseReportDebitResDto>()).ToList();
                    reportDebitResDto = await multi.ReadSingleOrDefaultAsync<ReportDebitResDto>();
                    tenant_code = await multi.ReadSingleOrDefaultAsync<string>();
                }
                var dataWithIndex = reverseReportDebitRes.Select((item, index) =>
                {
                    item.stt = index + 1;
                    return item;
                });

                DataSet data = new DataSet();
                var json_debit = JsonConvert.SerializeObject(dataWithIndex);
                DataTable table_debit = JsonConvert.DeserializeObject<DataTable>(json_debit);
                table_debit.TableName = "debit_details";

                data.Tables.Add(table_debit);


                var fileName = $"DebitReportReverse-{DateTime.UtcNow.Ticks}.xlsx";

                var basePath = Directory.GetCurrentDirectory();
                //var privateKeyPath = Path.Combine(basePath, "Keys", "private_key.txt");
                var TemplatePathLocal = Path.Combine(basePath, "Templates", "BA_Truy_xuat_bao_cao_cong_no.xlsx");
                var ReportPathLocal = Path.Combine(basePath, "Reports", fileName);

                using (FlexCelReport fr = new FlexCelReport(true))
                {
                    fr.SetValue("startDate", reqDto.fromDate);
                    fr.SetValue("endDate", reqDto.toDate);
                    fr.SetValue("fullName", reportDebitResDto.full_name);
                    fr.SetValue("prevDebitMoney", reportDebitResDto.prev_debit_money);
                    fr.SetValue("prevNoDebitMoney", reportDebitResDto.prev_no_debit_money);
                    fr.SetValue("duringDebitMoney", reportDebitResDto.during_debit_money);
                    fr.SetValue("duringNoDebitMoney", reportDebitResDto.during_no_debit_money);
                    fr.SetValue("endDebitMoney", reportDebitResDto.end_debit_money);
                    fr.SetValue("endNoDebitMoney", reportDebitResDto.end_no_debit_money);
                    fr.AddTable(data);
                    fr.Run(TemplatePathLocal, ReportPathLocal);
                }
                metaResponse.message = $"Đã xuất file thành công tại thư mục{ReportPathLocal}";
                _logger.LogInformation(message: metaResponse.message);

                var excelBytes = await File.ReadAllBytesAsync(ReportPathLocal);
                var base64Excel = Convert.ToBase64String(excelBytes);
                UploadExcelMessage uploadExcelMessage = new UploadExcelMessage
                {
                    Base64Content = base64Excel,
                    FileName = fileName,
                    Topic = topic,
                };
                return uploadExcelMessage;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Lỗi catch: {ex}| StackTrace: {ex.StackTrace}");
                return null;
            }
            throw new NotImplementedException();
        }

        public async Task<string> GetReportDebitAsync(ReportDebitFilterDto debitFilterDto)
        {
            MetaRespones metaResponse = new MetaRespones();
            try
            {
                // Lấy giá trị header
                var header = GetValueHeader.GetData(_httpContextAccessor.HttpContext.Request);
                var request = _httpContextAccessor.HttpContext.Request;
                string fullUrl = $"{request.Scheme}://{request.Host}{request.Path}";
                // Kiểm tra xem header có null hay không
                if (string.IsNullOrEmpty(header.TenantId))
                {
                    bool isLocalhost = _httpContextAccessor.HttpContext.Request.Host.Host.Contains("localhost");
                    if (!isLocalhost)
                    {
                        metaResponse.status_code = 1;
                        metaResponse.message = (string.IsNullOrEmpty(header.TenantId) ? "tenant_Id is required." : string.Empty);

                        return System.Text.Json.JsonSerializer.Serialize(new
                        {

                            meta = metaResponse,
                            data = new List<object>()
                        });
                    }
                }
                else
                {
                    debitFilterDto.tenant_id = string.IsNullOrEmpty(header.TenantId) != true ? int.Parse(header.TenantId) : null;
                }

                int offset = (debitFilterDto.page - 1) * debitFilterDto.pageLimit;
                var CteSql = @"WITH debit_fulls AS (
                                SELECT
                                    m.id,
                                    m.code,
                                    m.full_name,
                                    t.id AS transaction_id,
                                    t.transaction_date AS date,
                                    'sell' AS transaction_type,
                                    COALESCE(CASE 
                                        WHEN tp.payment_type = 'out_come' THEN SUM(COALESCE(tp.amount, 0))
                                        WHEN t.sub_type = 'sell_order' THEN t.final_total
                                    END, 0) AS debit_money,
                                    COALESCE(CASE 
                                        WHEN tp.payment_type = 'in_come' THEN SUM(COALESCE(tp.amount, 0))
                                        WHEN t.sub_type = 'sell_return' THEN t.final_total
                                    END, 0) AS no_debit_money
                                FROM transactions t
                                JOIN customers c ON t.customer_id = c.id AND t.sub_type IN ('sell_order','sell_return')
                                JOIN members m ON m.id = c.subject_id AND c.subject_type = 'App\\Models\\Member\\Member'
                                LEFT JOIN transaction_payments tp ON tp.transaction_id = t.id
                                WHERE t.tenant_id = @tenant_id
                                  AND t.transaction_date <= @toDate
                                  /**branchFilter_t**/
                                  /**whereFullName**/
                                GROUP BY m.id, t.id
                                UNION ALL
                                SELECT
                                    m.id,
                                    m.code,
                                    m.full_name,
                                    o.id AS transaction_id,
                                    o.order_date AS date,
                                    'gym' AS transaction_type,
                                    o.total_order AS debit_money,
                                    SUM(COALESCE(gi.total_money,0)) AS no_debit_money
                                FROM orders o
                                JOIN members m ON m.id = o.member_id
                                LEFT JOIN gym_incomes gi ON gi.refer_id = o.id AND gi.refer_type = 'GYM_ORDER'
                                WHERE o.tenant_id = @tenant_id
                                  AND o.order_date <= @toDate
                                  /**branchFilter_o**/
                                  /**whereFullName**/
                                GROUP BY m.id, o.id
                                UNION ALL
                                SELECT
                                    m.id,
                                    m.code,
                                    m.full_name,
                                    bp.id AS transaction_id,
                                    bp.created_at AS date,
                                    'booking' AS transaction_type,
                                    bp.final_total_amount AS debit_money,
                                    SUM(COALESCE(gi.total_money,0)) AS no_debit_money
                                FROM booking_pitches bp
                                JOIN members m ON m.id = bp.member_id
                                    AND ((bp.parent_id IS NULL AND bp.order_id IS NULL AND bp.is_event = 0)
                                      OR (bp.is_event = 1 AND bp.member_id IS NOT NULL))
                                LEFT JOIN gym_incomes gi ON gi.refer_id = bp.id AND gi.refer_type = 'booking_pitch'
                                WHERE bp.tenant_id = @tenant_id
                                  AND bp.created_at <= @toDate
                                  /**branchFilter_bp**/
                                  /**whereFullName**/
                                GROUP BY m.id, bp.id) ";
                string SelectQuery = @",outstanding_debt as (
                                SELECT
                                   df.id ,
                                   df.code,
                                   df.full_name,
                                sum(case 
	                                when df.date <@prevDate then df.debit_money
	                                else 0
                                end) as prev_debit_money,
                                 sum(case 
	                                when df.date <@prevDate then df.no_debit_money
	                                else 0
                                end) as prev_no_debit_money,
                                sum(case 
	                                when df.date >@fromDate and df.`date` <=@toDate then df.debit_money
	                                else 0
                                end) as during_debit_money,
                                 sum(case 
	                                when df.date >@fromDate and df.`date` <=@toDate then df.no_debit_money
	                                else 0
                                end) as during_no_debit_money
                                FROM debit_fulls df
                                group by df.id )
                                select od.id, od.code as member_code, od.full_name, 
                                case 
	                                when prev_debit_money - prev_no_debit_money > 0 then  prev_debit_money - prev_no_debit_money
	                                else 0
                                end as prev_debit_money,
                                case 
	                                when  prev_no_debit_money - od.prev_debit_money  > 0 then  prev_no_debit_money - od.prev_debit_money 
	                                else 0
                                end as prev_no_debit_money,during_debit_money,  during_no_debit_money , 
                                case 
	                                when (prev_debit_money + during_debit_money)- (prev_no_debit_money + during_no_debit_money ) > 0 then (prev_debit_money + during_debit_money)- (prev_no_debit_money + during_no_debit_money )
	                                else 0
                                end as end_debit_money,
                                case 
	                                when (prev_no_debit_money + during_no_debit_money )- (prev_debit_money + during_debit_money) > 0 then (prev_no_debit_money + during_no_debit_money ) -  (prev_debit_money + during_debit_money)
	                                else 0
                                end as end_no_debit_money
                                FROM outstanding_debt od";

                string recordQuery = " select count(distinct df.id ) from debit_fulls df";
                string pagingQuery = " LIMIT @pageSize OFFSET @offset";

                var parameters = new DynamicParameters();
                parameters.Add("@tenant_id", debitFilterDto.tenant_id);
                parameters.Add("@pageSize", debitFilterDto.pageLimit);
                parameters.Add("@offset", offset);

                if (string.IsNullOrEmpty(debitFilterDto.fromDate) || string.IsNullOrEmpty(debitFilterDto.toDate)
                    || debitFilterDto.fromDate == "string" || debitFilterDto.toDate == "string")
                {
                    var today = DateTime.Now.Date;
                    debitFilterDto.fromDate = today.ToString("yyyy-MM-dd");
                    debitFilterDto.toDate = today.ToString("yyyy-MM-dd");
                }

                // Ép string → DateTime
                if (DateTime.TryParse(debitFilterDto.fromDate, out var fromDateValue))
                {
                    var prevDate = fromDateValue.AddDays(-1);
                    string prevDateStr = prevDate.ToString("yyyy-MM-dd");

                    parameters.Add("@prevDate", $"{prevDateStr} 23:59:59");
                }
                else
                {
                    // Nếu chuỗi fromDate không parse được thì fallback
                    _logger.LogInformation("fromDate không hợp lệ!");
                }

                parameters.Add("@fromDate", $"{debitFilterDto.fromDate} 00:00:00");
                parameters.Add("@toDate", $"{debitFilterDto.toDate} 23:59:59");


                // điều kiện lọc theo chi nhánh hoặc theo tên khách hàng 

                if (!string.IsNullOrEmpty(debitFilterDto.search))
                {
                    CteSql = CteSql.Replace("/**whereFullName**/", "AND m.full_name LIKE CONCAT('%', @fullName, '%')");
                    parameters.Add("@fullName", debitFilterDto.search);
                }
                else
                {
                    CteSql = CteSql.Replace("/**whereFullName**/", "");
                }

                // Thêm danh sách branch
                if (debitFilterDto.branch_ids != null && debitFilterDto.branch_ids.Any())
                {
                    CteSql = CteSql
                        .Replace("/**branchFilter_t**/", "AND t.branch_id IN @BranchIds")
                        .Replace("/**branchFilter_o**/", "AND o.branch_id IN @BranchIds")
                        .Replace("/**branchFilter_bp**/", "AND bp.branch_id IN @BranchIds");
                    parameters.Add("@BranchIds", debitFilterDto.branch_ids);
                }
                else
                {
                    CteSql = CteSql
                        .Replace("/**branchFilter_t**/", "")
                        .Replace("/**branchFilter_o**/", "")
                        .Replace("/**branchFilter_bp**/", "");
                }

                string sql = CteSql + SelectQuery + pagingQuery + ";" + CteSql + recordQuery;

                List<ReportDebitResDto> reportDebitResDtos;
                int totalRecord;

                using (var multi = await _dbConnection.QueryMultipleAsync(sql, parameters))
                {
                    reportDebitResDtos = (await multi.ReadAsync<ReportDebitResDto>()).ToList();
                    totalRecord = await multi.ReadSingleAsync<int>();
                }
                // đến số trang
                int totalPages = (int)Math.Ceiling((double)totalRecord / debitFilterDto.pageLimit);
                int count = reportDebitResDtos.Count();
                var link = PaginationLinkHelper.GeneratePaginationLinks(fullUrl, debitFilterDto, totalPages);
                var dataWithIndex = reportDebitResDtos.Select((item, index) =>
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
                            total = totalRecord,
                            count = count,
                            per_page = debitFilterDto.pageLimit,
                            total_pages = totalPages,
                            link
                        }
                    },
                    recordsTotal = totalRecord,
                    request = debitFilterDto,
                    data = dataWithIndex
                };
                return System.Text.Json.JsonSerializer.Serialize(result);
            }
            catch (Exception ex)
            {
                // Gán giá trị cho metaResponse
                metaResponse.status_code = 1;
                metaResponse.message = $"Lỗi catch: {ex.Message} | StackTrace: {ex.StackTrace}";
                _logger.LogError($"Lỗi catch: {ex}");

                var errorResult = new
                {
                    meta = metaResponse,
                    request = debitFilterDto,
                    data = new List<object>()
                };

                return System.Text.Json.JsonSerializer.Serialize(errorResult);
            }
            throw new NotImplementedException();
        }

        public async Task<string> GetReverseReportDebitAsnc(ReverseReportDebitFilterDto reqDto)
        {
            MetaRespones metaResponse = new MetaRespones();
            try
            {
                // Lấy giá trị header
                var header = GetValueHeader.GetData(_httpContextAccessor.HttpContext.Request);
                // Kiểm tra xem header có null hay không
                if (string.IsNullOrEmpty(header.TenantId))
                {
                    bool isLocalhost = _httpContextAccessor.HttpContext.Request.Host.Host.Contains("localhost");
                    if (!isLocalhost)
                    {
                        metaResponse.status_code = 1;
                        metaResponse.message = (string.IsNullOrEmpty(header.TenantId) ? "tenant_Id is required." : string.Empty);

                        return System.Text.Json.JsonSerializer.Serialize(new
                        {

                            meta = metaResponse,
                            data = new List<object>()
                        });
                    }
                }
                else
                {
                    reqDto.tenant_id = string.IsNullOrEmpty(header.TenantId) != true ? int.Parse(header.TenantId) : null;
                }

                string cteQuery = @"with debit_fulls as( 
                                SELECT
                                   m.id ,
                                   m.code,
                                   m.full_name,
                                   t.id as transaction_id,
                                   t.invoice_no AS transaction_code,
                                   t.transaction_date as date ,
                                   case 
   	                                 when t.sub_type ='sell_order' then CONCAT('Đơn bán hàng: ',t.invoice_no, 'X',t.final_total)
   	                                 when t.sub_type ='sell_return' then CONCAT('Đơn trả hàng: ',t.invoice_no, 'X',t.final_total)
                                   end as note,
                                   'sell' as transaction_type ,
                                    COALESCE(case 
	                                 when tp.payment_type ='out_come' then sum(COALESCE(tp.amount,0))
   	                                 when t.sub_type ='sell_order' then t.final_total 
                                   end,0) as debit_money,
                                   COALESCE(case 
	                                 when tp.payment_type ='in_come' then sum(COALESCE(tp.amount,0))
   	                                 when t.sub_type ='sell_return' then t.final_total 
                                   end,0) as no_debit_money
                                FROM transactions t 
                                join customers c on t.customer_id  = c.id and t.sub_type in('sell_order' ,'sell_return' ) 
                                join members m on m.id = c.subject_id  and c.subject_type  ='App\\Models\\Member\\Member' 
                                left join transaction_payments tp on tp.transaction_id  = t.id 
                                where t.tenant_id  = @tenant_id and t.transaction_date <= @toDate and m.id = @id /**branchFilter_t**/
                                group by m.id, t.id
                                union all 
                                SELECT
                                   m.id ,
                                   m.code,
                                   m.full_name,
                                   o.id as transaction_id,
                                   o.order_code AS transaction_code,
                                   o.order_date as date,
                                   CONCAT('Hợp đồng: ',o.order_code , 'X',o.total_order ) as note,
                                  'gym' as transaction_type ,
                                   o.total_order as debit_money,
                                   sum(COALESCE(gi.total_money,0)) as no_debit_money
                                FROM orders o 
                                join members m on m.id = o.member_id 
                                left join gym_incomes gi on gi.refer_id = o.id and gi.refer_type = 'GYM_ORDER'
                                where o.tenant_id =@tenant_id and o.order_date <= @toDate  and m.id = @id /**branchFilter_o**/
                                group by  m.id, o.id
                                UNION all
                                SELECT
                                   m.id ,
                                   m.code,
                                   m.full_name,
                                   bp.id as transaction_id,
                                   bp.code AS transaction_code,
                                   bp.created_at as date,
                                   CONCAT('Hóa đơn sân: ',bp.code ,'X',bp.final_total_amount) as note,
                                  'booking' as transaction_type ,
                                   bp.final_total_amount  as debit_money,
                                  sum(COALESCE(gi.total_money,0)) as no_debit_money
                                FROM booking_pitches bp 
                                JOIN members m on m.id = bp.member_id and ((bp.parent_id is null and bp.order_id is null and bp.is_event =0)or(bp.is_event = 1 and bp.member_id is not null))   
                                left join gym_incomes gi on gi.refer_id  = bp.id and gi.refer_type ='booking_pitch' 
                                where bp.tenant_id =@tenant_id and bp.created_at <= @toDate and m.id = @id  /**branchFilter_bp**/
                                GROUP by m.id , bp.id)";
                string SelectDeTailQuery = @" SELECT df.id , df.transaction_code, df.date, df.note , df.debit_money as during_debit_money, df.no_debit_money as during_no_debit_money FROM debit_fulls df where df.date >@fromDate and df.`date` <=@toDate";
                string SelectBalanceQuery = @" ,outstanding_debt as (
                                            SELECT
                                               df.id ,
                                               df.code ,
                                               df.full_name,
                                            sum(case 
	                                            when df.date <@prevDate then df.debit_money
	                                            else 0
                                            end) as prev_debit_money,
                                             sum(case 
	                                            when df.date <@prevDate then df.no_debit_money
	                                            else 0
                                            end) as prev_no_debit_money,
                                            sum(case 
	                                            when df.date >@fromDate and df.`date` <=@toDate then df.debit_money
	                                            else 0
                                            end) as during_debit_money,
                                             sum(case 
	                                            when df.date >@fromDate and df.`date` <=@toDate then df.no_debit_money
	                                            else 0
                                            end) as during_no_debit_money
                                            FROM debit_fulls df
                                            group by df.id )
                                            select od.id, od.code as member_code, od.full_name, 
                                            case 
	                                            when prev_debit_money - prev_no_debit_money > 0 then  prev_debit_money - prev_no_debit_money
	                                            else 0
                                            end as prev_debit_money,
                                            case 
	                                            when  prev_no_debit_money - od.prev_debit_money  > 0 then  prev_no_debit_money - od.prev_debit_money 
	                                            else 0
                                            end as prev_no_debit_money,during_debit_money,  during_no_debit_money , 
                                            case 
	                                            when (prev_debit_money + during_debit_money)- (prev_no_debit_money + during_no_debit_money ) > 0 then (prev_debit_money + during_debit_money)- (prev_no_debit_money + during_no_debit_money )
	                                            else 0
                                            end as end_debit_money,
                                            case 
	                                            when (prev_no_debit_money + during_no_debit_money )- (prev_debit_money + during_debit_money) > 0 then (prev_no_debit_money + during_no_debit_money ) -  (prev_debit_money + during_debit_money)
	                                            else 0
                                            end as end_no_debit_money
                                            FROM outstanding_debt od";


                var parameters = new DynamicParameters();
                parameters.Add("@tenant_id", reqDto.tenant_id);
                parameters.Add("@id", reqDto.id);

                if (string.IsNullOrEmpty(reqDto.fromDate) || string.IsNullOrEmpty(reqDto.toDate)
                    || reqDto.fromDate == "string" || reqDto.toDate == "string")
                {
                    var today = DateTime.Now.Date;
                    reqDto.fromDate = today.ToString("yyyy-MM-dd");
                    reqDto.toDate = today.ToString("yyyy-MM-dd");
                }

                // Ép string → DateTime
                if (DateTime.TryParse(reqDto.fromDate, out var fromDateValue))
                {
                    var prevDate = fromDateValue.AddDays(-1);
                    string prevDateStr = prevDate.ToString("yyyy-MM-dd");

                    parameters.Add("@prevDate", $"{prevDateStr} 23:59:59");
                }
                else
                {
                    // Nếu chuỗi fromDate không parse được thì fallback
                    _logger.LogInformation("fromDate không hợp lệ!");
                }

                parameters.Add("@fromDate", $"{reqDto.fromDate} 00:00:00");
                parameters.Add("@toDate", $"{reqDto.toDate} 23:59:59");
                // Thêm danh sách branch
                if (reqDto.branch_ids != null && reqDto.branch_ids.Any())
                {
                    cteQuery = cteQuery
                        .Replace("/**branchFilter_t**/", "AND t.branch_id IN @BranchIds")
                        .Replace("/**branchFilter_o**/", "AND o.branch_id IN @BranchIds")
                        .Replace("/**branchFilter_bp**/", "AND bp.branch_id IN @BranchIds");
                    parameters.Add("@BranchIds", reqDto.branch_ids);
                }
                else
                {
                    cteQuery = cteQuery
                        .Replace("/**branchFilter_t**/", "")
                        .Replace("/**branchFilter_o**/", "")
                        .Replace("/**branchFilter_bp**/", "");
                }
                List<ReverseReportDebitResDto> reverseReportDebitRes;
                ReportDebitResDto reportDebitResDto;
                string sql = cteQuery + SelectDeTailQuery + ";" + cteQuery + SelectBalanceQuery;
                using (var multi = await _dbConnection.QueryMultipleAsync(sql, parameters))
                {
                    reverseReportDebitRes = (await multi.ReadAsync<ReverseReportDebitResDto>()).ToList();
                    reportDebitResDto = await multi.ReadSingleOrDefaultAsync<ReportDebitResDto>();
                }
                var dataWithIndex = reverseReportDebitRes.Select((item, index) =>
                {
                    item.stt = index + 1;
                    return item;
                });
                var result = new
                {
                    meta = new
                    {
                        metaResponse.status_code,
                        metaResponse.message,
                    },
                    request = reqDto,
                    summary = reportDebitResDto,
                    data = dataWithIndex
                };
                return System.Text.Json.JsonSerializer.Serialize(result);
            }
            catch (Exception ex)
            {
                // Gán giá trị cho metaResponse
                metaResponse.status_code = 1;
                metaResponse.message = $"Lỗi catch: {ex.Message} | StackTrace: {ex.StackTrace}";
                _logger.LogError($"Lỗi catch: {ex}");

                var errorResult = new
                {
                    meta = metaResponse,
                    request = reqDto,
                    data = new List<object>()
                };

                return System.Text.Json.JsonSerializer.Serialize(errorResult);
            }
            throw new NotImplementedException();
        }
    }

}
