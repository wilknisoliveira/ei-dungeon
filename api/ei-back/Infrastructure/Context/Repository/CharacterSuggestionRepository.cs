using ei_back.Core.Application.Repository;
using ei_back.Core.Domain.Entity;
using Microsoft.EntityFrameworkCore;

namespace ei_back.Infrastructure.Context.Repository;

public sealed class CharacterSuggestionRepository(EIContext context) : ICharacterSuggestionRepository
{
    public Task<CharacterSuggestion?> GetByUserAndOperationAsync(Guid userId, Guid operationId, CancellationToken cancellationToken)
        => context.Set<CharacterSuggestion>().AsNoTracking()
            .SingleOrDefaultAsync(x => x.UserId == userId && x.OperationId == operationId, cancellationToken);

    public async Task AddAsync(CharacterSuggestion suggestion, CancellationToken cancellationToken)
        => await context.Set<CharacterSuggestion>().AddAsync(suggestion, cancellationToken);
}
