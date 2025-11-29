namespace WallexBot.Core.Models
{
    public class WalletBalance
    {
        public string Asset { get; init; } = string.Empty;   // TMN, USDT, BTC, ...
        public string FaName { get; init; } = string.Empty;  // نام فارسی
        public bool IsFiat { get; init; }                    // ارز فیات یا کریپتو
        public decimal Free { get; init; }                   // موجودی آزاد
        public decimal Locked { get; init; }                 // موجودی قفل‌شده

        public override string ToString()
            => $"{Asset} ({FaName}) Free={Free} Locked={Locked}";
    }
}
