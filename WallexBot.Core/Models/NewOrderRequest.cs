using WallexBot.Core.Models;

namespace WallexBot.Core.Models
{
    public class NewOrderRequest
    {
        public string Symbol { get; init; } = string.Empty;
        public TradeSide Side { get; init; } = TradeSide.Flat;
        public OrderType Type { get; init; } = OrderType.Limit;

        // مقدار حتما باید > 0 باشد
        public decimal Quantity { get; init; }
        public decimal Price { get; init; }

        // اختیاری؛ اگر ندهیم، والکس خودش clientOrderId تولید می‌کند
        public string? ClientOrderId { get; init; }
    }
}
