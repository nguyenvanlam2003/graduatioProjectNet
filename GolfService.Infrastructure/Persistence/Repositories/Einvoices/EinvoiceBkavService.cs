using System;
using System.Collections.Generic;
using System.Data;
using System.Dynamic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Dapper;
using GolfService.Application.Common.Interfaces.EInvoices;
using GolfService.Infrastructure.Dtos.Bkav;
using GolfService.Infrastructure.Helper.Common;
using GolfService.Infrastructure.Helper.Einvoices;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace GolfService.Infrastructure.Persistence.Repositories.Einvoices;
public class EinvoiceBkavService : IEinvoiceBkav
{
    private readonly HttpClient _httpClient;

    private readonly IDbConnection _dbConnection;
    private readonly string _urlBkav;
    private readonly ILogger<EinvoiceBkavService> _logger;

    public EinvoiceBkavService(IDbConnection dbConnection, HttpClient httpClient, IConfiguration config, ILogger<EinvoiceBkavService> logger)
    {
        _dbConnection = dbConnection;
        _httpClient = httpClient;
        _urlBkav = config["BkavApi:Url"];
        _logger = logger;
    }
    public async Task<string> ExportEinvoiceBkav(EinvoiceBkavDto einvoiceBkavDto, CancellationToken cancellationToken)
    {
        try
        {
            string message = "Success";
            int statusCode = 0;
            // Lấy hóa đơn đủ điều kiện xuất điện tử
            var roundResDto = await new RoundHepler().GetRoundAsync(einvoiceBkavDto.tenant_id, _dbConnection);
            var statusTransaction = await TransactionCheckerHelper.CheckStatusTransactionAsync(_dbConnection, einvoiceBkavDto.TypeId, einvoiceBkavDto.TypeName, roundResDto);
            // lấy dữ liệu hóa đơn
            if (statusTransaction.ReadyToExportIds.Count() != 0)
            {
                var getInvoiveData = await GetInvoiceDataBkavHelper.GetInvoiceDataAsync(statusTransaction.ReadyToExportIds, einvoiceBkavDto.TypeName, einvoiceBkavDto.tenant_id, _dbConnection);


                var commandObject = getInvoiveData
                     .GroupBy(d => new
                     {
                         RefID = d.RefID,
                         InvoiceDate = d.InvDate,
                         BuyerName = d.BuyerFullName,
                         BuyerPhoneNumber = d.BuyerPhoneNumber,
                         BuyerAddress = d.BuyerAddress,
                         BuyerEmail = d.BuyerEmail,
                         BillCode = d.BillCode
                     })
                     .Select(g => new
                     {
                         Invoice = new
                         {
                             InvoiceTypeID = 1,//einvoiceBkavDto.TypeName == "sell_order" ? 1 : 1,
                             InvoiceDate = DateTime.Now.ToString("yyyy-MM-dd"),
                             BuyerName = g.Key.BuyerName?.ToString() ?? "",
                             BuyerTaxCode = "",
                             BuyerUnitName = "",
                             BuyerAddress = g.Key.BuyerAddress?.ToString() ?? "",
                             BuyerBankAccount = "",
                             PayMethodID = 3,
                             ReceiveTypeID = 3,
                             ReceiverEmail = g.Key.BuyerEmail?.ToString() ?? "",
                             ReceiverMobile = g.Key.BuyerPhoneNumber?.ToString() ?? "",
                             ReceiverAddress = g.Key.BuyerAddress?.ToString() ?? "",
                             ReceiverName = g.Key.BuyerName?.ToString() ?? "",
                             Note = "",
                             BillCode = g.Key.BillCode?.ToString() ?? "",
                             CurrencyID = "VND",
                             ExchangeRate = 1,
                             InvoiceForm = einvoiceBkavDto.BkavConfig.InvoiceForm,
                             InvoiceSerial = einvoiceBkavDto.BkavConfig.InvoiceSerial,
                             InvoiceNo = 0,
                             CCCD = ""
                         },
                         ListInvoiceDetailsWS = g.Select(d =>
                         {
                             var taxInfo = TaxRateHandle.GetTaxRateName(d.VATRateName); // Gọi 1 lần

                             return new
                             {
                                 ItemTypeID = 0,
                                 ItemCode = d.ItemCode ?? "",
                                 ItemName = d.ItemName ?? "",
                                 UnitName = einvoiceBkavDto.TypeName == "sell_order" ? d.UnitName ?? "" : "gói",
                                 Qty = einvoiceBkavDto.TypeName == "sell_order" ? Math.Round(d.Quantity, (int)roundResDto.quality_round_of_number, MidpointRounding.AwayFromZero) : 1,
                                 Price = d.UnitPrice,
                                 Amount = Math.Round(d.AmountOC, (int)roundResDto.price_round_of_number, MidpointRounding.AwayFromZero),
                                 TaxRateID = taxInfo.TaxRateID,
                                 TaxRate = taxInfo.TaxRate,
                                 TaxAmount = Math.Round(d.VATAmountOC, (int)roundResDto.price_round_of_number, MidpointRounding.AwayFromZero),
                                 DiscountAmount = Math.Round(d.DiscountAmountOC, (int)roundResDto.price_round_of_number, MidpointRounding.AwayFromZero),
                                 isDiscount = false
                             };
                         }).ToList(),
                         ListInvoiceAttachFileWS = new List<object>(), // Nếu có file thì thay thế
                         PartnerInvoiceID = g.Key.RefID,
                         PartnerInvoiceStringID = g.Key.BillCode
                     }).ToList();

                // tạo đối tượng gửi lên bkav
                var datacommandObject = new
                {
                    CmdType = 111,
                    CommandObject = commandObject
                };
                // chuyển đối tượng thành chuỗi json
                string commandObjectString = JsonSerializer.Serialize(datacommandObject);
                // Mã hóa dữ liệu
                string encryptedcommandObject = EncryptionAseBkav.Encrypt(commandObjectString, einvoiceBkavDto.BkavConfig.PartnerToken);

                var EinvoiceData = new
                {
                    partnerGUID = einvoiceBkavDto.BkavConfig.PartnerGUID,
                    CommandData = encryptedcommandObject,

                };

                var EinvoiceDataRequest = new StringContent(JsonSerializer.Serialize(EinvoiceData), Encoding.UTF8, "application/json");
                // gửi dữ liệu lên Bkav
                _logger.LogInformation(
                        "BKAV REQUEST => Url: {url}, PartnerGUID: {partner_guid}, Payload: {payload}",
                        _urlBkav,
                        einvoiceBkavDto.BkavConfig.PartnerGUID,
                        commandObjectString
                    );
                var response = await _httpClient.PostAsync(_urlBkav, EinvoiceDataRequest, cancellationToken);

                // Đọc nội dung response dưới dạng chuỗi
                string responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

                _logger.LogInformation(
                "BKAV RESPONSE => StatusCode: {status}, Raw: {response}",
                response.StatusCode,
                responseContent
                );
                // Phân tích chuỗi JSON để lấy giá trị "d"
                using var jsonDoc = JsonDocument.Parse(responseContent);
                string encryptedData = jsonDoc.RootElement.GetProperty("d").GetString();
                // Giải mã dữ liệu
                string decryptedData = DecryptionAseBkav.Decrypt(encryptedData, einvoiceBkavDto.BkavConfig.PartnerToken);

                // Deserialize lần đầu để lấy ra chuỗi Object
                var root = JsonSerializer.Deserialize<JsonElement>(decryptedData);
                _logger.LogInformation(
                            "BKAV ROOT JSON => {root_json}",
                            root.GetRawText()
                        );
                string objectString = root.GetProperty("Object").GetString();
                _logger.LogInformation(
                        "BKAV objectString JSON => {objectString}",
                        objectString
                    );
                // Deserialize lần 2 để lấy danh sách các invoice
                var invoiceArray = JsonSerializer.Deserialize<JsonElement>(objectString);
                var invoiceGUIDtList = new List<object>();
                var invoiceExportSuccessful = new List<int>();
                var invoiceExportFail = new List<int>();
                // lấy danh sách hóa đơn trả về từ bkav đủ điểu kiện để ký điện tử 
                var errorMessages = new List<string>();
                foreach (var invoice in invoiceArray.EnumerateArray())
                {
                    dynamic obj = new ExpandoObject();
                    obj.PartnerInvoiceID = invoice.GetProperty("PartnerInvoiceID").GetInt32();
                    obj.InvoiceGUID = invoice.GetProperty("InvoiceGUID").GetString();
                    obj.MessLog = invoice.GetProperty("MessLog").GetString();
                    // lấy hóa đơn upload không thành công 
                    if (obj.InvoiceGUID == "00000000-0000-0000-0000-000000000000")
                    {
                        statusCode = 1;
                        errorMessages.Add($"{obj.PartnerInvoiceID} => {obj.MessLog}");
                        invoiceExportFail.Add(obj.PartnerInvoiceID);
                    }
                    else
                    {
                        // hóa đơn thành công
                        invoiceGUIDtList.Add(new { InvoiceGUID = obj.InvoiceGUID });
                        invoiceExportSuccessful.Add(obj.PartnerInvoiceID);
                    }
                }
                // Bắt đầu giao dịch
                if (_dbConnection.State != ConnectionState.Open)
                {
                    _dbConnection.Open();
                }

                using (var transaction = _dbConnection.BeginTransaction())
                {
                    try
                    {
                        if (invoiceExportSuccessful != null)
                        {
                            // lưu vào hóa đơn điện tử thành công
                            await _dbConnection.ExecuteAsync(
                               @"INSERT INTO electronic_invoice (type_id, type_name, provider, tenant_id)
                                   VALUES (@TypeId, @TypeName, @Provider, @TenantId);",
                                   invoiceExportSuccessful.Select(id => new
                                   {
                                       TypeId = id,
                                       einvoiceBkavDto.TypeName,
                                       einvoiceBkavDto.Provider,
                                       TenantId = einvoiceBkavDto.tenant_id
                                   }), transaction
                              );

                            if (einvoiceBkavDto.TypeName == "sell_order")
                            {
                                string updateTransaction = @"UPDATE transactions SET 
                                                             service_custom_field_1 = @TransactionID, is_export_vat = 1, updated_at = NOW() WHERE id = @transaction_id";
                                await _dbConnection.ExecuteAsync(updateTransaction, invoiceExportSuccessful.Zip(invoiceGUIDtList, (id, guidObj) => new
                                {
                                    transaction_id = id,
                                    TransactionID = (string)((dynamic)guidObj).InvoiceGUID  // ép kiểu động để lấy InvoiceGUID
                                }), transaction);
                            }
                            string createLog = @"INSERT INTO integaration_invoice_history ( created_at, updated_at, tenant_id, status_code, config, post_data, transaction_id, gym_id) 
                                                    VALUES ( NOW(), NOW(), @TenantId, @StatusCode, @Config, @PostData, @TransactionId, @GymId);";

                            // chuẩn bị data log
                            var logData = invoiceExportSuccessful.Select(id => new
                            {
                                TenantId = einvoiceBkavDto.tenant_id,
                                StatusCode = 0,
                                Config = JsonSerializer.Serialize(einvoiceBkavDto.BkavConfig.PartnerGUID),
                                PostData = commandObjectString,
                                TransactionId = einvoiceBkavDto.TypeName == "sell_order" ? (int?)id : null,
                                GymId = einvoiceBkavDto.TypeName == "gym_order" ? (int?)id : null
                            });

                            await _dbConnection.ExecuteAsync(createLog, logData, transaction);
                        }
                        if (invoiceExportFail != null)
                        {
                            string createLog = @"INSERT INTO integaration_invoice_history ( created_at, updated_at, tenant_id, status_code, config, post_data, transaction_id, gym_id, error_message) 
                                                    VALUES ( NOW(), NOW(), @TenantId, @StatusCode, @Config, @PostData, @TransactionId, @GymId,@ErrorMessage);";

                            var logData = invoiceExportFail.Zip(errorMessages, (id, msg) => new
                            {
                                TenantId = einvoiceBkavDto.tenant_id,
                                StatusCode = 1,
                                Config = JsonSerializer.Serialize(einvoiceBkavDto.BkavConfig.PartnerGUID),
                                PostData = commandObjectString,
                                TransactionId = einvoiceBkavDto.TypeName == "sell_order" ? (int?)id : null,
                                GymId = einvoiceBkavDto.TypeName == "gym_order" ? (int?)id : null,
                                ErrorMessage = msg
                            });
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
                        _logger.LogError(
                              "BKAV INTEGRATION ERROR Message: {message}\nStackTrace: {stacktrace}",
                              ex.Message,
                              ex.StackTrace
                          );
                        return JsonSerializer.Serialize(new
                        {
                            meta = new
                            {
                                status_code = 1,
                                message = "Lỗi khi thực hiện giao dịch: " + ex.Message
                            },
                            data = new List<object>()
                        });
                    }
                }

                var result = new
                {
                    meta = new
                    {
                        status_code = statusCode,
                        message = errorMessages.Count > 0 ? string.Join(" | ", errorMessages) : message,
                        invoice_ready_for_export = statusTransaction.ReadyToExportIds,
                        invoice_invalid = statusTransaction.InvalidIds,
                        invoice_exported = statusTransaction.ExportedIds,
                        invoice_export_successful = invoiceExportSuccessful
                    },
                    data = commandObject.Where(g => invoiceExportSuccessful.Contains(Convert.ToInt32(g.PartnerInvoiceID)))
                };


                return JsonSerializer.Serialize(result);
            }
            else
            {
                statusCode = 1;
                if (statusTransaction.InvalidIds.Count() != 0)
                {
                    List<string> code = (await _dbConnection.QueryAsync<string>(
                        @"SELECT t.invoice_no FROM transactions t
                              WHERE t.id IN @TypeIds ",
                        new { TypeIds = statusTransaction.InvalidIds })).ToList();
                    message = "Vui lòng thanh toán đơn có mã: " + (code.Any() ? string.Join(", ", code) : "");
                }
                if (statusTransaction.ExportedIds.Count() != 0)
                {
                    List<string> code = (await _dbConnection.QueryAsync<string>(
                       @"SELECT t.invoice_no FROM transactions t
                             WHERE t.id IN @TypeIds ",
                       new { TypeIds = statusTransaction.ExportedIds })).ToList();
                    message = "Hóa đơn đã được xuất điện tử: " + (code.Any() ? string.Join(", ", code) : "");
                }
                else message = "Không có hóa đơn nào đủ điều kiện xuất điện tử";

            }
            //// tạo đối tượng ký HMS
            //var invoiceIdHMS = new
            //{
            //    CmdType = 206,
            //    CommandObject = invoiceGUIDtList
            //};

            //string invoiceIdHMSObjectString = JsonSerializer.Serialize(invoiceIdHMS);
            //string encryptedinvoiceIdHMS = EncryptionAseBkav.Encrypt(invoiceIdHMSObjectString, einvoiceBkavDto.PartnerToken);
            //var invoiceIdHMSData = new
            //{
            //    partnerGUID = einvoiceBkavDto.PartnerGUID,
            //    CommandData = encryptedinvoiceIdHMS,

            //};
            //var invoiceIdHMSRequest = new StringContent(JsonSerializer.Serialize(invoiceIdHMSData), Encoding.UTF8, "application/json");
            //// guiwr yêu cầu ký HMS
            //var responseHMS = await _httpClient.PostAsync(_urlBkav, invoiceIdHMSRequest, cancellationToken);

            //// Đọc nội dung response dưới dạng chuỗi
            //string responseContentHMS = await responseHMS.Content.ReadAsStringAsync(cancellationToken);

            //// Phân tích chuỗi JSON để lấy giá trị "d"
            //using var jsonDocHMS = JsonDocument.Parse(responseContentHMS);
            //string encryptedDataHMS = jsonDocHMS.RootElement.GetProperty("d").GetString();
            //// Giải mã dữ liệu ký HMS
            //string decryptedDataHMS = DecryptionAseBkav.Decrypt(encryptedDataHMS, einvoiceBkavDto.PartnerToken);

            //// lấy mã lỗi ký HMS
            //var rootHMS = JsonSerializer.Deserialize<JsonElement>(decryptedDataHMS);
            //int statusHMS = rootHMS.GetProperty("Status").GetInt32();
            //string messageHMS = rootHMS.GetProperty("Object").GetString();



            return JsonSerializer.Serialize(new
            {
                meta = new
                {
                    status_code = statusCode,
                    message = message,
                    invoice_ready_for_export = statusTransaction.ReadyToExportIds,
                    invoice_invalid = statusTransaction.InvalidIds,
                    invoice_exported = statusTransaction.ExportedIds,
                }
            });

        }
        catch (Exception ex)
        {
            _logger.LogError(
                              "BKAV INTEGRATION ERROR Message: {message}\nStackTrace: {stacktrace}",
                              ex.Message,
                              ex.StackTrace
                          );
            var errorResult = new
            {
                meta = new
                {
                    status_code = 1,
                    message = "Lỗi khi tích hợp hóa đơn điện tử với Bkav: " + ex.Message,
                },
            };

            return JsonSerializer.Serialize(errorResult);
        }
    }
}
