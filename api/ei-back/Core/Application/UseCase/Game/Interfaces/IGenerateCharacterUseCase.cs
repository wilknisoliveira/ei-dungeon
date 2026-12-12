using ei_back.Core.Application.UseCase.Game.Dtos;

namespace ei_back.Core.Application.UseCase.Game.Interfaces;

public interface IGenerateCharacterUseCase
{
    Task<GeneratedCharacterDto> Handler(GenerateCharacterRequest request, Guid userId, bool usesSparks,
        CancellationToken cancellationToken);
}
