using MarketSimApi.Application.Abstractions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace MarketSimApi.Application.Implementations
{

    public class Base64HashedKeyGenerator(IKeyHasher keyHasher) : IBase64HashedKeyGenerator
    {

        private readonly IKeyHasher m_KeyHasher = keyHasher;

        public static string Base64UrlEncode(byte[] bytes) =>
            Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        public string GenerateRandomHashedKey()
        {
            var _Bytes = RandomNumberGenerator.GetBytes(32);
            return this.m_KeyHasher.Hash(Base64UrlEncode(_Bytes));
        }

    }

}
