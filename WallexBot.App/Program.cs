using System;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using WallexBot.Core.Abstractions;
using WallexBot.Infrastructure.Candles;
using WallexBot.Infrastructure.Signals;
using WallexBot.Infrastructure.Wallex;



namespace WallexBot.App
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            Console.WriteLine("=== WallexBot – Phase 2 (Signals + BotEngine, DRY-RUN) ===");
            Console.WriteLine();

            var settings = LoadAppSettings();

            if (settings.Wallex is null || string.IsNullOrWhiteSpace(settings.Wallex.ApiKey))
            {
                Console.WriteLine("⚠ ApiKey در appsettings.json تنظیم نشده است.");
                WaitForKey();
                return;
            }

            var wallexOptions = new WallexApiOptions
            {
                BaseUrl = string.IsNullOrWhiteSpace(settings.Wallex.BaseUrl)
                    ? "https://api.wallex.ir"
                    : settings.Wallex.BaseUrl!,
                ApiKey = settings.Wallex.ApiKey
            };

            var botSettings = settings.Bot ?? new BotSettings();
            if (botSettings.Symbols.Length == 0)
                botSettings.Symbols = new[] { "BTCUSDT", "XAUTUSDT" };

            Console.WriteLine($"نمادها: {string.Join(", ", botSettings.Symbols)}");
            Console.WriteLine($"فایل سیگنال: {botSettings.SignalFilePath}");
            Console.WriteLine($"فولدر کندل‌ها: {botSettings.CandleFolder}");
            Console.WriteLine($"فاصله حلقه‌ها: {botSettings.LoopIntervalSeconds} ثانیه");
            Console.WriteLine();



            using var wallexClient = new WallexApiClient(wallexOptions);
            IWallexMarketDataClient marketClient = wallexClient;
            IWallexAccountClient accountClient = wallexClient;

            // فولدر RL را از تنظیمات می‌خوانیم؛ اگر null بود یک مقدار پیش‌فرض می‌گذاریم
            var rlFolder = settings.RL?.Folder;
            if (string.IsNullOrWhiteSpace(rlFolder))
                rlFolder = "RL_Data";

            ISignalSource signalSource = new RlCsvSignalSource(rlFolder);

            var candleRecorder = new CandleRecorder(
                botSettings.Symbols,
                botSettings.CandleFolder);

            var engine = new BotEngine(
                marketClient,
                accountClient,
                signalSource,
                candleRecorder,
                botSettings.Symbols,
                botSettings.LoopIntervalSeconds);




            using var cts = new CancellationTokenSource();

            Console.CancelKeyPress += (sender, eventArgs) =>
            {
                Console.WriteLine("در حال توقف ربات...");
                eventArgs.Cancel = true;
                cts.Cancel();
            };

            await engine.RunAsync(cts.Token);

            WaitForKey();
        }

        private static void WaitForKey()
        {
            Console.WriteLine();
            Console.WriteLine("Press any key to close this window . . .");
            Console.ReadKey();
        }

        // ---- خواندن appsettings.json ----

        private static AppSettings LoadAppSettings()
        {
            const string fileName = "appsettings.json";

            if (!File.Exists(fileName))
            {
                Console.WriteLine($"⚠ فایل {fileName} پیدا نشد. از تنظیمات پیش‌فرض استفاده می‌شود.");
                return new AppSettings();
            }

            try
            {
                var json = File.ReadAllText(fileName);

                var settings = JsonSerializer.Deserialize<AppSettings>(
                    json,
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });

                return settings ?? new AppSettings();
            }
            catch (Exception ex)
            {
                Console.WriteLine("❌ خطا در خواندن appsettings.json:");
                Console.WriteLine(ex.Message);
                return new AppSettings();
            }
        }
    }

    // ===== مدل تنظیمات =====

    public class AppSettings
    {
        public WallexSettings? Wallex { get; set; }
        public BotSettings? Bot { get; set; }
        public RlSettings? RL { get; set; }
    }

    public class WallexSettings
    {
        public string? BaseUrl { get; set; }
        public string ApiKey { get; set; } = string.Empty;
    }

    public class BotSettings
    {
        public string[] Symbols { get; set; } = Array.Empty<string>();
        public string SignalFilePath { get; set; } = "signals.csv";
        public string CandleFolder { get; set; } = "candles";
        public int LoopIntervalSeconds { get; set; } = 30;
    }

    public class RlSettings
    {
        /// <summary>مسیر فولدری که فایل‌های خروجی RL در آن هستند.</summary>
        public string Folder { get; set; } = "RL_Data";
    }


}
