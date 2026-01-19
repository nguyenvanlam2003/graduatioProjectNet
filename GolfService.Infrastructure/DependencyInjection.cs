using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using GolfService.Application.Common.Interfaces;
using GolfService.Application.Common.Interfaces.Booking_pitch;
using GolfService.Application.Common.Interfaces.Kpi;
using GolfService.Application.Common.Interfaces.Line;
using GolfService.Application.Common.Interfaces.MembershipRanks;
using GolfService.Application.Common.Interfaces.Reports;
using GolfService.Application.Common.Interfaces.ReleaseOfLiability;
using GolfService.Infrastructure.Common.Configurations.Mappers;
using GolfService.Infrastructure.Data;
using GolfService.Infrastructure.Persistence.Repositories.Booking_pitch;
using GolfService.Infrastructure.Persistence.Repositories.LineAndPrice;
using GolfService.Infrastructure.Persistence.Repositories.ReleaseOfLiability;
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
            service.AddScoped(typeof(IDayBookingScheduleRepositories), typeof(DayBookingScheduleRepositories));
            service.AddScoped(typeof(IListBookingScheduleRepositories), typeof(ListBookingScheduleRepositories));
            service.AddScoped(typeof(IBookingScheduleAppRepositories), typeof(BookingScheduleAppRepositories));
            service.AddScoped(typeof(IMembershipRankRepositories), typeof(MembershipRankRepositories));

            service.AddScoped(typeof(ILineAndPriceRepositories), typeof(LineAndPriceRepositories));
            service.AddScoped(typeof(IMemberRepository), typeof(MemberRepository));
            service.AddScoped(typeof(IEinvoiceViettelRepositories), typeof(EinvoiceViettelRepositories));
            service.AddScoped<IEinvoiceBkav, EinvoiceBkavService>();
            service.AddScoped(typeof(IReportDebitRepository), typeof(ReportDebitRepository));
            service.AddScoped(typeof(IReportTotalRevenueRepositories), typeof(ReportTotalRevenueRepositories));
            service.AddHttpClient();
            return service;
        }
    }
}
