using ei_back.Core.Domain.Enums;

namespace ei_back.Core.Application.UseCase.Game.Dtos;

public sealed record GeneratedCharacterDto(
    string ProtagonistName,
    string ProtagonistDescription,
    CharacterRace ProtagonistRace,
    SkillsDtoRequest Skills,
    bool SparkCharged,
    string? GameName);
