using ei_back.Core.Application.Service.Sparks;
using ei_back.Core.Application.UseCase.Sparks.Dtos;
using ei_back.Core.Application.UseCase.Sparks.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ei_back.UserInterface.Api;

[ApiController]
[Route("api/admin/premium-sparks")]
[Authorize(Roles = "Admin")]
[EnableRateLimiting("Authenticated")]
public sealed class AdminPremiumSparksController : ControllerBase
{
    /// <summary>Get the Premium forecast.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(PremiumCoverage), StatusCodes.Status200OK)]
    public Task<PremiumCoverage> Get([FromServices] IGetPremiumCoverageUseCase operation,
        CancellationToken token) => operation.Handler(token);

    /// <summary>Update the Premium forecast.</summary>
    [HttpPut]
    [ProducesResponseType(typeof(PremiumCoverage), StatusCodes.Status200OK)]
    public Task<PremiumCoverage> Update([FromServices] IUpdatePremiumCoverageUseCase operation,
        PremiumSettingsRequest request, CancellationToken token) => operation.Handler(request, token);

    /// <summary>Check the Premium forecast against a fresh OpenRouter balance.</summary>
    [HttpPost("check")]
    [ProducesResponseType(typeof(PremiumCoverage), StatusCodes.Status200OK)]
    public Task<PremiumCoverage> Check([FromServices] ICheckPremiumCoverageUseCase operation,
        CancellationToken token) => operation.Handler(token);
}
