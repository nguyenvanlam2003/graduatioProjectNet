using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GolfService.Application.Common.Dtos;
using GolfService.Application.Reports.ReportTotalRevenue;
using MassTransit;
using Microsoft.Extensions.Logging;

namespace GolfService.Application.Consumer;


public class UploadExcelConsumer : IConsumer<UploadExcelMessage>
{

    // 🔹 Consumer nhận message từ RabbitMQ
    private readonly ILogger<UploadExcelConsumer> _logger;

    public UploadExcelConsumer(ILogger<UploadExcelConsumer> logger)
    {
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<UploadExcelMessage> context)
    {
        try
        {
            var message = context.Message;

            _logger.LogInformation("📥 Nhận message từ topic: {Topic}, file: {FileName}",
                message.Topic, message.FileName);

        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Lỗi khi xử lý UploadExcelMessage");
        }
    }
}

