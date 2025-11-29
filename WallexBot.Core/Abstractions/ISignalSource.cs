using System.Threading.Tasks;
using WallexBot.Core.Models;

namespace WallexBot.Core.Abstractions
{
    public interface ISignalSource
    {
        /// <summary>
        /// آخرین سیگنال معتبر برای نماد داده‌شده را برمی‌گرداند (یا null اگر سیگنالی نبود).
        /// </summary>
        Task<Signal?> GetLatestSignalAsync(string symbol);
    }
}
