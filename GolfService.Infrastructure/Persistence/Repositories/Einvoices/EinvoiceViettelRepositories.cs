using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Dapper;
using GolfService.Application.Common.Dtos.EInvoices.Viettels;
using GolfService.Application.Common.Interfaces.EInvoices;
using GolfService.Infrastructure.Helper.Common;
using GolfService.Share.Heplers;
using GolfService.Share.SeeWork;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace GolfService.Infrastructure.Persistence.Repositories.Einvoices
{
    public class EinvoiceViettelRepositories : IEinvoiceViettelRepositories
    {
        private readonly IDbConnection _dbConnection;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly string _baseUrl;
        private readonly string _invoiceEndpoint;
        private readonly HttpClient _httpClient;
        private readonly ILogger<EinvoiceViettelRepositories> _logger;
        public EinvoiceViettelRepositories(IDbConnection dbConnection, ILogger<EinvoiceViettelRepositories> logger, IHttpContextAccessor httpContextAccessor, IConfiguration configuration, HttpClient httpClient)
        {
            _httpContextAccessor = httpContextAccessor;
            _dbConnection = dbConnection;
            _baseUrl = configuration["ViettelApi:BaseUrl"];
            _invoiceEndpoint = configuration["ViettelApi:InvoiceEndpoint"];
            _httpClient = httpClient;
            _logger = logger;
        }
        public async Task<string> ExportEinvoiceViettel(List<int> invoice_ids, string type_name, int tenant_id, CancellationToken cancellationToken)
        {
            MetaRespones metaResponse = new MetaRespones();
            try
            {
                // Lấy giá trị header
                var header = GetValueHeader.GetData(_httpContextAccessor.HttpContext.Request);
                // Kiểm tra xem header có null hay không
                if (string.IsNullOrEmpty(header.TenantId) || string.IsNullOrEmpty(header.UserId))
                {
                    bool isLocalhost = _httpContextAccessor.HttpContext.Request.Host.Host.Contains("localhost");
                    if (!isLocalhost)
                    {
                        metaResponse.status_code = 1;
                        metaResponse.message = string.IsNullOrEmpty(header.TenantId) == true ? "tenant_Id is required." : "" +
                                               string.IsNullOrEmpty(header.UserId) == true ? " user_Id is required." : "";

                        return JsonSerializer.Serialize(new
                        {

                            meta = metaResponse,
                            data = new List<object>()
                        });
                    }
                }
                else
                {
                    tenant_id = string.IsNullOrEmpty(header.TenantId) != true ? int.Parse(header.TenantId) : null;
                }
                if (type_name != "booking_pitch" && type_name != "gym_order")
                {

                    metaResponse.status_code = 1;
                    metaResponse.message = "type chỉ được phép truyền là booking_pitch hoặc gym_order";
                    return JsonSerializer.Serialize(new
                    {
                        meta = metaResponse,
                        data = new List<object>()
                    });
                }

                // lay thong tin lam tron
                var roundResDto = await new RoundHepler().GetRoundAsync(tenant_id, _dbConnection);
                string whereExportQuery = type_name == "booking_pitch" ? "where booking_pitch_id in @invoiceIds and status_code=0" : "where gym_id in @invoiceIds and status_code=0";
                string selectExportQuery = type_name == "booking_pitch" ? "booking_pitch_id" : "gym_id";
                // Kiểm tra những id đã xuất hóa đơn chưa

                var checkExport = await _dbConnection.QueryAsync<int>(@$"select {selectExportQuery} from integaration_invoice_history {whereExportQuery}", new { invoiceIds = invoice_ids });
                // Lọc ra những id chưa xuất
                List<int> notExportedId = invoice_ids.Except(checkExport).ToList();
                var exportedId = invoice_ids.Intersect(checkExport).ToList();
                // Thêm message nếu có id đã xuất
                string message = string.Empty;
                if (exportedId.Any())
                {
                    metaResponse.message = $"Các ID sau đã được xuất hóa đơn: {string.Join(", ", exportedId)}";
                }
                var configQuery = "SELECT * FROM app_settings WHERE `key`='config.e_invoice' and tenant_id=@tenant_id";
                string dataQuery = "";
                if (type_name == "booking_pitch")
                {
                    dataQuery = @"with payment as ( select tp.transaction_id, sum(tp.amount) as total_amount from transaction_payments tp where tp.tenant_id=@tenant_id  GROUP  by tp.transaction_id)
                                  select bp.id, bp.code as booking_code , bp.booking_type ,bp.member_id, CONCAT(m.first_name,' ', m.last_name) as member_name,
                                            m.code as member_code ,  m.address , c.tax_number , m.tel ,m.email ,
                                            COALESCE(bp.member_payment,0) + COALESCE(bp.deposit_amount, 0)  as member_paid_booking,
                                            case 
	                                            when bp.booking_type = 'event_booking' then bp.unit_price*bp.quantity_ticket 
	                                            else bp.total_amount 
                                            end as amount_booking, COALESCE(bp.discount,0) as booking_discount, bp.unit_price as unit_price_booking, bp.quantity_ticket, COALESCE(bp.final_total_amount,0) + COALESCE(bp.deposit_amount, 0) as final_total_amount_booking,
                                            COALESCE(bp.discount_type,'fixed') as discount_type_booking, bp.tax_id as booking_tax_id,(select tr.amount from tax_rates tr  where tr.id = bp.tax_id) as tax_rate_booking,COALESCE(bp.tax_amount,0) as booking_tax_amount,tsl.transaction_id ,
                                            tsl.product_id, pr.code as product_code,pr.name as product_name ,u.actual_name, tsl.unit_price, tsl.quantity, tsl.line_discount_type , tsl.line_discount_amount, tsl.tax_id,(select tr.amount from tax_rates tr  where tr.id = tsl.tax_id) as tax_rate, tsl.item_tax, p.total_amount  as member_paid_service,
                                            CONCAT(e.first_name,' ', e.last_name) as user_name, tn.name as tenant_name , b.address  as branch_address , b.tel as branch_tel ,t.final_total
                                            from booking_pitches bp 
                                            left join branches b  on b.id = bp.branch_id 
                                            left join transactions t on (t.refer_id = bp.id  and t.refer_type  = 'App\\Models\\Booking\\BookingPitch') or (t.id = bp.transaction_id )
                                            LEFT join transaction_sell_lines tsl  on tsl.transaction_id = t.id
                                            left join employees e on e.id = bp.employee_id
                                            left join members m on m.id = bp.member_id 
                                            left join payment p on t.id = p.transaction_id 
                                            left join tenants tn on tn.id = bp.tenant_id                                     
                                            LEFT  join customers c on m.id = c.subject_id  and c.subject_type  = 'App\\Models\\Member\\Member'     
                                            left join products pr on pr.id = tsl.product_id 
                                            left join units u on u.id = pr.unit_id
                                            where ((bp.parent_id  is null  and bp.member_id is not null )
                                            OR (bp.booking_type = 'event_booking' AND bp.parent_id IS NOT NULL and bp.member_id is not null))
                                            and bp.order_id is NULL and bp.tenant_id=@tenant_id and bp.id in @invoice_ids";
                }
                if (type_name == "gym_order")
                {
                    dataQuery = @"select o.id , o.order_code , t.name as order_name,  o.member_id,
                                concat(m.first_name, ' ', m.last_name ) as member_name, m.code as member_code , m.address , c.tax_number , m.tel ,m.email ,
                                ROUND(o.total_order_discount, @round_price) as total_order_discount,
                                (o.m_discount + ROUND(o.total_order_discount, @round_price)  *o.f_discount/100 ) *100/ ROUND(o.total_order_discount, @round_price)  as discount,
                         --       o.m_discount + o.total_order_discount *o.f_discount/100 as discount,
                                o.f_vat , o.m_vat, --  đã tính tiền thuế  
                                ROUND(o.total_order,  @round_price) as total_order, -- đã trừ chiết khấu và cộng thuế 
                               ROUND( o.order_payment,  @round_price) as order_payment, -- khách trả tiền  
                                o.nvsale_name , o.branch_id ,b.name as branch_name,b.tel as branch_tel, o.tenant_id,tn.name as tenant_name
                                from orders o  
                                left join members m on m.id = o.member_id 
                                LEFT join customers c on m.id = c.subject_id  and c.subject_type  = 'App\\Models\\Member\\Member'
                                left join tenants tn on tn.id = o.tenant_id 
                                left join branches b on b.id = o.branch_id 
                                left join tableprices t on t.id = o.table_price_id 
                                where o.tenant_id  =  @tenant_id  and o.id in @invoice_ids";


                }
                string sql = configQuery + ";" + dataQuery;
                //dang ky parameter

                var parameters = new DynamicParameters();
                parameters.Add("@tenant_id", tenant_id);
                parameters.Add("@invoice_ids", notExportedId);
                parameters.Add("@round_price", roundResDto.quality_round_of_number);

                dynamic rawConfig;
                List<dynamic> rawData;
                using (var multi = await _dbConnection.QueryMultipleAsync(sql, parameters))
                {
                    rawConfig = await multi.ReadFirstOrDefaultAsync();
                    rawData = (await multi.ReadAsync<dynamic>()).ToList();
                }


                if (rawConfig == null)
                {
                    metaResponse.status_code = 1;
                    metaResponse.message = "Chưa cấu hình hóa đơn điện tử.";
                    return JsonSerializer.Serialize(new
                    {
                        meta = metaResponse,
                        data = new List<object>()
                    });
                }






                string valueViettelJson = rawConfig.value;
                var doc = JsonDocument.Parse(valueViettelJson);
                var viettel = doc.RootElement.GetProperty("viettel");

                string taxCode = viettel.GetProperty("tax_code").GetString();
                string username = viettel.GetProperty("username").GetString();
                string password = viettel.GetProperty("password").GetString();
                string templateCode = viettel.GetProperty("template_code").GetString();
                string invoiceSeries = viettel.GetProperty("invoice_series").GetString();

                var results = new List<object>();

                foreach (var invoiceId in notExportedId)
                {


                    dynamic generalInvoiceInfo;
                    dynamic buyerInfo;
                    dynamic sellerInfo;
                    List<ItemInfoDto>? itemInfo;
                    if (type_name == "booking_pitch")
                    {

                        var groupedData = rawData
                   .GroupBy(r => new
                   {
                       r.id,
                       r.booking_code,
                       r.booking_type,
                       r.member_id,
                       r.member_code,
                       r.member_name,
                       r.address,
                       r.tax_number,
                       r.tel,
                       r.email,
                       r.member_paid_booking,
                       r.amount_booking,
                       r.booking_discount,
                       r.discount_type_booking,
                       r.booking_tax_id,
                       r.tax_rate_booking,
                       r.booking_tax_amount,
                       r.member_paid_service,
                       r.user_name,
                       r.unit_price_booking,      // thêm unit_price từ bp
                       r.quantity_ticket,
                       r.tenant_name,
                       r.branch_address,
                       r.branch_tel,
                       r.transaction_id,
                       r.final_total_amount_booking,
                       r.final_total
                   })
                   .Select(g => new
                   {
                       id = g.Key.id,
                       code = g.Key.booking_code,
                       booking_type = g.Key.booking_type,
                       member_id = g.Key.member_id,
                       member_code = g.Key.member_code,
                       member_name = g.Key.member_name,
                       address = g.Key.address,
                       tax_number = g.Key.tax_number,
                       tel = g.Key.tel,
                       email = g.Key.email,
                       member_paid_booking = g.Key.member_paid_booking,
                       final_total_amount_booking = g.Key.final_total_amount_booking,
                       amount_booking = g.Key.amount_booking,
                       booking_discount = g.Key.discount_type_booking == "fixed" ? g.Key.booking_discount * 100 / g.Key.amount_booking : g.Key.booking_discount,
                       discount_type_booking = g.Key.discount_type_booking,
                       booking_tax_id = g.Key.booking_tax_id,
                       tax_rate_booking = g.Key.tax_rate_booking,
                       unit_price_booking = g.Key.unit_price_booking, // thêm unit_price từ bp
                       booking_tax_amount = g.Key.booking_tax_amount,
                       member_paid_service = g.Key.member_paid_service,
                       user_name = g.Key.user_name,
                       tenant_name = g.Key.tenant_name,
                       branch_address = g.Key.branch_address,
                       branch_tel = g.Key.branch_tel,
                       transaction_id = g.Key.transaction_id,
                       final_total = g.Key.final_total,
                       services = g.Where(x => x.product_id != null).Select(x => new
                       {
                           product_code = x.product_code,
                           product_name = x.product_name,
                           actual_name = x.actual_name,
                           unit_price = x.unit_price,
                           quantity = x.quantity,
                           line_discount_type = x.line_discount_type,
                           line_discount_amount = x.line_discount_amount,
                           //  discount = x.line_discount_type == "fixed" ? x.line_discount_amount : x.unit_price * x.quantity * x.line_discount_amount / 100,
                           discount = x.line_discount_type == "fixed" ? x.line_discount_amount * 100 / (x.unit_price * x.quantity) : x.line_discount_amount,
                           tax_id = x.tax_id,
                           tax_rate = x.tax_rate,
                           item_tax = x.item_tax
                       })
                       .Concat(
                           g.Key.booking_type != "event_booking" || g.Key.booking_type == "event_booking"
                           ? new[] {
                                new {
                                    product_code = g.Key.booking_code,
                                    product_name = g.Key.booking_type == "event_booking"? "Vé vào sự kiện": "Dịch vụ thuê sân",
                                    actual_name =g.Key.booking_type == "event_booking"?"Vé": "Lượt",
                                    unit_price =g.Key.booking_type == "event_booking"? g.Key.unit_price_booking : g.Key.amount_booking,
                                    quantity =g.Key.booking_type == "event_booking" ? g.Key.quantity_ticket: 1,
                                    line_discount_type = g.Key.booking_discount,
                                    line_discount_amount = g.Key.discount_type_booking,
                                    //discount = g.Key.discount_type_booking == "fixed" ? g.Key.booking_discount : (g.Key.amount_booking * g.Key.booking_discount) / 100,
                                    discount = g.Key.discount_type_booking=="fixed"? g.Key.booking_discount *100 /g.Key.amount_booking: g.Key.booking_discount,
                                    tax_id = g.Key.booking_tax_id,
                                    tax_rate= g.Key.tax_rate_booking,
                                    item_tax = g.Key.booking_tax_amount
                                }
                           }
                           : Array.Empty<object>()  // ⚠️ chỗ này bạn nên đổi sang Array.Empty<anonymous type>
                       ).ToList()
                   }).ToList();

                        var item = groupedData.FirstOrDefault(g => g.id == invoiceId);

                        if (item == null) continue;

                        generalInvoiceInfo = new
                        {
                            transactionUuid = Guid.NewGuid().ToString(),
                            invoiceType = 1,
                            templateCode = templateCode,
                            invoiceSeries = invoiceSeries,
                            currencyCode = "VND",
                            adjustmentType = 1,
                            paymentStatus = item.member_paid_booking == item.final_total_amount_booking && item.member_paid_service == item.final_total ? true : false,
                            paymentType = "TM",
                            paymentTypeName = "TM",
                            cusGetInvoiceRight = true,
                            userNames = item.user_name
                        };
                        buyerInfo = new
                        {
                            buyerName = item.member_name,
                            buyerCode = item.member_code,
                            buyerLegalName = item.member_name,
                            buyerAddressLine = item.address,
                            buyerPhoneNumber = item.tel,
                            buyerEmail = item.email,
                            buyerTaxCode = item.tax_number
                        };
                        sellerInfo = new
                        {
                            sellerLegalName = item.tenant_name,
                            sellerAddressLine = item.branch_address,
                            sellerPhoneNumber = item.branch_tel,
                        };

                        itemInfo = ((IEnumerable<dynamic>)item.services)
                        .Select(s => new ItemInfoDto
                        {
                            itemCode = s.product_code,
                            itemName = s.product_name,
                            unitName = s.actual_name,
                            unitPrice = Math.Round((s.unit_price ?? 0),0),
                            quantity = Math.Round((decimal)(s.quantity ?? 0),0),
                            discount = Math.Round((decimal)(s.discount ?? 0),0),
                            itemTotalAmountWithoutTax = Math.Round((decimal)(s.unit_price ?? 0) * (decimal)(s.quantity ?? 0),0),
                            taxPercentage = s.tax_rate == null ? -2 : Math.Round((decimal)s.tax_rate,0),
                            taxAmount = Math.Round((decimal)(s.item_tax ?? 0),0),
                        }).ToList();
                    }
                    else
                    {
                        var item_gym = rawData.FirstOrDefault(g => g.id == invoiceId);
                        generalInvoiceInfo = new
                        {
                            transactionUuid = Guid.NewGuid().ToString(),
                            invoiceType = 1,
                            templateCode = templateCode,
                            invoiceSeries = invoiceSeries,
                            currencyCode = "VND",
                            adjustmentType = 1,
                            paymentStatus = item_gym.order_payment == item_gym.total_order ? true : false,
                            paymentType = "TM",
                            paymentTypeName = "TM",
                            cusGetInvoiceRight = true,
                            userNames = item_gym.nvsale_name
                        };
                        buyerInfo = new
                        {
                            buyerName = item_gym.member_name,
                            buyerCode = item_gym.member_code,
                            buyerLegalName = item_gym.member_name,
                            buyerAddressLine = item_gym.address,
                            buyerPhoneNumber = item_gym.tel,
                            buyerEmail = item_gym.email,
                            buyerTaxCode = item_gym.tax_number
                        };
                        sellerInfo = new
                        {
                            sellerLegalName = item_gym.tenant_name,
                            sellerAddressLine = item_gym.branch_address,
                            sellerPhoneNumber = item_gym.branch_tel,
                        };

                        itemInfo = new List<ItemInfoDto>
                        {
                            new ItemInfoDto
                            {
                                itemCode = item_gym.order_code,
                                itemName = item_gym.order_name,
                                unitName = "",
                                unitPrice = Math.Round((decimal)item_gym.total_order_discount,0),
                                quantity =(decimal)1,
                                discount = Math.Round((decimal)(item_gym.discount ?? 0),0),
                                itemTotalAmountWithoutTax = Math.Round((decimal)item_gym.total_order_discount,0),
                                taxPercentage = item_gym.f_vat == null ? -2 : Math.Round((decimal)item_gym.f_vat,0),
                                taxAmount = (decimal)(item_gym.m_vat ?? 0),
                            }
                        };
                    }




                    var payments = new[] { new { paymentMethodName = "TM/CK" } };

                    var metadata = new[]
                    {
                        new {
                            id = (int?)null,
                            invoiceTemplatePrototypeId = 2951,
                            keyTag = "cardNo",
                            valueType = "text",
                            keyLabel = "Mã thẻ",
                            isRequired = false,
                            isSeller = false
                        },
                        new {
                            id = (int?)null,
                            invoiceTemplatePrototypeId = 2951,
                            keyTag = "staff",
                            valueType = "text",
                            keyLabel = "NV",
                            isRequired = false,
                            isSeller = false
                        },
                        new {
                            id = (int?)null,
                            invoiceTemplatePrototypeId = 2951,
                            keyTag = "time",
                            valueType = "text",
                            keyLabel = "Giờ",
                            isRequired = false,
                            isSeller = false
                        }
                    };

                    var meterReading = Array.Empty<object>();

                    // === TÍNH TỔNG ===

                    var sumOfTotalLineAmountWithoutTax = Math.Round(itemInfo.Sum(x => x.unitPrice * x.quantity),0);
                    var totalAmountWithoutTax = Math.Round(itemInfo.Sum(x => x.itemTotalAmountWithoutTax),0);
                    var totalTaxAmount = Math.Round(itemInfo.Sum(x => x.taxAmount), 0);
                    var discountAmount = Math.Round(itemInfo.Sum(x => x.discount), 0);
                    var totalAmountWithTax =Math.Round( itemInfo.Sum(x => x.itemTotalAmountWithoutTax + x.taxAmount - x.discount),0);

                    var summarizeInfo = new
                    {
                        sumOfTotalLineAmountWithoutTax,
                        totalAmountWithoutTax,
                        totalTaxAmount,
                        totalAmountWithTax,
                        totalAmountWithTaxInWords = MoneyToWordsConverter.ConvertToVietnameseWords(totalAmountWithTax, "đồng", "xu"),
                        discountAmount,
                        taxPercentage = itemInfo.FirstOrDefault()?.taxPercentage ?? 0
                    };

                    var taxBreakdowns = itemInfo
                        .GroupBy(i => i.taxPercentage)
                        .Select(g => new
                        {
                            taxPercentage = g.Key,
                            taxableAmount =Math.Round( g.Sum(x => (x.itemTotalAmountWithoutTax - x.discount)),0),
                            taxAmount = Math.Round(g.Sum(x => x.taxAmount),0)
                        })
                        .ToList();

                    var post_data = new
                    {
                        generalInvoiceInfo,
                        buyerInfo,
                        sellerInfo,
                        payments,
                        itemInfo,
                        metadata,
                        meterReading,
                        summarizeInfo,
                        taxBreakdowns
                    };

                    //var postDataList = new List<object>
                    //{
                    //    post_data.generalInvoiceInfo,
                    //    post_data.buyerInfo,
                    //    post_data.sellerInfo,
                    //    post_data.payments,
                    //    post_data.itemInfo,
                    //    post_data.metadata,
                    //    post_data.meterReading,
                    //    post_data.summarizeInfo,
                    //    post_data.taxBreakdowns
                    //};

                    // gửi dữ liệu lên viettel
                    // Tạo token BasicAuth
                    var token = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{username}:{password}"));

                    // Tạo request URL
                    var requestUrl = $"{_baseUrl}{_invoiceEndpoint}{taxCode}";

                    // Serialize postData sang JSON
                    var jsonContent = JsonSerializer.Serialize(post_data, new JsonSerializerOptions
                    {
                        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                        WriteIndented = false
                    });
                    var request = new HttpRequestMessage(HttpMethod.Post, requestUrl);
                    request.Headers.Add("Accept", "application/json");
                    request.Headers.Add("Authorization", $"Basic {token}");
                    request.Content = new StringContent(jsonContent, Encoding.UTF8, "application/json");

                    // Gửi request
                    var response = await _httpClient.SendAsync(request);


                    // Parse kết quả trả về
                    var responseBody = await response.Content.ReadAsStringAsync();
                    var responseData = JsonSerializer.Deserialize<JsonElement>(responseBody);

                    // Bắt đầu giao dịch
                    if (_dbConnection.State != ConnectionState.Open)
                    {
                        _dbConnection.Open();
                    }

                    using (var transaction = _dbConnection.BeginTransaction())
                    {
                        try
                        {
                            if (responseData.TryGetProperty("result", out JsonElement result))
                            {
                                // ✅ Thực hiện logic khi không có lỗi
                                var invoiceNo = result.GetProperty("invoiceNo").GetString();
                                var transactionId = result.GetProperty("transactionID").GetString();
                                var reservationCode = result.GetProperty("reservationCode").GetString();
                                var codeOfTax = result.GetProperty("codeOfTax").GetString();
                                var supplierTaxCode = result.GetProperty("supplierTaxCode").GetString();



                                string createLog = @"INSERT INTO integaration_invoice_history (supplier_tax_code, invoice_no, reservation_code, code_of_tax, created_at, updated_at, tenant_id, status_code, config, post_data, booking_pitch_id, gym_id) 
                                                    VALUES (@SupplierTaxCode, @InvoiceNo, @ReservationCode, @CodeOfTax, NOW(), NOW(), @TenantId, @StatusCode, @Config, @PostData, @BookingPitchId, @GymId);";

                                await _dbConnection.ExecuteAsync(createLog, new
                                {
                                    SupplierTaxCode = supplierTaxCode,
                                    InvoiceNo = invoiceNo,
                                    ReservationCode = reservationCode,
                                    CodeOfTax = codeOfTax,
                                    TenantId = tenant_id,
                                    StatusCode = 0,
                                    Config = viettel.GetRawText(),
                                    PostData = JsonSerializer.Serialize(post_data),
                                    BookingPitchId = type_name == "booking_pitch" ? (int?)invoiceId : null,
                                    GymId = type_name == "gym_order" ? (int?)invoiceId : null
                                }, transaction);
                                if (type_name == "booking_pitch")
                                {
                                    string updateTransaction = @"UPDATE transactions SET 
                                                             service_custom_field_1 = @TransactionID, is_export_vat = 1, updated_at = NOW() WHERE id = @transaction_id";

                                    string updateBooking = @"UPDATE booking_pitches SET is_export = 1 WHERE id = @id";

                                    await _dbConnection.ExecuteAsync(updateBooking, new
                                    {
                                        id = (int?)invoiceId
                                    }, transaction);

                                    await _dbConnection.ExecuteAsync(updateTransaction, new
                                    {
                                        TransactionID = transactionId,
                                        transaction_id = (int?)invoiceId
                                    }, transaction);
                                }


                            }
                            else if (responseData.TryGetProperty("code", out JsonElement codeEl))
                            {
                                var errorMessage = responseData.GetProperty("message").GetString();
                                var errorData = responseData.GetProperty("data").GetString();
                                metaResponse.status_code = 1;// responseData.GetProperty("code").GetInt32() ;
                                metaResponse.message = errorMessage + " " + message;
                                string createLog = @"INSERT INTO integaration_invoice_history ( created_at, updated_at, tenant_id, status_code, config, post_data, booking_pitch_id, gym_id) 
                                                    VALUES ( NOW(), NOW(), @TenantId, @StatusCode, @Config, @PostData, @BookingPitchId, @GymId);";

                                await _dbConnection.ExecuteAsync(createLog, new
                                {
                                    TenantId = tenant_id,
                                    StatusCode = 1,
                                    Config = viettel.GetRawText(),
                                    PostData = JsonSerializer.Serialize(post_data),
                                    BookingPitchId = type_name == "booking_pitch" ? (int?)invoiceId : null,
                                    GymId = type_name == "gym_order" ? (int?)invoiceId : null
                                }, transaction);
                            }

                            // Commit giao dịch nếu mọi thứ thành công
                            transaction.Commit();
                            _dbConnection.Close();

                        }
                        catch (Exception ex)
                        {
                            // Rollback giao dịch nếu có lỗi
                            transaction.Rollback();
                            _dbConnection.Close();
                            metaResponse.status_code = 1;
                            metaResponse.message = $"Lỗi khi thực hiện giao dịch: {ex.Message} | StackTrace: {ex.StackTrace}";
                            _logger.LogError($"Lỗi catch: {ex}");
                            return JsonSerializer.Serialize(new
                            {
                                meta = metaResponse,
                                data = new List<object>()
                            });
                        }

                        // Thêm vào list kết quả
                        results.Add(new
                        {
                            invoiceId,
                            post_data,
                            responseData
                        });

                        //return JsonSerializer.Serialize(post_data);
                    }

                }

                return JsonSerializer.Serialize(new
                {
                    meta = metaResponse,
                    data = results
                });
            }
            catch (Exception ex)
            {
                metaResponse.status_code = 1;
                metaResponse.message = $"Lỗi catch: {ex.Message} | StackTrace: {ex.StackTrace}";
                _logger.LogError($"Lỗi catch: {ex}");
                var errorResult = new
                {
                    meta = metaResponse
                };

                return JsonSerializer.Serialize(errorResult);
            }
            throw new NotImplementedException();
        }
    }
}
