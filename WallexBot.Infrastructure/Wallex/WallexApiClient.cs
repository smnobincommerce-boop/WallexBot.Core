using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using WallexBot.Core.Abstractions;
using WallexBot.Core.Models;



namespace WallexBot.Infrastructure.Wallex
{
    /// <summary>
    /// کلاینت ساده برای بازار و بالانس والکس (فاز ۱).
    /// </summary>
    public class WallexApiClient :
     IWallexMarketDataClient,
     IWallexAccountClient,
     IWallexTradingClient,
     IDisposable
    {
        private readonly HttpClient _httpClient;
        private readonly JsonSerializerOptions _jsonOptions;

        public WallexApiClient(WallexApiOptions options)
        {
            if (string.IsNullOrWhiteSpace(options.BaseUrl))
                throw new ArgumentException("BaseUrl is required", nameof(options));

            _httpClient = new HttpClient
            {
                BaseAddress = new Uri(options.BaseUrl, UriKind.Absolute)
            };

            if (!string.IsNullOrWhiteSpace(options.ApiKey))
            {
                // هدر احراز هویت والکس
                _httpClient.DefaultRequestHeaders.Add("X-API-Key", options.ApiKey);
            }

            _jsonOptions = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };
        }

        // ---------- بازارها ----------

        public async Task<IReadOnlyList<MarketInfo>> GetMarketsAsync()
        {
            using var response = await _httpClient.GetAsync("/v1/markets");
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();

            var wrapper =
                JsonSerializer.Deserialize<WallexResponse<MarketsResult>>(json, _jsonOptions)
                ?? throw new InvalidOperationException("Unable to parse markets response");

            if (!wrapper.Success)
                throw new InvalidOperationException($"Wallex markets request failed: {wrapper.Message}");

            var result = new List<MarketInfo>();

            if (wrapper.Result?.Symbols == null)
                return result;

            foreach (var kvp in wrapper.Result.Symbols)
            {
                var m = kvp.Value;

                decimal? bid = TryParseDecimal(m.Stats?.BidPrice);
                decimal? ask = TryParseDecimal(m.Stats?.AskPrice);

                result.Add(new MarketInfo
                {
                    Symbol = m.Symbol,
                    BaseAsset = m.BaseAsset,
                    QuoteAsset = m.QuoteAsset,
                    StepSize = m.StepSize,
                    TickSize = m.TickSize,
                    MinQty = m.MinQty,
                    MinNotional = m.MinNotional,
                    BidPrice = bid,
                    AskPrice = ask
                });
            }

            return result;
        }

        // ---------- بالانس کیف پول ----------

        public async Task<IReadOnlyList<WalletBalance>> GetBalancesAsync()
        {
            using var response = await _httpClient.GetAsync("/v1/account/balances");
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();

            var wrapper =
                JsonSerializer.Deserialize<WallexResponse<BalancesResult>>(json, _jsonOptions)
                ?? throw new InvalidOperationException("Unable to parse balances response");

            if (!wrapper.Success)
                throw new InvalidOperationException($"Wallex balances request failed: {wrapper.Message}");

            var result = new List<WalletBalance>();

            if (wrapper.Result?.Balances == null)
                return result;

            foreach (var kvp in wrapper.Result.Balances)
            {
                var b = kvp.Value;

                result.Add(new WalletBalance
                {
                    Asset = b.Asset,
                    FaName = b.FaName,
                    IsFiat = b.Fiat,
                    Free = ParseDecimal(b.Value),
                    Locked = ParseDecimal(b.Locked)
                });
            }

            return result;
        }

        // ---------- ثبت سفارش ----------

        public async Task<NewOrderResult> PlaceOrderAsync(NewOrderRequest request)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (request.Quantity <= 0) throw new ArgumentException("Quantity must be > 0");

            var url = "/v1/account/orders";

            var body = new
            {
                symbol = request.Symbol,
                type = request.Type == OrderType.Market ? "MARKET" : "LIMIT",
                side = request.Side == TradeSide.Buy ? "BUY" :
                         request.Side == TradeSide.Sell ? "SELL" : "BUY",
                price = request.Price.ToString("0.################", CultureInfo.InvariantCulture),
                quantity = request.Quantity.ToString("0.################", CultureInfo.InvariantCulture),
                client_id = string.IsNullOrWhiteSpace(request.ClientOrderId)
                    ? null
                    : request.ClientOrderId
            };

            var jsonBody = JsonSerializer.Serialize(body, _jsonOptions);
            using var content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

            using var response = await _httpClient.PostAsync(url, content);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync();

            var wrapper =
                JsonSerializer.Deserialize<WallexResponse<OrderResultDto>>(json, _jsonOptions)
                ?? throw new InvalidOperationException("Unable to parse order response");

            if (!wrapper.Success || wrapper.Result == null)
                throw new InvalidOperationException($"Wallex order failed: {wrapper.Message}");

            var r = wrapper.Result;

            return new NewOrderResult
            {
                Symbol = r.Symbol,
                Type = r.Type == "MARKET" ? OrderType.Market : OrderType.Limit,
                Side = r.Side == "SELL" ? TradeSide.Sell : TradeSide.Buy,
                Price = ParseDecimal(r.Price),
                OriginalQuantity = ParseDecimal(r.OrigQty),
                OriginalSum = ParseDecimal(r.OrigSum),
                ExecutedQuantity = ParseDecimal(r.ExecutedQty),
                ExecutedSum = ParseDecimal(r.ExecutedSum),
                ExecutedPercent = (decimal)r.ExecutedPercent,
                Status = r.Status ?? string.Empty,
                Active = r.Active,
                ClientOrderId = r.ClientOrderId ?? string.Empty,
                CreatedAt = r.CreatedAt
            };
        }


        // ---------- ابزارک‌های داخلی ----------

        private static decimal ParseDecimal(string? value)
        {
            if (decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out var d))
                return d;
            return 0m;
        }

        private static decimal? TryParseDecimal(string? value)
        {
            if (decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out var d))
                return d;
            return null;
        }

        public void Dispose()
        {
            _httpClient.Dispose();
        }

        // ---------- DTOهای داخلی مطابق JSON والکس ----------
        private class OrderResultDto
        {
            public string Symbol { get; set; } = string.Empty;
            public string Type { get; set; } = string.Empty;
            public string Side { get; set; } = string.Empty;

            public string Price { get; set; } = "0";
            public string OrigQty { get; set; } = "0";
            public string OrigSum { get; set; } = "0";

            public string ExecutedPrice { get; set; } = "0";
            public string ExecutedQty { get; set; } = "0";
            public string ExecutedSum { get; set; } = "0";

            public double ExecutedPercent { get; set; }
            public string? Status { get; set; }
            public bool Active { get; set; }
            public string? ClientOrderId { get; set; }
            public DateTime CreatedAt { get; set; }
        }


        private class WallexResponse<T>
        {
            public bool Success { get; set; }
            public string? Message { get; set; }
            public T? Result { get; set; }
        }

        private class MarketsResult
        {
            public Dictionary<string, MarketSymbol> Symbols { get; set; } = new();
        }

        private class MarketSymbol
        {
            public string Symbol { get; set; } = string.Empty;
            public string BaseAsset { get; set; } = string.Empty;
            public int BaseAssetPrecision { get; set; }
            public string QuoteAsset { get; set; } = string.Empty;
            public int QuoteAssetPrecision { get; set; }
            public string FaName { get; set; } = string.Empty;
            public string FaBaseAsset { get; set; } = string.Empty;
            public string FaQuoteAsset { get; set; } = string.Empty;
            public int StepSize { get; set; }
            public int TickSize { get; set; }
            public decimal MinQty { get; set; }
            public decimal MinNotional { get; set; }
            public MarketStats? Stats { get; set; }
        }

        private class MarketStats
        {
            [JsonPropertyName("bidPrice")]
            public string? BidPrice { get; set; }

            [JsonPropertyName("askPrice")]
            public string? AskPrice { get; set; }
        }

        private class BalancesResult
        {
            public Dictionary<string, BalanceItem> Balances { get; set; } = new();
        }

        private class BalanceItem
        {
            public string Asset { get; set; } = string.Empty;
            public string FaName { get; set; } = string.Empty;
            public bool Fiat { get; set; }
            public string Value { get; set; } = "0";
            public string Locked { get; set; } = "0";
        }
    }
}
