using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RapidPay.Domain.Queue
{
    public class FeeInfo
    {
        public decimal Fee { get; set; }
        public DateTime LastUpdated { get; set; }
        public DateTime NextUpdate { get; set; }
    }
}
