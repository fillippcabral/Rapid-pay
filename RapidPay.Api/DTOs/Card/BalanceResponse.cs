namespace RapidPay.DTOs.Card
{
    public class BalanceResponse
    {
        public string CardNumber { get; set; } = string.Empty;
        public decimal Balance { get; set; }
        public DateTime RetrievedAt { get; set; }
    }
}
