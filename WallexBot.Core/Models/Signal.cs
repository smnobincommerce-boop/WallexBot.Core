using System;

namespace WallexBot.Core.Models
{
    public class Signal
    {
        public string Symbol { get; init; } = string.Empty;
        public TradeSide Side { get; init; } = TradeSide.Flat;

        // حجم هدف (در واحد دارایی پایه؛ مثلا 0.01 BTC)
        public decimal? TargetPosition { get; init; }

        public decimal? StopLoss { get; init; }
        public decimal? TakeProfit { get; init; }

        public DateTime GeneratedAt { get; init; }
        public long Sequence { get; init; }

        public string StrategyName { get; init; } = string.Empty;

        public override string ToString()
            => $"{Symbol} {Side} size={TargetPosition} SL={StopLoss} TP={TakeProfit} " +
               $"seq={Sequence} at {GeneratedAt:yyyy-MM-dd HH:mm:ss}";
    }
}
