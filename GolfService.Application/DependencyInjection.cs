using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using GolfService.Application.Common.Configuration.Mappers;
using GolfService.Application.Reports.RatioNewRenew.Queries;
using GolfService.Application.Helper.Common;
using FluentValidation;
using GolfService.Application.Common.Behaviors;
using MediatR;

namespace GolfService.Application
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplication(this IServiceCollection service, IConfiguration config)
        {
            service.AddScoped(typeof(TenantProvider));
            // register automaper
            service.AddAutoMapper(typeof(AutoMappingProfile));
            // addMediaR
            service.AddMediatR(cfg =>
            {
                cfg.RegisterServicesFromAssemblies(typeof(RatioNewRenewQuery).Assembly);
                cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
            });
            // Add FluentValidation
            service.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
            return service;
        }
    }
}
