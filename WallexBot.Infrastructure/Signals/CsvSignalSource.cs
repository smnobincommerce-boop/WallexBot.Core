using System;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using WallexBot.Core.Abstractions;
using WallexBot.Core.Models;

namespace WallexBot.Infrastructure.Signals
{
    /// <summary>
    /// منبع سیگنال بر اساس فایل CSV.
    /// آخرین خط معتبر برای Symbol داده‌شده را برمی‌گرداند.
    /// </summary>
    public class CsvSignalSource : ISignalSource
    {
        private readonly string _filePath;

        public CsvSignalSource(string filePath)
        {
            _filePath = filePath ?? throw new ArgumentNullException(nameof(filePath));
        }

        public Task<Signal?> GetLatestSignalAsync(string symbol)
        {
            if (!File.Exists(_filePath))
                return Task.FromResult<Signal?>(null);

            try
            {
                var allLines = File.ReadAllLines(_filePath);
                if (allLines.Length <= 1)
                    return Task.FromResult<Signal?>(null);

                // خط اول هدر است
                for (int i = allLines.Length - 1; i >= 1; i--)
                {
                    var line = allLines[i].Trim();
                    if (string.IsNullOrWhiteSpace(line))
                        continue;

                    var parts = line.Split(',');
                    if (parts.Length < 7)
                        continue;

                    var lineSymbol = parts[0].Trim();
                    if (!string.Equals(lineSymbol, symbol, StringComparison.OrdinalIgnoreCase))
                        continue;

                    var sideText = parts[1].Trim().ToUpperInvariant();
                    var side = sideText switch
                    {
                        "BUY" => TradeSide.Buy,
                        "SELL" => TradeSide.Sell,
                        "FLAT" => TradeSide.Flat,
                        _ => TradeSide.Flat
                    };

                    decimal? targetPosition = ParseNullableDecimal(parts[2]);
                    decimal? stopLoss = ParseNullableDecimal(parts[3]);
                    decimal? takeProfit = ParseNullableDecimal(parts[4]);
                    DateTime generatedAt = ParseDateTime(parts[5]);
                    long sequence = ParseLong(parts[6]);
                    string strategy = parts.Length > 7 ? parts[7].Trim() : string.Empty;

                    var signal = new Signal
                    {
                        Symbol = lineSymbol.ToUpperInvariant(),
                        Side = side,
                        TargetPosition = targetPosition,
                        StopLoss = stopLoss,
                        TakeProfit = takeProfit,
                        GeneratedAt = generatedAt,
                        Sequence = sequence,
                        StrategyName = strategy
                    };

                    return Task.FromResult<Signal?>(signal);
                }
            }
            catch
            {
                // فعلا در فاز ۲، اگر خطایی در خواندن فایل بود، سیگنال نمی‌دهیم
                return Task.FromResult<Signal?>(null);
            }

            return Task.FromResult<Signal?>(null);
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

        private static DateTime ParseDateTime(string text)
        {
            text = text.Trim();
            if (DateTime.TryParse(text, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out var dt))
            {
                return dt;
            }

            return DateTime.UtcNow;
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
