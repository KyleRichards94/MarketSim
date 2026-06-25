using MarketSimApi.Application.Abstractions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketSimApi.Application.Implementations
{
    internal class DateTimeService : IDateTime
    {
        public DateTime UtcNow() => DateTime.UtcNow;

    }
}
