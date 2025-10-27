using Microsoft.EntityFrameworkCore;

namespace GolfService.Api.Configurations
{
    public static class DatabaseStartup
    {
        public static IApplicationBuilder UseApplicationDatabase<T>(this IApplicationBuilder app,
            IServiceProvider serviceProvider, IHostEnvironment environment)
            where T : DbContext
        {
            if (environment.IsDevelopment() || environment.IsProduction())
            {
                using (var scope = serviceProvider.CreateScope())
                {
                    var context = scope.ServiceProvider.GetRequiredService<T>();
                    context.Database.OpenConnection();
                    context.Database.Migrate();
                    context.Database.EnsureCreated();
                }
            }
            return app;
        }
    }
}
