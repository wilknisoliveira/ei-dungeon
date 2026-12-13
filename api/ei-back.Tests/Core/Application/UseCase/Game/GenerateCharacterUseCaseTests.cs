using System.Text.Json;
using ei_back.Core.Application.Interfaces;
using ei_back.Core.Application.Repository;
using ei_back.Core.Application.Service.Sparks;
using ei_back.Core.Application.UseCase.Game;
using ei_back.Core.Application.UseCase.Game.Dtos;
using ei_back.Core.Domain.DomainExceptions;
using ei_back.Core.Domain.Entity;
using ei_back.Core.Domain.Enums;
using ei_back.Infrastructure.Exceptions.ExceptionTypes;
using Microsoft.Extensions.Options;

namespace ei_back.Tests.Core.Application.UseCase.Game;

public sealed class GenerateCharacterUseCaseTests
{
    private readonly Guid _userId = Guid.NewGuid();
    private readonly IGenAi _genAi = A.Fake<IGenAi>();
    private readonly IGameInfoRepository _catalog = BuildCatalog();
    private readonly ICharacterSuggestionRepository _suggestions = A.Fake<ICharacterSuggestionRepository>();
    private readonly SparkGrant _grant;
    private readonly GenerateCharacterUseCase _useCase;

    public GenerateCharacterUseCaseTests()
    {
        var sparks = A.Fake<ISparkRepository>();
        var unitOfWork = A.Fake<IUnitOfWork>();
        _grant = new SparkGrant(_userId, Guid.NewGuid(), SparkGrantKind.Initial, 1, DateTimeOffset.UtcNow);
        var reservations = new SparkReservationService(sparks, unitOfWork, TimeProvider.System,
            Options.Create(new SparkOptions()));
        _useCase = new GenerateCharacterUseCase(_catalog, _suggestions, _genAi, reservations, TimeProvider.System);
        A.CallTo(() => sparks.UserExistsAsync(_userId, A<CancellationToken>._)).Returns(true);
        A.CallTo(() => sparks.UserGrantsAsync(_userId, A<CancellationToken>._)).Returns(new List<SparkGrant> { _grant });
        A.CallTo(() => unitOfWork.ExecuteInTransactionAsync(
                A<Func<CancellationToken, Task<SparkReservationResult>>>._, A<CancellationToken>._))
            .ReturnsLazily((Func<CancellationToken, Task<SparkReservationResult>> action, CancellationToken ct) => action(ct));
        A.CallTo(() => unitOfWork.ExecuteInTransactionAsync(
                A<Func<CancellationToken, Task<bool>>>._, A<CancellationToken>._))
            .ReturnsLazily((Func<CancellationToken, Task<bool>> action, CancellationToken ct) => action(ct));
        A.CallTo(() => _genAi.GetResponse(A<List<AiPromptRequest>>._, A<int>._, A<CancellationToken>._))
            .Returns("""{"gameName":"La ruta perdida","description":"Neris es una cartógrafa que escucha antes de hablar."}""");
    }

    [Theory]
    [InlineData(GameLanguage.English, "Always respond in English", "A Lost Road")]
    [InlineData(GameLanguage.Portuguese, "português brasileiro", "A Rota Perdida")]
    [InlineData(GameLanguage.Spanish, "siempre en español", "Un mapa bajo la luna")]
    public async Task GenerateCharacter_WithCatalog_ReturnsValidEditableFieldsAndPromptsInRequestedLanguage(
        GameLanguage language, string promptLanguage, string title)
    {
        A.CallTo(() => _genAi.GetResponse(A<List<AiPromptRequest>>._, A<int>._, A<CancellationToken>._))
            .Returns(JsonSerializer.Serialize(new { gameName = $" {title} ", description = "Neris Vell." }));

        for (var attempt = 0; attempt < 30; attempt++)
        {
            var result = await _useCase.Handler(new GenerateCharacterRequest(language, null), _userId, false, default);
            var skills = result.Skills;
            int[] scores = [skills.Strength, skills.Dexterity, skills.Intelligence,
                skills.Constitution, skills.Charisma, skills.Wisdom];

            result.ProtagonistName.Should().Be("Neris Vell");
            result.GameName.Should().Be(title);
            Enum.IsDefined(result.ProtagonistRace).Should().BeTrue();
            scores.Should().OnlyContain(score => score >= 8 && score <= 18);
            scores.Sum().Should().Be(78);
            result.SparkCharged.Should().BeFalse();
        }

        A.CallTo(() => _genAi.GetResponse(A<List<AiPromptRequest>>.That.Matches(prompts =>
                prompts.Any(prompt => prompt.Role == AiRole.System &&
                    prompt.Content.Contains(promptLanguage, StringComparison.OrdinalIgnoreCase) &&
                    prompt.Content.Contains("Translate or naturally rephrase any source text") &&
                    prompt.Content.Contains("Keep proper names in their original form") &&
                    prompt.Content.Contains("gameName") && prompt.Content.Contains("description"))), A<int>._, A<CancellationToken>._))
            .MustHaveHappened();
    }

    [Fact]
    public async Task GenerateCharacter_Retry_ReturnsSameSuggestionAndChargesOnce()
    {
        var request = new GenerateCharacterRequest(GameLanguage.Spanish, Guid.NewGuid());
        CharacterSuggestion? saved = null;
        A.CallTo(() => _suggestions.AddAsync(A<CharacterSuggestion>._, A<CancellationToken>._))
            .Invokes((CharacterSuggestion suggestion, CancellationToken _) => saved = suggestion);
        A.CallTo(() => _suggestions.GetByUserAndOperationAsync(_userId, request.OperationId!.Value,
                A<CancellationToken>._))
            .ReturnsLazily(() => saved);

        var first = await _useCase.Handler(request, _userId, true, default);
        var retry = await _useCase.Handler(request, _userId, true, default);

        retry.Should().Be(first);
        retry.SparkCharged.Should().BeTrue();
        retry.GameName.Should().Be("La ruta perdida");
        _grant.Consumed.Should().Be(1);
        _grant.ReservationId.Should().BeNull();
        A.CallTo(() => _genAi.GetResponse(A<List<AiPromptRequest>>._, A<int>._, A<CancellationToken>._))
            .MustHaveHappenedOnceExactly();
    }

    [Fact]
    public async Task GenerateCharacter_LegacyReplay_KeepsNullGameNameAndOriginalDebit()
    {
        var operationId = Guid.NewGuid();
        var request = new GenerateCharacterRequest(GameLanguage.English, operationId);
        var now = DateTimeOffset.UtcNow;
        var legacy = new CharacterSuggestion(_userId, operationId, GameLanguage.English, "Neris Vell",
            "A veteran cartographer.", null, CharacterRace.Human, 13, 13, 13, 13, 13, 13, now);
        _grant.Reserve(operationId, Guid.NewGuid(), SparkOperationKind.GenerateCharacter, null, now.AddMinutes(1), now);
        _grant.Confirm(legacy.Id);
        A.CallTo(() => _suggestions.GetByUserAndOperationAsync(_userId, operationId, A<CancellationToken>._))
            .Returns(legacy);

        var replay = await _useCase.Handler(request, _userId, true, default);

        replay.GameName.Should().BeNull();
        replay.ProtagonistDescription.Should().Be(legacy.Description);
        _grant.Consumed.Should().Be(1);
        A.CallTo(() => _genAi.GetResponse(A<List<AiPromptRequest>>._, A<int>._, A<CancellationToken>._))
            .MustNotHaveHappened();
    }

    [Theory]
    [InlineData("  ")]
    [InlineData("Unexpected plain text")]
    [InlineData("""{"description":"A veteran cartographer."}""")]
    [InlineData("""{"gameName":"A","description":"A veteran cartographer."}""")]
    [InlineData("""{"gameName":"Twenty-one characters","description":"A veteran cartographer."}""")]
    [InlineData("""{"gameName":"The Lost Route","description":"  "}""")]
    public async Task GenerateCharacter_UnusableModelOutput_ReleasesSparkAndSavesNothing(string output)
    {
        A.CallTo(() => _genAi.GetResponse(A<List<AiPromptRequest>>._, A<int>._, A<CancellationToken>._))
            .Returns(output);
        var request = new GenerateCharacterRequest(GameLanguage.English, Guid.NewGuid());

        await _useCase.Invoking(x => x.Handler(request, _userId, true, default))
            .Should().ThrowAsync<BadGatewayException>();

        _grant.Consumed.Should().Be(0);
        _grant.ReservationId.Should().BeNull();
        A.CallTo(() => _suggestions.AddAsync(A<CharacterSuggestion>._, A<CancellationToken>._))
            .MustNotHaveHappened();
    }

    [Fact]
    public async Task GenerateCharacter_InsufficientBalance_DoesNotCallModel()
    {
        _grant.Reserve(Guid.NewGuid(), Guid.NewGuid(), SparkOperationKind.OpenScene, null,
            DateTimeOffset.UtcNow.AddMinutes(1), DateTimeOffset.UtcNow);
        _grant.Confirm(Guid.NewGuid());
        var request = new GenerateCharacterRequest(GameLanguage.English, Guid.NewGuid());

        var failure = await _useCase.Invoking(x => x.Handler(request, _userId, true, default))
            .Should().ThrowAsync<SparkOperationException>();

        failure.Which.Code.Should().Be("sparks_insufficient");
        A.CallTo(() => _genAi.GetResponse(A<List<AiPromptRequest>>._, A<int>._, A<CancellationToken>._))
            .MustNotHaveHappened();
    }

    internal static IGameInfoRepository BuildCatalog()
    {
        var catalog = A.Fake<IGameInfoRepository>();
        var values = new Dictionary<InfoType, string>
        {
            [InfoType.CharacterName] = "Neris Vell",
            [InfoType.PersonalityTrait] = "Listens first",
            [InfoType.Occupation] = "Cartógrafa",
            [InfoType.Background] = "Military service",
            [InfoType.Motivation] = "Pagar uma dívida",
            [InfoType.Complication] = "Un mapa falsificado"
        };
        A.CallTo(() => catalog.GetLimitRandomValuesByType(1, A<InfoType>._, A<CancellationToken>._))
            .ReturnsLazily((int _, InfoType type, CancellationToken _) =>
                Task.FromResult<IEnumerable<GameInfo>>([new GameInfo(type, values[type])]));
        return catalog;
    }
}
