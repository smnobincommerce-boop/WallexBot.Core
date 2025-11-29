using System;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using WallexBot.Core.Abstractions;
using WallexBot.Core.Models;

namespace WallexBot.Infrastructure.Signals
{
    /// <summary>
    /// منبع سیگنال بر اساس خروجی RL در فولدر مشخص.
    /// برای هر نماد، فایل {symbol}_actions_RL.csv را می‌خواند
    /// و آخرین خط معتبر را به صورت Signal برمی‌گرداند.
    /// </summary>
    public sealed class RlCsvSignalSource : ISignalSource
    {
        private readonly string _folder;

        public RlCsvSignalSource(string folder)
        {
            _folder = string.IsNullOrWhiteSpace(folder)
                ? "RL_Data"
                : folder;
        }

        public Task<Signal?> GetLatestSignalAsync(string symbol)
        {
            if (string.IsNullOrWhiteSpace(symbol))
                return Task.FromResult<Signal?>(null);

            var fileName = $"{symbol}_actions_RL.csv";
            var path = Path.Combine(_folder, fileName);

            if (!File.Exists(path))
                return Task.FromResult<Signal?>(null);

            try
            {
                var allLines = File.ReadAllLines(path);
                if (allLines.Length <= 1) // فقط هدر
                    return Task.FromResult<Signal?>(null);

                var lastLine = allLines[^1].Trim();
                if (string.IsNullOrWhiteSpace(lastLine))
                    return Task.FromResult<Signal?>(null);

                var parts = lastLine.Split(',');

                if (parts.Length < 8)
                    return Task.FromResult<Signal?>(null);

                // مطابق هدر:
                // time,symbol,side,target_position,entry_price,stop_loss,take_profit,sequence,strategy

                var timeText = parts[0].Trim();
                var symText = parts[1].Trim();
                var sideText = parts[2].Trim().ToUpperInvariant();
                var qtyText = parts[3].Trim();
                var slText = parts[5].Trim();
                var tpText = parts[6].Trim();
                var seqText = parts[7].Trim();
                var stratText = parts.Length > 8 ? parts[8].Trim() : "";

                if (!string.Equals(symText, symbol, StringComparison.OrdinalIgnoreCase))
                {
                    // اگر نماد داخل فایل با نام فایل جور نبود، بهتر است نادیده بگیریم
                    return Task.FromResult<Signal?>(null);
                }

                var side = sideText switch
                {
                    "BUY" => TradeSide.Buy,
                    "SELL" => TradeSide.Sell,
                    "FLAT" => TradeSide.Flat,
                    _ => TradeSide.Flat
                };

                DateTime generatedAt;
                if (!DateTime.TryParse(
                        timeText,
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                        out generatedAt))
                {
                    generatedAt = DateTime.UtcNow;
                }

                decimal? targetPosition = ParseNullableDecimal(qtyText);
                decimal? stopLoss = ParseNullableDecimal(slText);
                decimal? takeProfit = ParseNullableDecimal(tpText);
                long sequence = ParseLong(seqText);

                var signal = new Signal
                {
                    Symbol = symText.ToUpperInvariant(),
                    Side = side,
                    TargetPosition = targetPosition,
                    StopLoss = stopLoss,
                    TakeProfit = takeProfit,
                    GeneratedAt = generatedAt,
                    Sequence = sequence,
                    StrategyName = stratText
                };

                return Task.FromResult<Signal?>(signal);
            }
            catch
            {
                // اگر هر خطایی در پارس رخ دهد، فعلاً سیگنالی نمی‌دهیم
                return Task.FromResult<Signal?>(null);
            }
        }

        private static decimal? ParseNullableDecimal(string text)
        {
            text = text.Trim();
            if (string.IsNullOrEmpty(text))
                return null;

            if (decimal.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out var d))
                return d;

            return null;
        }

        private static long ParseLong(string text)
        {
            text = text.Trim();
            if (long.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out var n))
                return n;
            return 0;
        }
    }
}
