using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketSimApi.Application.Abstractions
{

    public interface IDateTime
    {
        DateTime UtcNow();
    }

}
