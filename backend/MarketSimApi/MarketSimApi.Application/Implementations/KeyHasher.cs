using MarketSimApi.Application.Abstractions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace MarketSimApi.Application.Implementations
{

    public class KeyHasher : IKeyHasher
    {
        public string Hash(string key)
        {
            var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(key));
            return Convert.ToBase64String(hashBytes);
        }

    }

}
