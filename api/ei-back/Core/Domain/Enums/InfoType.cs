using System.ComponentModel;

namespace ei_back.Core.Domain.Enums
{
    public enum InfoType : short
    {
        [Description("CharacterName")] CharacterName = 0,
        [Description("CharacterRace")] CharacterRace = 1,
        [Description("CharacterClass")] CharacterClass = 2,
        [Description("GameSystem")] GameSystem = 3,
        PersonalityTrait = 4,
        Occupation = 5,
        Background = 6,
        Motivation = 7,
        Complication = 8
    }

    internal static class CharacterCatalogTypes
    {
        internal static readonly InfoType[] Active =
        [
            InfoType.CharacterName, InfoType.PersonalityTrait, InfoType.Occupation,
            InfoType.Background, InfoType.Motivation, InfoType.Complication
        ];
    }
}
