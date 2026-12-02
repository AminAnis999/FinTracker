using FinTracker.Models;
using Microsoft.Extensions.Caching.Memory;

namespace FinTracker.Repositories;

public class TransactionRepository : Repository<FinanceTransaction>, ITransactionRepository
{
    private readonly IMemoryCache _cache;
    protected override string TableName => "FinanceTransactions";

    public TransactionRepository(IConfiguration configuration, IMemoryCache cache) : base(configuration)
    {
        _cache = cache;
    }

    public override async Task<List<FinanceTransaction>> GetAllAsync(string ownerId)
    {
        var cacheKey = $"transactions:{ownerId}";
        if (_cache.TryGetValue(cacheKey, out List<FinanceTransaction>? cached) && cached is not null)
            return cached;

        var result = await base.GetAllAsync(ownerId);
        _cache.Set(cacheKey, result, new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2),
            SlidingExpiration = TimeSpan.FromSeconds(45)
        });
        return result;
    }

    public override async Task AddAsync(FinanceTransaction item, string ownerId)
    {
        await base.AddAsync(item, ownerId);
        _cache.Remove($"transactions:{ownerId}");
    }

    public override async Task UpdateAsync(FinanceTransaction item, string ownerId)
    {
        await base.UpdateAsync(item, ownerId);
        _cache.Remove($"transactions:{ownerId}");
    }

    public override async Task DeleteAsync(int id, string ownerId)
    {
        await base.DeleteAsync(id, ownerId);
        _cache.Remove($"transactions:{ownerId}");
    }
}
