using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using WallexBot.Core.Abstractions;
using WallexBot.Core.Models;
using WallexBot.Infrastructure.Candles;

namespace WallexBot.App
{
    internal class BotEngine
    {
        private readonly IWallexMarketDataClient _marketClient;
        private readonly IWallexAccountClient _accountClient;
        private readonly ISignalSource _signalSource;
        private readonly CandleRecorder _candleRecorder;
        private readonly string[] _symbols = Array.Empty<string>();
        private readonly int _loopIntervalMs;
        private readonly Dictionary<string, long> _lastSequenceBySymbol = new();
        private bool _hasPrintedBalance403 = false;

        public BotEngine(
            IWallexMarketDataClient marketClient,
            IWallexAccountClient accountClient,
            ISignalSource signalSource,
            CandleRecorder candleRecorder,
            string[] symbols,
            int loopIntervalSeconds)
        {
            _marketClient = marketClient;
            _accountClient = accountClient;
            _signalSource = signalSource;
            _candleRecorder = candleRecorder;

            _symbols = (symbols != null && symbols.Length > 0)
                ? symbols
                : new[] { "BTCUSDT", "XAUTUSDT" };

            _loopIntervalMs = Math.Max(loopIntervalSeconds, 5) * 1000;
        }

        public async Task RunAsync(CancellationToken cancellationToken)
        {
            Console.WriteLine("🚀 BotEngine started (DRY-RUN). برای توقف Ctrl+C بزنید.");
            Console.WriteLine();

            try
            {
                while (!cancellationToken.IsCancellationRequested)
                {
                    try
                    {
                        // 1) گرفتن وضعیت بازار
                        var markets = await _marketClient.GetMarketsAsync();

                        // ✅ این خط دقیقاً همان‌جایی است که کندل‌ها آپدیت می‌شوند
                        _candleRecorder.OnMarketSnapshot(DateTime.UtcNow, markets);

                        // 2) تلاش برای گرفتن بالانس (اگر IP اجازه بدهد)
                        IReadOnlyList<WalletBalance>? balances = null;
                        try
                        {
                            balances = await _accountClient.GetBalancesAsync();
                        }
                        catch (HttpRequestException httpEx) when (httpEx.Message.Contains("403"))
                        {
                            if (!_hasPrintedBalance403)
                            {
                                Console.WriteLine("⚠ /account/balances روی این IP مجاز نیست (403). بدون بالانس ادامه می‌دهیم.");
                                _hasPrintedBalance403 = true;
                            }
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"⚠ خطا در گرفتن بالانس: {ex.Message}");
                        }

                        // 3) پردازش سیگنال‌ها
                        foreach (var symbol in _symbols)
                        {
                            var signal = await _signalSource.GetLatestSignalAsync(symbol);
                            if (signal == null)
                            {
                                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {symbol}: سیگنال جدیدی یافت نشد.");
                                continue;
                            }

                            if (_lastSequenceBySymbol.TryGetValue(symbol, out var lastSeq)
                                && signal.Sequence <= lastSeq)
                            {
                                // سیگنال تکراری
                                continue;
                            }

                            _lastSequenceBySymbol[symbol] = signal.Sequence;

                            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] سیگنال جدید برای {symbol}:");
                            Console.WriteLine($"    {signal}");
                            Console.WriteLine("    → [DRY-RUN] در فاز بعدی اینجا سفارش ثبت می‌کنیم.");
                            Console.WriteLine();
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"❌ خطای غیرمنتظره در حلقه‌ی ربات: {ex.Message}");
                    }

                    try
                    {
                        await Task.Delay(_loopIntervalMs, cancellationToken);
                    }
                    catch (TaskCanceledException)
                    {
                        // خروج از حلقه
                    }
                }
            }
            finally
            {
                // آخرین کندل نیمه‌تمام را هم داخل فایل بنویس
                _candleRecorder.FlushAll();
                Console.WriteLine("🛑 BotEngine متوقف شد.");
            }
        }
    }
}
