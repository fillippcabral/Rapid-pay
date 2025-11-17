using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RapidPay.Infrastructure.Entities
{
    public class Card
    {
        public int Id { get; set; }
        public string CardNumber { get; set; } = string.Empty;
        public decimal Balance { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }

        public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();

        public bool IsValidCardNumber()
        {
            return !string.IsNullOrWhiteSpace(CardNumber)
                   && CardNumber.Length == 15
                   && CardNumber.All(char.IsDigit);
        }

        public bool ProcessPayment(decimal amount, decimal fee)
        {
            if (amount <= 0)
                throw new ArgumentException("Payment amount must be positive", nameof(amount));

            var totalCharge = amount + fee;

            if (Balance < totalCharge)
                return false;

            Balance -= totalCharge;
            UpdatedAt = DateTime.UtcNow;
            return true;
        }

        public void AddFunds(decimal amount)
        {
            if (amount <= 0)
                throw new ArgumentException("Amount must be positive", nameof(amount));

            Balance += amount;
            UpdatedAt = DateTime.UtcNow;
        }
    }
}
