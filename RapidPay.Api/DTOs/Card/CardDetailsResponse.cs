namespace RapidPay.DTOs.Card
{
    public class CardDetailsResponse
    {
        public int Id { get; set; }
        public string CardNumber { get; set; } = string.Empty;
        public decimal Balance { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public List<TransactionDto> RecentTransactions { get; set; } = new();
    }
}
