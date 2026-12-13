using System.Text.Json.Serialization;

namespace ei_back.Core.Application.UseCase.User.Dtos
{
    public class TokenDtoReponse
    {
        public bool Authenticated { get; set; }
        public string Created { get; set; }
        public string Expiration { get; set; }
        public string AccessToken { get; set; }
        [JsonIgnore] public string RefreshToken { get; }
        [JsonIgnore] public DateTimeOffset? RefreshCookieExpiresAt { get; }

        public TokenDtoReponse(bool authenticated, string created, string expiration, string accessToken, string refreshToken,
            DateTimeOffset? refreshCookieExpiresAt = null)
        {
            Authenticated = authenticated;
            Created = created;
            Expiration = expiration;
            AccessToken = accessToken;
            RefreshToken = refreshToken;
            RefreshCookieExpiresAt = refreshCookieExpiresAt;
        }
    }
}
