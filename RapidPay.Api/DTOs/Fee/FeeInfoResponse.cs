namespace RapidPay.DTOs.Fee
{
    public class FeeInfoResponse
    {
        public decimal CurrentFee { get; set; }
        public DateTime LastUpdated { get; set; }
        public DateTime NextUpdate { get; set; }
    }
}
