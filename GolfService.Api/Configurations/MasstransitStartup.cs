using System.Net.Mime;
using GolfService.Api.EventBusConsumer;
using GolfService.Application.Consumer;
using GolfService.Application.Helpers.RabbitMq;
using GolfService.Share.MessageContract;
using MassTransit;

namespace GolfService.Api.Configurations
{
    public static class MasstransitStartup
    {
        public static IServiceCollection AddMassTransitConfig(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddSingleton<RabbitMqPublisher>();
            services.AddMassTransit(x =>
            {
                // Register consumers for each message-query pair
                x.AddConsumers(typeof(ExportReportConsumer).Assembly);
                x.AddConsumers(typeof(ExportTotalRevenueConsumer).Assembly);

                x.UsingRabbitMq((context, cfg) =>
                {
                    var rabbitMqConfig = configuration.GetSection("RabbitMq");
                    cfg.Host(new Uri($"rabbitmq://{rabbitMqConfig["Host"]}:{rabbitMqConfig["Port"]}/{rabbitMqConfig["Vhost"]}"), h =>
                    {
                        h.Username(rabbitMqConfig["Login"] ?? "nextcrm");
                        h.Password(rabbitMqConfig["Password"] ?? "123456aa");
                    });

                    // Use RawJsonSerializer instead of the default System.Text.Json serializer
                    cfg.UseRawJsonSerializer();

                    // Configure messages to use the same exchange
                    ConfigureMessageExchanges(cfg);
                    ConfigureFaceMessageExchanges(cfg);

                    // Configure publish to use direct serialization
                    cfg.ConfigurePublish(p => p.UseExecute(context =>
                    {
                        // Mark as raw JSON to bypass MassTransit envelope
                        context.ContentType = new ContentType("application/json");
                    }));
                    cfg.ReceiveEndpoint("export_report_excel_template_worker", e =>
                    {
                        e.ConfigureConsumer<ExportReportConsumer>(context);
                    });
                    // 🔹 Tạo queue và gán consumer vào
                    cfg.ReceiveEndpoint("export_excel_template_worker_flexcel", e =>
                    {
                        e.ConfigureConsumer<ExportTotalRevenueConsumer>(context);
                    });
                });
            });

            return services;
        }

        // Helper method to configure message exchanges to avoid repetitive code
        private static void ConfigureMessageExchanges(IRabbitMqBusFactoryConfigurator cfg)
        {
            ConfigureMessage<ExportExcelReportServiceMessage>(cfg);
            ConfigureMessage<ReportRevenueHLVByCashFlowMessage>(cfg);
            ConfigureMessage<ReportRevenueHLVByCashFlowReverseMessage>(cfg);
            ConfigureMessage<ReportRevenueFromHlvBySbddMessage>(cfg);
            ConfigureMessage<ReportRevenueFromHlvBySbddReverseMessage>(cfg);
            ConfigureMessage<ReportSvCustomerOddMessage>(cfg);
            ConfigureMessage<ReportSvCustomerOddReverseMessage>(cfg);
            ConfigureMessage<ReportProportionNewRenewMessage>(cfg);
            ConfigureMessage<ReportProportionNewRenewReverseMessage>(cfg);
            ConfigureMessage<ReportProgramPromotionMessage>(cfg);
            ConfigureMessage<ReportCustomerComebackMessage>(cfg);
            ConfigureMessage<ReportAnalyzePeakHourRetailMessage>(cfg);
            ConfigureMessage<ReportMeasurComboVsSingleServiceMessage>(cfg);
            ConfigureMessage<ReportRetailBehaviorMessage>(cfg);
            ConfigureMessage<ReportNumberPrdSvThisyearLastyearMessage>(cfg);
            ConfigureMessage<ReportNumberMemberBuyCourseMessage>(cfg);
            ConfigureMessage<ReportSegmentMemberByValueMessage>(cfg);
            ConfigureMessage<ReportEfficienLessonEachHlvMessage>(cfg);
            ConfigureMessage<ReportTypeMemberAndSeniorMemberMessage>(cfg);
            ConfigureMessage<KpiReportMessage>(cfg);
        }

        private static void ConfigureMessage<T>(IRabbitMqBusFactoryConfigurator cfg) where T : class
        {
            cfg.Message<T>(m => m.SetEntityName("export_excel_template_worker"));
            cfg.Publish<T>(p => p.ExchangeType = "fanout");
        }

        private static void ConfigureFaceMessageExchanges(IRabbitMqBusFactoryConfigurator cfg)
        {
            ConfigureFaceMessage<FaceIdDevicePayloadMessage>(cfg);
            ConfigureFaceMessage<DeviceOpenDoorMessage>(cfg);
            ConfigureFaceMessage<DeviceDeletePersonMessage>(cfg);
            ConfigureFaceMessage<DeviceEditPersonMessage>(cfg);
            ConfigureFaceMessage<DeviceAddAccessStrategyMessage>(cfg);
        }

        private static void ConfigureFaceMessage<T>(IRabbitMqBusFactoryConfigurator cfg) where T : class
        {
            cfg.Message<T>(m => m.SetEntityName("face_exchange"));
            cfg.Publish<T>(p => p.ExchangeType = "direct");
        }
    }
}
