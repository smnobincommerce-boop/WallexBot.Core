using System;

namespace WallexBot.Core.Models
{
    public class MarketInfo
    {
        public string Symbol { get; init; } = string.Empty;
        public string BaseAsset { get; init; } = string.Empty;
        public string QuoteAsset { get; init; } = string.Empty;

        public int StepSize { get; init; }        // تعداد اعشار حجم
        public int TickSize { get; init; }        // تعداد اعشار قیمت
        public decimal MinQty { get; init; }      // حداقل حجم
        public decimal MinNotional { get; init; } // حداقل مبلغ معامله

        public decimal? BidPrice { get; init; }
        public decimal? AskPrice { get; init; }
    }
}
