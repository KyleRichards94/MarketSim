using MarketSimApi.Application.Abstractions;
using System.Security.Cryptography;
using System.Text;

namespace MarketSimApi.Application.Implementations;

public class KeyHasher : IKeyHasher
{
    #region - - - Methods - - -

    public string Hash(string key)
    {
        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(key));
        return Convert.ToBase64String(hashBytes);
    }

    #endregion
}
