using ei_back.Core.Application.Interfaces;
using ei_back.Core.Application.Service.Sparks;
using ei_back.Core.Application.UseCase.Game;
using ei_back.Core.Application.UseCase.Game.Dtos;
using ei_back.Core.Domain.Entity;
using ei_back.Core.Domain.Enums;
using ei_back.Infrastructure.Context;
using ei_back.Infrastructure.Context.Repository;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ei_back.Tests.Infrastructure;

public sealed class CharacterSuggestionPersistenceTests
{
    [VerificationDatabaseFact]
    public async Task GenerateCharacter_AfterReopeningDatabaseContext_RecoversSuggestionAndOneDebit()
    {
        var now = DateTimeOffset.UtcNow;
        var cycle = new SparkCycle(now, now.AddHours(2), 5);
        var email = $"{Guid.NewGuid():N}@character.test";
        var user = new User(email, "hash", UserRole.CommonUser)
        {
            Id = Guid.NewGuid(),
            NormalizedEmail = email.ToUpperInvariant(),
            CreatedAt = now,
            UpdatedAt = now
        };
        var grant = new SparkGrant(user.Id, cycle.Id, SparkGrantKind.Initial, 2, now);
        await using (var setup = VerificationTestSupport.Open())
        {
            setup.AddRange(user, cycle, grant);
            await setup.SaveChangesAsync();
        }

        var genAi = A.Fake<IGenAi>();
        A.CallTo(() => genAi.GetResponse(A<List<AiPromptRequest>>._, A<int>._, A<CancellationToken>._))
            .Returns("""{"gameName":"A Lost Route","description":"A traveler maps uncharted routes to pay a debt."}""");
        var request = new GenerateCharacterRequest(GameLanguage.English, Guid.NewGuid());

        try
        {
            GeneratedCharacterDto generated;
            await using (var first = VerificationTestSupport.Open())
                generated = await CreateUseCase(first, genAi).Handler(request, user.Id, true, default);

            await using var retry = VerificationTestSupport.Open();
            var replayed = await CreateUseCase(retry, genAi).Handler(request, user.Id, true, default);
            replayed.Should().Be(generated);
            replayed.GameName.Should().Be("A Lost Route");
            (await retry.GameInfos.AnyAsync(entry => entry.Type == InfoType.CharacterName
                && entry.Value.Trim() == generated.ProtagonistName)).Should().BeTrue();
            var settled = await retry.SparkGrants.SingleAsync(x => x.Id == grant.Id);
            settled.Consumed.Should().Be(1);
            settled.ReservationId.Should().BeNull();
            var suggestion = await retry.Set<CharacterSuggestion>().SingleAsync(x => x.UserId == user.Id);
            suggestion.GameName.Should().Be(replayed.GameName);
            settled.FindReceipt(request.OperationId!.Value)!.ResultId.Should().Be(suggestion.Id);
            A.CallTo(() => genAi.GetResponse(A<List<AiPromptRequest>>._, A<int>._, A<CancellationToken>._))
                .MustHaveHappenedOnceExactly();
        }
        finally
        {
            await using var cleanup = VerificationTestSupport.Open();
            await cleanup.SparkGrants.Where(x => x.Id == grant.Id).ExecuteDeleteAsync();
            await cleanup.SparkCycles.Where(x => x.Id == cycle.Id).ExecuteDeleteAsync();
            await cleanup.Users.Where(x => x.Id == user.Id).ExecuteDeleteAsync();
        }
    }

    private static GenerateCharacterUseCase CreateUseCase(EIContext context, IGenAi genAi) =>
        new(new GameInfoRepository(context), new CharacterSuggestionRepository(context), genAi,
            new SparkReservationService(new SparkRepository(context), new UnitOfWork(context),
                TimeProvider.System, Options.Create(new SparkOptions())), TimeProvider.System);
}
