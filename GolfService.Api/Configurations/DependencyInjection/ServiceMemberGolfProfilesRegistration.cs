using Microsoft.Extensions.DependencyInjection;
using GolfService.Application.Common.Interfaces.MemberGolfProfiles;
using GolfService.Infrastructure.Persistence.Repositories.MemberGolfProfiles;

namespace GolfService.Api.Configurations.DependencyInjection
{
    public static class ServiceMemberGolfProfilesRegistration
    {
        public static IServiceCollection AddMemberGolfProfilesFeature(this IServiceCollection services)
        {
            services.AddScoped<IMemberGolfProfileRepository, MemberGolfProfileRepository>();
            services.AddScoped<IMemberGolfMeasurementRepository, MemberGolfMeasurementRepository>();
            return services;
        }
    }
}
