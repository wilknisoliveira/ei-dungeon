using ei_back.Core.Application.Service.Sparks;
using ei_back.Core.Application.UseCase.Sparks.Dtos;
using ei_back.Core.Application.UseCase.Sparks.Interfaces;
using ei_back.Core.Application.UseCase.Sparks;

namespace ei_back.Infrastructure.Extensions;

public static class PremiumCoverageExtensions
{
    public static IServiceCollection AddPremiumCoverage(this IServiceCollection services)
    {
        services.AddScoped<PremiumCoverageService>();
        services.AddScoped<IGetPremiumCoverageUseCase, GetPremiumCoverageUseCase>();
        services.AddScoped<IUpdatePremiumCoverageUseCase, UpdatePremiumCoverageUseCase>();
        services.AddScoped<ICheckPremiumCoverageUseCase, CheckPremiumCoverageUseCase>();
        return services;
    }
}
