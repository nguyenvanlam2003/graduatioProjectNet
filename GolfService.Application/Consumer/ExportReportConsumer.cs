using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using GolfService.Application.Common.Dtos.Reports.ReportDebits.Requests;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Application.Helpers.RabbitMq;
using GolfService.Share.SeeWork;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace GolfService.Application.Consumer;
public class ExportReportConsumer : IConsumer<RequestReportMessageQueue>
{
    private readonly ILogger<ExportReportConsumer> _logger;
    private readonly RabbitMqPublisher _publisher;
    private readonly IReportDebitRepository _reportDebitRepository;
    public ExportReportConsumer(ILogger<ExportReportConsumer> logger, RabbitMqPublisher publisher, IReportDebitRepository reportDebitRepository)
    {
        _logger = logger;
        _publisher = publisher;
        _reportDebitRepository = reportDebitRepository;
    }

    public async Task Consume(ConsumeContext<RequestReportMessageQueue> context)
    {
        try
        {
            var dto = context.Message;
            _logger.LogInformation("📩 Nhận được message từ queue: {ReportType}", dto.report_type);
            switch (dto.report_type)
            {
                case "debit_report":
                    // Ép kiểu param sang đúng DTO
                    var json = JsonSerializer.Serialize(dto.param);
                    var filter = JsonSerializer.Deserialize<ReportDebitFilterDto>(json);

                    // Gọi repository xử lý logic báo cáo
                    var result = await _reportDebitRepository.ExportReportDebitAsync(filter, dto.topic);
                    // Publish kết quả (ví dụ gửi lên exchange)
                    await _publisher.PublishToTopicAsync(result.Base64Content, dto.topic);

                    _logger.LogInformation("✅ Đã xử lý và gửi thành công report: {Topic}", dto.topic);
                    break;
                case "reverse_debit_report":
                    // Ép kiểu param sang đúng DTO
                    var jsonReverseDebit = JsonSerializer.Serialize(dto.param);
                    var filterReverseDebit = JsonSerializer.Deserialize<ReverseReportDebitFilterDto>(jsonReverseDebit);

                    // Gọi repository xử lý logic báo cáo
                    var resultReverseDebit = await _reportDebitRepository.ExportReverseReportDebitAsync(filterReverseDebit, dto.topic);
                    // Publish kết quả (ví dụ gửi lên exchange)
                    await _publisher.PublishToTopicAsync(resultReverseDebit.Base64Content, dto.topic);

                    _logger.LogInformation("✅ Đã xử lý và gửi thành công report: {Topic}", dto.topic);
                    break;
                default:
                    _logger.LogWarning("⚠️ Không nhận diện được loại report: {Type}", dto.report_type);
                    break;
            }
        }
        catch (Exception ex)
        {
            _logger.LogInformation($"❌ Lỗi khi xử lý consumer: {ex.Message} | StackTrace: {ex.StackTrace}");
            throw;
        }
        throw new NotImplementedException();
    }
}

