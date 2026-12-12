using System.ComponentModel.DataAnnotations;
using ei_back.Core.Domain.Enums;

namespace ei_back.Core.Application.UseCase.Game.Dtos;

public sealed record GenerateCharacterRequest(
    [Required, EnumDataType(typeof(GameLanguage))] GameLanguage? GameLanguage,
    Guid? OperationId);
