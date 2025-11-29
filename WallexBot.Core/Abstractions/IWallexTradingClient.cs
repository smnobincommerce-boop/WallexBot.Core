using System.Threading.Tasks;
using WallexBot.Core.Models;

namespace WallexBot.Core.Abstractions
{
    public interface IWallexTradingClient
    {
        Task<NewOrderResult> PlaceOrderAsync(NewOrderRequest request);
    }
}
