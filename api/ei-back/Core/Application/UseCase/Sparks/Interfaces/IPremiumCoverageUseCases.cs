using ei_back.Core.Application.Service.Sparks;
using ei_back.Core.Application.UseCase.Sparks.Dtos;

namespace ei_back.Core.Application.UseCase.Sparks.Interfaces;

public interface IGetPremiumCoverageUseCase
{
    Task<PremiumCoverage> Handler(CancellationToken token);
}

public interface IUpdatePremiumCoverageUseCase
{
    Task<PremiumCoverage> Handler(PremiumSettingsRequest request, CancellationToken token);
}

public interface ICheckPremiumCoverageUseCase
{
    Task<PremiumCoverage> Handler(CancellationToken token);
}
