namespace RapidPay.DTOs.Card
{
    public class CreateCardRequest
    {
        public string CardNumber { get; set; } = string.Empty;
        public decimal InitialBalance { get; set; }
    }
}
