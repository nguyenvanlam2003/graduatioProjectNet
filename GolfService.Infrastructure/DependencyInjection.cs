using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using GolfService.Application.Common.Interfaces;
using GolfService.Application.Common.Interfaces.Booking_pitch;
using GolfService.Application.Common.Interfaces.Kpi;
using GolfService.Application.Common.Interfaces.Line;
using GolfService.Application.Common.Interfaces.MembershipRanks;
using GolfService.Application.Common.Interfaces.Report;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Application.Common.Interfaces.ReleaseOfLiability;
using GolfService.Infrastructure.Common.Configurations.Mappers;
using GolfService.Infrastructure.Data;
using GolfService.Infrastructure.Persistence.Repositories.Booking_pitch;
using GolfService.Infrastructure.Persistence.Repositories.Kpi;
using GolfService.Infrastructure.Persistence.Repositories.LineAndPrice;
using GolfService.Infrastructure.Persistence.Repositories.ReleaseOfLiability;
using GolfService.Infrastructure.Persistence.Repositories.Report;
using GolfService.Infrastructure.Persistence.Repositories.Reports;
using MySqlConnector;
using System.Data;
using GolfService.Application.Common.Interfaces.EInvoices;
using GolfService.Infrastructure.Persistence.Repositories.Einvoices;

namespace GolfService.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection service, IConfiguration config)
        {
            // add automapper
            service.AddAutoMapper(typeof(AutoMapperProfile));
            // Đăng ký IDbConnection cho MySQL
            service.AddScoped<IDbConnection>(sp =>
                new MySqlConnection(config.GetConnectionString("DatabaseConnectionStringMysql")));
            // register DbContext
            service.AddScoped(typeof(IApplicationDbContext), typeof(ApplicationDbContext));
            service.AddScoped(typeof(IRatioNewRenewRepositories), typeof(RatioNewRenewRepositories));
            service.AddScoped(typeof(ICourseMemberRepositories), typeof(CourseMemberRepositories));
            service.AddScoped(typeof(IDayBookingScheduleRepositories), typeof(DayBookingScheduleRepositories));
            service.AddScoped(typeof(IListBookingScheduleRepositories), typeof(ListBookingScheduleRepositories));
            service.AddScoped(typeof(IBookingScheduleAppRepositories), typeof(BookingScheduleAppRepositories));
            service.AddScoped(typeof(IRevenueServiceRepositories), typeof(RevenueServiceRepository));
            service.AddScoped(typeof(IMembershipRankRepositories), typeof(MembershipRankRepositories));

            service.AddScoped(typeof(IReportRevenueByHLVRepositories), typeof(ReportRevenueHvlRepository));
            service.AddScoped(typeof(IReportRevenueFromHlvRepositories), typeof(ReportRevenuFromHlvRepository));
            service.AddScoped(typeof(ILineAndPriceRepositories), typeof(LineAndPriceRepositories));
            service.AddScoped(typeof(IReportServiceCustomerOddRepositories), typeof(ReportServiceCustomerOddRepository));
            service.AddScoped(typeof(IReportProgramPromotionRepositories), typeof(ReportProgramPromotionRepository));
            service.AddScoped(typeof(IReportCustomerComebackRepositories), typeof(ReportCustomerCombackRepository));
            service.AddScoped(typeof(IReportMeasurComboVsSingleServiceRepositories), typeof(ReportMeasurComboVsSingleServiceRepository));
            service.AddScoped(typeof(IReportAnalyzePeakHourRetailRepositories), typeof(ReportAnalyzePeakHourRetailRepository));
            service.AddScoped(typeof(IReportRetailBehaviorRepositories), typeof(ReportRetailBehaviorRepository));
            service.AddScoped(typeof(IReportNumberPrdSvcLastYearThisYearRepositories), typeof(ReportNumberPrdSvcLastYearThisYearRepository));
            service.AddScoped(typeof(IReportMemberBuyCourseRepositories), typeof(ReportNumberMemberBuyCourseRepository));
            service.AddScoped(typeof(IReportSegmentMemberByValueRepositories), typeof(ReportSegmentMemberByValueRepository));
            service.AddScoped(typeof(IReportSegmentMemberByValueRepositories), typeof(ReportSegmentMemberByValueRepository));
            service.AddScoped(typeof(IReportEfficiencyLessonEachHlvRepositories), typeof(ReportEfficiencyLessonEachHlvRepository));
            service.AddScoped(typeof(IReportTypeMemberAndSeniorMemberRepositories), typeof(ReportTypeMemberAndSeniorMemberRepository));
            service.AddScoped(typeof(IReportTeachingAssistantDailyScheduleRepositories),typeof(ReportTeachingAssistantDailyScheduleRepository));
            service.AddScoped(typeof(IKpiRepositories), typeof(KpiRepositories));
            service.AddScoped(typeof(IMemberRepository), typeof(MemberRepository));
            service.AddScoped(typeof(IEinvoiceViettelRepositories), typeof(EinvoiceViettelRepositories));
            service.AddHttpClient();
            return service;
        }
    }
}
