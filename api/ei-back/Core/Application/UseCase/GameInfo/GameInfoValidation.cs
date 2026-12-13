using System.Text;
using ei_back.Core.Domain.Enums;

namespace ei_back.Core.Application.UseCase.GameInfo;

internal static class GameInfoValidation
{
    internal static string Key(string value) => value.Trim().Normalize(NormalizationForm.FormC);

    internal static string? GetError(InfoType type, string? value, bool legacy = false)
    {
        if (!CharacterCatalogTypes.Active.Contains(type))
            return "invalid_type";

        if (string.IsNullOrWhiteSpace(value))
            return "blank";

        var minLength = type == InfoType.CharacterName && !legacy ? 4 : 1;
        var maxLength = type == InfoType.CharacterName || legacy ? 50 : 300;
        if (value.Length < minLength || value.Length > maxLength || value.Any(char.IsControl))
            return "invalid_length";

        return null;
    }

    internal static bool IsSourceValid(InfoType type, string? source, string? reference, string? attribution)
    {
        if (source is null)
            return reference is null && attribution is null;

        if (string.IsNullOrWhiteSpace(reference) || reference.Length > 500 || attribution?.Length > 2000)
            return false;

        return source switch
        {
            "skeeto" => type == InfoType.CharacterName,
            "ipip" => type == InfoType.PersonalityTrait,
            "srd" => type == InfoType.Background && !string.IsNullOrWhiteSpace(attribution),
            _ => false
        };
    }
}
