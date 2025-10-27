using GolfService.Application.Common.Interfaces.Notifications;
using Microsoft.Extensions.DependencyInjection;

namespace GolfService.Infrastructure.Notifications
{
    public static class NotificationServiceRegistration
    {
        public static IServiceCollection AddNotificationServices(this IServiceCollection services)
        {
            // Đổi từ AddSingleton -> AddScoped để phù hợp với IDbConnection (Scoped)
            services.AddScoped<INotificationService, FirebaseNotificationService>();
            return services;
        }
    }
}
