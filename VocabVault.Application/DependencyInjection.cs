using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using VocabVault.Application.Common;
using VocabVault.Application.Features.Exercises.Types;

namespace VocabVault.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddMediatR(cfg => 
        {
            cfg.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly);
            cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
        services.AddExerciseTypes();
        return services;
    }
}
