using System.Collections.Generic;
using System.Threading.Tasks;
using WallexBot.Core.Models;

namespace WallexBot.Core.Abstractions
{
    public interface IWallexMarketDataClient
    {
        Task<IReadOnlyList<MarketInfo>> GetMarketsAsync();
    }

    public interface IWallexAccountClient
    {
        Task<IReadOnlyList<WalletBalance>> GetBalancesAsync();
    }
}
