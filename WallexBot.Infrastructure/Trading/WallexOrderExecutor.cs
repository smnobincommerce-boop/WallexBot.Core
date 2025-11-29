using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using WallexBot.Core.Abstractions;
using WallexBot.Core.Models;

namespace WallexBot.Infrastructure.Trading
{
    public class WallexOrderExecutor
    {
        private readonly IWallexTradingClient _tradingClient;
        private readonly bool _liveTrading;
        private readonly decimal _maxQuotePerTrade;
        private readonly decimal _feeBuffer; // مثلا 0.003 = 0.3%

        public WallexOrderExecutor(
            IWallexTradingClient tradingClient,
            bool liveTrading,
            decimal maxQuotePerTrade,
            decimal feeBuffer = 0.003m)
        {
            _tradingClient = tradingClient;
            _liveTrading = liveTrading;
            _maxQuotePerTrade = maxQuotePerTrade;
            _feeBuffer = feeBuffer;
        }

        public async Task HandleSignalAsync(
            Signal signal,
            IReadOnlyList<MarketInfo> markets,
            IReadOnlyList<WalletBalance>? balances)
        {
            if (signal.Side == TradeSide.Flat)
            {
                Console.WriteLine("    → سیگنال FLAT، سفارشی ارسال نمی‌شود.");
                return;
            }

            var market = markets.FirstOrDefault(m =>
                string.Equals(m.Symbol, signal.Symbol, StringComparison.OrdinalIgnoreCase));

            if (market == null)
            {
                Console.WriteLine($"    ⚠ بازار {signal.Symbol} یافت نشد.");
                return;
            }

            if (signal.TargetPosition == null || signal.TargetPosition <= 0)
            {
                Console.WriteLine("    ⚠ TargetPosition نامعتبر است.");
                return;
            }

            var rawQty = signal.TargetPosition.Value;

            var priceRaw = signal.Side == TradeSide.Buy
                ? (market.AskPrice ?? market.BidPrice)
                : (market.BidPrice ?? market.AskPrice);

            if (priceRaw == null || priceRaw <= 0)
            {
                Console.WriteLine("    ⚠ قیمت بازار نامعتبر است.");
                return;
            }

            var price = RoundByTick(priceRaw.Value, market.TickSize);
            var qty = RoundByStep(rawQty, market.StepSize);

            if (qty <= 0)
            {
                Console.WriteLine("    ⚠ بعد از رُند کردن، حجم صفر شد.");
                return;
            }

            var notional = qty * price;

            if (notional < market.MinNotional)
            {
                Console.WriteLine($"    ⚠ مبلغ {notional} از حداقل {market.MinNotional} کمتر است.");
                return;
            }

            if (_maxQuotePerTrade > 0 && notional > _maxQuotePerTrade)
            {
                Console.WriteLine($"    ⚠ مبلغ {notional} بیشتر از سقف مجاز {_maxQuotePerTrade} است.");
                return;
            }

            if (balances != null)
            {
                if (signal.Side == TradeSide.Buy)
                {
                    var quoteBalance = balances.FirstOrDefault(b =>
                        string.Equals(b.Asset, market.QuoteAsset, StringComparison.OrdinalIgnoreCase));

                    var needed = notional * (1 + _feeBuffer);
                    if (quoteBalance == null || quoteBalance.Free < needed)
                    {
                        Console.WriteLine($"    ⚠ موجودی {market.QuoteAsset} کافی نیست. Free={quoteBalance?.Free ?? 0}, Needed={needed}");
                        return;
                    }
                }
                else if (signal.Side == TradeSide.Sell)
                {
                    var baseBalance = balances.FirstOrDefault(b =>
                        string.Equals(b.Asset, market.BaseAsset, StringComparison.OrdinalIgnoreCase));

                    if (baseBalance == null || baseBalance.Free < qty)
                    {
                        Console.WriteLine($"    ⚠ موجودی {market.BaseAsset} برای فروش کافی نیست. Free={baseBalance?.Free ?? 0}, Needed={qty}");
                        return;
                    }
                }
            }

            var orderRequest = new NewOrderRequest
            {
                Symbol = market.Symbol,
                Side = signal.Side,
                Type = OrderType.Limit,   // برای شروع Limit می‌فرستیم
                Price = price,
                Quantity = qty,
                ClientOrderId = null
            };

            if (!_liveTrading)
            {
                Console.WriteLine($"    → [DRY-RUN] سفارش پیشنهادی: {orderRequest.Symbol} {orderRequest.Side} qty={orderRequest.Quantity} price={orderRequest.Price} notional={notional}");
                return;
            }

            Console.WriteLine("    → ارسال سفارش واقعی به والکس...");
            var result = await _tradingClient.PlaceOrderAsync(orderRequest);
            Console.WriteLine($"    ✅ سفارش ثبت شد: {result}");
        }

        private static decimal RoundByStep(decimal value, int decimals)
        {
            if (decimals < 0) return value;
            var factor = (decimal)Math.Pow(10, decimals);
            return Math.Floor(value * factor) / factor;
        }

        private static decimal RoundByTick(decimal value, int decimals)
        {
            if (decimals < 0) return value;
            var factor = (decimal)Math.Pow(10, decimals);
            return Math.Round(value * factor) / factor;
        }
    }
}
