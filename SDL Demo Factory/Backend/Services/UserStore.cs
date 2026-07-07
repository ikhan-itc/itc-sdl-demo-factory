using Azure;
using Azure.Data.Tables;

namespace DemoFactory.Functions.Services;

public class UserEntity : ITableEntity
{
    public string PartitionKey { get; set; } = "USER";
    public string RowKey { get; set; } = string.Empty; // email (lowercase)
    public string UserId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public bool EmailVerified { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public ETag ETag { get; set; }
    public DateTimeOffset? Timestamp { get; set; }
}

public class VerificationEntity : ITableEntity
{
    public string PartitionKey { get; set; } = "VERIFY";
    public string RowKey { get; set; } = string.Empty; // email (lowercase)
    public string Code { get; set; } = string.Empty;
    public DateTimeOffset ExpiresAt { get; set; }
    public int Attempts { get; set; }
    public ETag ETag { get; set; }
    public DateTimeOffset? Timestamp { get; set; }
}

public class UserStore
{
    private readonly TableClient _users;
    private readonly TableClient _verifications;

    public UserStore()
    {
        var conn = Environment.GetEnvironmentVariable("AzureWebJobsStorage")
                   ?? throw new InvalidOperationException("AzureWebJobsStorage is not configured");
        _users = new TableClient(conn, "users");
        _verifications = new TableClient(conn, "verifications");
        _users.CreateIfNotExists();
        _verifications.CreateIfNotExists();
    }

    private static string Key(string email) => email.Trim().ToLowerInvariant();

    public async Task<UserEntity?> GetUserAsync(string email)
    {
        try
        {
            var r = await _users.GetEntityAsync<UserEntity>("USER", Key(email));
            return r.Value;
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return null;
        }
    }

    public Task UpsertUserAsync(UserEntity user)
    {
        user.PartitionKey = "USER";
        user.RowKey = Key(user.Email);
        return _users.UpsertEntityAsync(user, TableUpdateMode.Replace);
    }

    public Task SetVerificationAsync(string email, string code, TimeSpan ttl)
    {
        var e = new VerificationEntity
        {
            RowKey = Key(email),
            Code = code,
            ExpiresAt = DateTimeOffset.UtcNow.Add(ttl),
            Attempts = 0
        };
        return _verifications.UpsertEntityAsync(e, TableUpdateMode.Replace);
    }

    public async Task<VerificationEntity?> GetVerificationAsync(string email)
    {
        try
        {
            var r = await _verifications.GetEntityAsync<VerificationEntity>("VERIFY", Key(email));
            return r.Value;
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return null;
        }
    }

    public Task UpdateVerificationAsync(VerificationEntity e) =>
        _verifications.UpsertEntityAsync(e, TableUpdateMode.Replace);

    public Task DeleteVerificationAsync(string email) =>
        _verifications.DeleteEntityAsync("VERIFY", Key(email));
}
