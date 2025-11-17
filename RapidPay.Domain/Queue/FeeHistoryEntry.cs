using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RapidPay.Domain.Queue
{
    public class FeeHistoryEntry
    {
        public decimal Fee { get; set; }
        public DateTime Timestamp { get; set; }
    }
}
