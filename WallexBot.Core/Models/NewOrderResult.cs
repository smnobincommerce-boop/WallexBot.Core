using System;

namespace WallexBot.Core.Models
{
    public class NewOrderResult
    {
        public string Symbol { get; init; } = string.Empty;
        public OrderType Type { get; init; }
        public TradeSide Side { get; init; }

        public decimal Price { get; init; }
        public decimal OriginalQuantity { get; init; }
        public decimal OriginalSum { get; init; }

        public decimal ExecutedQuantity { get; init; }
        public decimal ExecutedSum { get; init; }
        public decimal ExecutedPercent { get; init; }

        public string Status { get; init; } = string.Empty;
        public bool Active { get; init; }

        public string ClientOrderId { get; init; } = string.Empty;
        public DateTime CreatedAt { get; init; }

        public override string ToString()
            => $"{Symbol} {Side} {Type} qty={OriginalQuantity} price={Price} status={Status} exec%={ExecutedPercent}";
    }
}
