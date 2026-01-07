using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using GolfService.Application.Common.Dtos;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Application.Helpers.RabbitMq;
using GolfService.Application.Reports.ReportTotalRevenue;
using MassTransit;
using MassTransit.SqlTransport.Topology;
using MediatR;
using Microsoft.Extensions.Logging;

namespace GolfService.Application.Consumer;
public class ExportTotalRevenueConsumer : IConsumer<ExportReportTotalRevenueQuery>
{
    private readonly IReportTotalRevenueRepositories _reportTotalRevenueRepositories;
    private readonly ILogger<ExportTotalRevenueConsumer> _logger;
    private readonly RabbitMqPublisher _publisher;
    public ExportTotalRevenueConsumer ( ILogger<ExportTotalRevenueConsumer > logger , IReportTotalRevenueRepositories reportTotalRevenueRepositories, RabbitMqPublisher publisher)
    {
        _publisher = publisher;
        _logger = logger;
        _reportTotalRevenueRepositories = reportTotalRevenueRepositories;
    }
    public async Task Consume(ConsumeContext<ExportReportTotalRevenueQuery> context)
    {
        try
        {
            var dto = context.Message;
            var result = await _reportTotalRevenueRepositories.ExportTotalRevenueReportAsync(dto.TotalRevenueFilter, dto.topic);
            if (result != null)
            {
                _logger.LogInformation("Đã xử lý thành công queue:", result.ToString());
                await _publisher.PublishToTopicAsync(result.Base64Content, result.Topic);
                _logger.LogInformation("Đã gửi lên exchange");
            }
            else
            {
                _logger.LogInformation("Có lỗi đã xảy ra:", result.ToString());
            }
        }
        catch (Exception ex) 
        {
            _logger.LogInformation($"❌ Lỗi khi xử lý consumer: {ex.Message} | StackTrace: {ex.StackTrace}");
            throw;
        }
    }
}

