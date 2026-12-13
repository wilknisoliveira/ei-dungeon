namespace ei_back.Core.Domain.Entity
{
    public class RefreshToken : Base
    {
        public Guid UserId { get; set; }
        public string TokenHash { get; set; }
        public string? PreviousTokenHash { get; set; }
        public DateTimeOffset ExpiresAt { get; set; }
        public DateTimeOffset? AbsoluteExpiresAt { get; set; }
        public User User { get; set; }
    }
}
