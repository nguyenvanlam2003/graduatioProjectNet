using System.Net.Mime;
using GolfService.Api.EventBusConsumer;
using GolfService.Application.Kpi.Queries;
using GolfService.Application.Reports.RatioNewRenew.Queries;
using GolfService.Application.Reports.RenenueService.Queries;
using GolfService.Application.Reports.ReportAnalyzePeakHourRetail.Queries;
using GolfService.Application.Reports.ReportCustomerComeback.Queries;
using GolfService.Application.Reports.ReportEfficiencyLessonEachHlv.Queries;
using GolfService.Application.Reports.ReportMeasurComboVsSingleService.Queries;
using GolfService.Application.Reports.ReportNumberMemberBuyCourse;
using GolfService.Application.Reports.ReportNumberPrdSvcThisYearLastyear.Queries;
using GolfService.Application.Reports.ReportProgramPromotion;
using GolfService.Application.Reports.ReportRetailBehavior;
using GolfService.Application.Reports.ReportRevenueFromHlvBySbdd;
using GolfService.Application.Reports.ReportRevenueHlv.Queries;
using GolfService.Application.Reports.ReportSegmentMemberByValue.Queries;
using GolfService.Application.Reports.ReportServiceCustomerOdd.Queries;
using GolfService.Application.Reports.ReportTypeMemberAndSeniorMember.Queries;
using GolfService.Share.MessageContract;
using MassTransit;

namespace GolfService.Api.Configurations
{
    public static class MasstransitStartup
    {
        public static IServiceCollection AddMassTransitConfig(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddMassTransit(x =>
            {
                // Register consumers for each message-query pair
                x.AddConsumer<BaseConsumer<ExportExcelReportServiceMessage, ExportExcelRevenueServiceQuery>>();
                x.AddConsumer<BaseConsumer<ReportRevenueHLVByCashFlowMessage, ReportRevenueHlvExportExcelQueries>>();
                x.AddConsumer<BaseConsumer<ReportRevenueHLVByCashFlowReverseMessage, ReportRevenueHlvReverseExportExcelQueries>>();
                x.AddConsumer<BaseConsumer<ReportRevenueFromHlvBySbddMessage, ReportRevenueHlvExportExcelQueries>>();
                x.AddConsumer<BaseConsumer<ReportRevenueFromHlvBySbddReverseMessage, ReportRevenueFromHlvReverseExportExcelQueries>>();
                x.AddConsumer<BaseConsumer<ReportSvCustomerOddMessage, ReportSvCustomerOddExportExcelQueries>>();
                x.AddConsumer<BaseConsumer<ReportSvCustomerOddReverseMessage, ReportSvCustomerOddReverseExportExcelQueries>>();
                x.AddConsumer<BaseConsumer<ReportProportionNewRenewMessage, ReportProportionNewRenewExportExcelQueries>>();
                x.AddConsumer<BaseConsumer<ReportProportionNewRenewReverseMessage, ReportProportionNRReverseExportExcelQueries>>();
                x.AddConsumer<BaseConsumer<ReportProgramPromotionMessage, ReportProgramPromotionExportExcelQueries>>();
                x.AddConsumer<BaseConsumer<ReportCustomerComebackMessage, ReportCusComebackExportExcelQueries>>();
                x.AddConsumer<BaseConsumer<ReportMeasurComboVsSingleServiceMessage, ReportMeasurComboVsSingleExportExcelQueries>>();
                x.AddConsumer<BaseConsumer<ReportAnalyzePeakHourRetailMessage, ReportAnalyzePeakHourRetailExportExcelQueries>>();
                x.AddConsumer<BaseConsumer<ReportRetailBehaviorMessage, ReportRetailBehaviorQueriesExportExcel>>();
                x.AddConsumer<BaseConsumer<ReportNumberPrdSvThisyearLastyearMessage, ReportNumberPrdSvcThisYearLastYearExportExcelQueries>>();
                x.AddConsumer<BaseConsumer<ReportNumberMemberBuyCourseMessage, ReportNumberMemberBuyCourseExportExcelQueries>>();
                x.AddConsumer<BaseConsumer<ReportSegmentMemberByValueMessage, ReportSegmentMemberByValueExportExcelQueries>>();
                x.AddConsumer<BaseConsumer<ReportEfficienLessonEachHlvMessage, ReportEfficiencyLessonEachHlvExportExcelQueries>>();
                x.AddConsumer<BaseConsumer<ReportTypeMemberAndSeniorMemberMessage, ReportTypeMemberAndSeniorMemberExportExcelQueries>>();
                x.AddConsumer<BaseConsumer<KpiReportMessage, KpiReportExportExcelQuery>>();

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
