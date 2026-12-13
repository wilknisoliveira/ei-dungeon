using ei_back.Core.Domain.Enums;

namespace ei_back.Core.Domain.Entity;

public sealed class CharacterSuggestion : Base
{
    private CharacterSuggestion() { }

    public CharacterSuggestion(Guid userId, Guid operationId, GameLanguage language, string name,
        string description, string? gameName, CharacterRace race, int strength, int dexterity, int intelligence,
        int constitution, int charisma, int wisdom, DateTimeOffset createdAt)
    {
        Id = Guid.NewGuid();
        UserId = userId;
        OperationId = operationId;
        Language = language;
        Name = name;
        Description = description;
        GameName = gameName;
        Race = race;
        Strength = strength;
        Dexterity = dexterity;
        Intelligence = intelligence;
        Constitution = constitution;
        Charisma = charisma;
        Wisdom = wisdom;
        SetCreatedDate(createdAt);
    }

    public Guid UserId { get; private set; }
    public Guid OperationId { get; private set; }
    public GameLanguage Language { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string? GameName { get; private set; }
    public CharacterRace Race { get; private set; }
    public int Strength { get; private set; }
    public int Dexterity { get; private set; }
    public int Intelligence { get; private set; }
    public int Constitution { get; private set; }
    public int Charisma { get; private set; }
    public int Wisdom { get; private set; }
}
