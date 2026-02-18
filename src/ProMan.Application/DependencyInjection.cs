using System.Reflection;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using ProMan.Application.Common.Behaviors;
using ProMan.Application.Features.Projects.Services;
using ProMan.Application.Features.RiskData.Services;
using ProMan.Application.Features.SuccessData.Services;
using ProMan.Application.Features.TeamMembers.Services;

namespace ProMan.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();

        services.AddAutoMapper(cfg => cfg.AddMaps(assembly));
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(assembly));
        services.AddValidatorsFromAssembly(assembly);

        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
        services.AddScoped<IProjectAuthorizationService, ProjectAuthorizationService>();
        services.AddScoped<ITeamMemberAuthorizationService, TeamMemberAuthorizationService>();
        services.AddScoped<IRiskPreFillService, RiskPreFillService>();
        services.AddScoped<ISuccessDataAvailabilityService, SuccessDataAvailabilityService>();

        return services;
    }
}
