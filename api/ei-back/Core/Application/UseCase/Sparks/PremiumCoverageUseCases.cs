using ei_back.Core.Application.Service.Sparks;
using ei_back.Core.Application.UseCase.Sparks.Dtos;
using ei_back.Core.Application.UseCase.Sparks.Interfaces;

namespace ei_back.Core.Application.UseCase.Sparks;

public sealed class GetPremiumCoverageUseCase(PremiumCoverageService service) : IGetPremiumCoverageUseCase
{
    public Task<PremiumCoverage> Handler(CancellationToken token) =>
        service.EvaluateAsync(token);
}

public sealed class UpdatePremiumCoverageUseCase(PremiumCoverageService service) : IUpdatePremiumCoverageUseCase
{
    public Task<PremiumCoverage> Handler(PremiumSettingsRequest request, CancellationToken token) =>
        service.EvaluateAsync(token, demand: request.Demand, margin: request.Margin);
}

public sealed class CheckPremiumCoverageUseCase(PremiumCoverageService service) : ICheckPremiumCoverageUseCase
{
    public Task<PremiumCoverage> Handler(CancellationToken token) =>
        service.EvaluateAsync(token, refresh: true);
}
