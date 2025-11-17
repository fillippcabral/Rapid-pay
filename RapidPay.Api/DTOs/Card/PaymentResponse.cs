namespace RapidPay.DTOs.Card
{
    public class PaymentResponse
    {
        public int TransactionId { get; set; }
        public decimal Amount { get; set; }
        public decimal Fee { get; set; }
        public decimal TotalCharge { get; set; }
        public decimal BalanceAfter { get; set; }
        public DateTime TransactionDate { get; set; }
        public string Message { get; set; } = string.Empty;
    }
}
