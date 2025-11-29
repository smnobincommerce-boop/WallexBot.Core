using System;
using System.Collections.Generic;
using System.IO;
using WallexBot.Core.Models;

namespace WallexBot.Infrastructure.Candles
{
    /// <summary>
    /// از روی snapshot بازارها (GetMarketsAsync) کندل ۱ دقیقه‌ای می‌سازد
    /// و برای هر symbol در یک فایل CSV جداگانه ذخیره می‌کند.
    /// </summary>
    public class CandleRecorder
    {
        private readonly HashSet<string> _symbols;
        private readonly string _folder;
        private readonly Dictionary<string, CurrentCandle> _current;

        private sealed class CurrentCandle
        {
            public DateTime OpenTimeUtc;
            public decimal Open;
            public decimal High;
            public decimal Low;
            public decimal Close;
        }

        public CandleRecorder(IEnumerable<string> symbols, string folder)
        {
            _symbols = new HashSet<string>(
                symbols ?? Array.Empty<string>(),
                StringComparer.OrdinalIgnoreCase);

            _folder = string.IsNullOrWhiteSpace(folder) ? "candles" : folder;

            Directory.CreateDirectory(_folder);

            _current = new Dictionary<string, CurrentCandle>(
                StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// هر بار که snapshot جدید از بازارها داری، این متد را صدا بزن.
        /// </summary>
        public void OnMarketSnapshot(DateTime nowUtc, IReadOnlyList<MarketInfo> markets)
        {
            if (markets == null || markets.Count == 0)
                return;

            // ابتدای دقیقه‌ی جاری
            var minuteStart = new DateTime(
                nowUtc.Year, nowUtc.Month, nowUtc.Day,
                nowUtc.Hour, nowUtc.Minute, 0, DateTimeKind.Utc);

            foreach (var m in markets)
            {
                if (!_symbols.Contains(m.Symbol))
                    continue;

                // یک قیمت نماینده: نیمه‌ی bid/ask اگر هر دو باشند، وگرنه هر کدام که در دسترس است
                decimal? priceNullable;

                if (m.BidPrice.HasValue && m.AskPrice.HasValue)
                    priceNullable = (m.BidPrice.Value + m.AskPrice.Value) / 2m;
                else
                    priceNullable = m.BidPrice ?? m.AskPrice;

                if (priceNullable == null || priceNullable <= 0)
                    continue;

                var price = priceNullable.Value;

                if (!_current.TryGetValue(m.Symbol, out var c))
                {
                    // اولین تیک این دقیقه
                    c = new CurrentCandle
                    {
                        OpenTimeUtc = minuteStart,
                        Open = price,
                        High = price,
                        Low = price,
                        Close = price
                    };
                    _current[m.Symbol] = c;
                }
                else if (c.OpenTimeUtc != minuteStart)
                {
                    // دقیقه عوض شده → کندل قبلی را flush کن و یک کندل جدید بساز
                    Flush(m.Symbol, c);

                    c = new CurrentCandle
                    {
                        OpenTimeUtc = minuteStart,
                        Open = price,
                        High = price,
                        Low = price,
                        Close = price
                    };
                    _current[m.Symbol] = c;
                }
                else
                {
                    // هنوز داخل همان دقیقه هستیم → High/Low/Close را آپدیت کن
                    if (price > c.High) c.High = price;
                    if (price < c.Low) c.Low = price;
                    c.Close = price;
                }
            }
        }

        /// <summary>
        /// وقتی برنامه در حال بسته شدن است، این را صدا بزن تا آخرین کندل نیمه‌تمام هم ذخیره شود.
        /// </summary>
        public void FlushAll()
        {
            foreach (var kv in _current)
                Flush(kv.Key, kv.Value);

            _current.Clear();
        }

        private void Flush(string symbol, CurrentCandle c)
        {
            var path = Path.Combine(_folder, $"{symbol}_1m.csv");
            var fileExists = File.Exists(path);

            using var sw = new StreamWriter(path, append: true);

            if (!fileExists)
            {
                sw.WriteLine("open_time_utc,open,high,low,close");
            }

            sw.WriteLine($"{c.OpenTimeUtc:O},{c.Open},{c.High},{c.Low},{c.Close}");
        }
    }
}
