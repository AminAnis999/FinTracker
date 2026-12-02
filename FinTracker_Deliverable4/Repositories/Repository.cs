using System.Reflection;
using Dapper;
using Microsoft.Data.SqlClient;

namespace FinTracker.Repositories;

// Reusable Dapper implementation. Derived repositories supply a fixed table name.
// The table name is never accepted from a request, and all operations are owner-scoped.
public abstract class Repository<T> : IRepository<T> where T : class
{
    private readonly string _connectionString;
    protected abstract string TableName { get; }
    protected virtual string OwnerColumn => "UserId";

    protected Repository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' was not found.");
    }

    private static PropertyInfo[] DataProperties => typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance)
        .Where(p => p.CanRead && p.CanWrite && p.Name != "Id" && p.Name != "UserId")
        .ToArray();

    private static string SelectColumns => string.Join(", ", new[] { "Id" }.Concat(DataProperties.Select(p => p.Name)));

    public virtual async Task<List<T>> GetAllAsync(string ownerId)
    {
        var sql = $"SELECT {SelectColumns} FROM {TableName} WHERE {OwnerColumn} = @OwnerId ORDER BY Id DESC;";
        await using var connection = new SqlConnection(_connectionString);
        var rows = await connection.QueryAsync<T>(sql, new { OwnerId = ownerId });
        return rows.ToList();
    }

    public virtual async Task<T?> GetByIdAsync(int id, string ownerId)
    {
        var sql = $"SELECT {SelectColumns} FROM {TableName} WHERE Id = @Id AND {OwnerColumn} = @OwnerId;";
        await using var connection = new SqlConnection(_connectionString);
        return await connection.QuerySingleOrDefaultAsync<T>(sql, new { Id = id, OwnerId = ownerId });
    }

    public virtual async Task AddAsync(T item, string ownerId)
    {
        var columns = DataProperties.Select(p => p.Name).Append(OwnerColumn).ToArray();
        var values = DataProperties.Select(p => "@" + p.Name).Append("@OwnerId").ToArray();
        var sql = $"INSERT INTO {TableName} ({string.Join(", ", columns)}) VALUES ({string.Join(", ", values)});";
        var parameters = new DynamicParameters(item);
        parameters.Add("OwnerId", ownerId);
        await using var connection = new SqlConnection(_connectionString);
        await connection.ExecuteAsync(sql, parameters);
    }

    public virtual async Task UpdateAsync(T item, string ownerId)
    {
        var id = typeof(T).GetProperty("Id")?.GetValue(item)
            ?? throw new InvalidOperationException($"{typeof(T).Name} must have an Id property.");
        var assignments = DataProperties.Select(p => $"{p.Name} = @{p.Name}");
        var sql = $"UPDATE {TableName} SET {string.Join(", ", assignments)} WHERE Id = @Id AND {OwnerColumn} = @OwnerId;";
        var parameters = new DynamicParameters();
        foreach (var property in DataProperties)
            parameters.Add(property.Name, property.GetValue(item));
        parameters.Add("Id", id);
        parameters.Add("OwnerId", ownerId);
        await using var connection = new SqlConnection(_connectionString);
        await connection.ExecuteAsync(sql, parameters);
    }

    public virtual async Task DeleteAsync(int id, string ownerId)
    {
        var sql = $"DELETE FROM {TableName} WHERE Id = @Id AND {OwnerColumn} = @OwnerId;";
        await using var connection = new SqlConnection(_connectionString);
        await connection.ExecuteAsync(sql, new { Id = id, OwnerId = ownerId });
    }
}
