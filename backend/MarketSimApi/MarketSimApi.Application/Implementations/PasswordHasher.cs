using MarketSimApi.Application.Abstractions;

namespace MarketSimApi.Application.Implementations
{

    public class PasswordHasher : IPasswordHasher
    {

        private const int c_WorkFactor = 11;

        public string Hash(string password)
            => BCrypt.Net.BCrypt.HashPassword(password, c_WorkFactor);

        public bool Verify(string password, string passwordHash)
            => BCrypt.Net.BCrypt.Verify(password, passwordHash);

    }

}
