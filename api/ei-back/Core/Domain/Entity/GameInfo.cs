using ei_back.Core.Domain.Enums;

namespace ei_back.Core.Domain.Entity
{
    public class GameInfo : Base
    {
        public InfoType Type { get; private set; }
        public string Value { get; private set; }

        public string? Source { get; private set; }
        public string? Reference { get; private set; }
        public string? Attribution { get; private set; }

        public GameInfo(InfoType type, string value)
        {
            Type = type;
            Value = value;
            CreatedAt = DateTimeOffset.UtcNow;
            UpdatedAt = CreatedAt;
        }

        public GameInfo(InfoType type, string value, string? source, string? reference, string? attribution)
            : this(type, value)
        {
            Source = source;
            Reference = reference;
            Attribution = attribution;
        }

        public void Edit(InfoType type, string value)
        {
            Type = type;
            Value = value;
            SetUpdatedDate(DateTimeOffset.UtcNow);
        }
    }
}
