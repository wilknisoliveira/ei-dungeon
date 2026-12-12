using ei_back.Core.Domain.Entity;

namespace ei_back.Core.Application.Repository;

public interface ICharacterSuggestionRepository
{
    Task<CharacterSuggestion?> GetByUserAndOperationAsync(Guid userId, Guid operationId, CancellationToken cancellationToken);
    Task AddAsync(CharacterSuggestion suggestion, CancellationToken cancellationToken);
}
