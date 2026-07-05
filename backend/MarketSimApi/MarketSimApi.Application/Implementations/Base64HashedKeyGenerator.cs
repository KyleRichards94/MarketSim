using MarketSimApi.Application.Abstractions;
using System.Security.Cryptography;

namespace MarketSimApi.Application.Implementations;

public class Base64HashedKeyGenerator(IKeyHasher keyHasher) : IBase64HashedKeyGenerator
{
    #region - - - Fields - - -

    private readonly IKeyHasher m_KeyHasher = keyHasher;

    #endregion

    #region - - - Methods - - -

    public static string Base64UrlEncode(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    public string GenerateRandomHashedKey()
    {
        var _Bytes = RandomNumberGenerator.GetBytes(32);
        return this.m_KeyHasher.Hash(Base64UrlEncode(_Bytes));
    }

    #endregion
}
