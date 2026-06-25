using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MarketSimApi.Domain.Entities
{

    public class RefreshToken
    {

        private static TimeSpan s_RehyDrationPeriod = new TimeSpan(5, 0, 0, 0);

        public Guid ID { get; set; }
        public Guid UserID { get; set; }
        public required string Base64HashCode { get; set; }
        public DateTime CreationTimeUTC { get; set; }
        public DateTime ExpireyTimeUTC { get; set; }

        public void Rehydrate()
            => this.ExpireyTimeUTC += RefreshToken.s_RehyDrationPeriod;

    }

}
