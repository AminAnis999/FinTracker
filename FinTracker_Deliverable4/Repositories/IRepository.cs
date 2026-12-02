namespace FinTracker.Repositories;

// Generic, owner-scoped CRUD contract. ownerId is required to keep each user's data isolated.
public interface IRepository<T> where T : class
{
    Task<List<T>> GetAllAsync(string ownerId);
    Task<T?> GetByIdAsync(int id, string ownerId);
    Task AddAsync(T item, string ownerId);
    Task UpdateAsync(T item, string ownerId);
    Task DeleteAsync(int id, string ownerId);
}
