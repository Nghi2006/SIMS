using Microsoft.AspNetCore.Identity;

namespace SIMS.Persistence.CsvStorage;

public class CsvRoleStore : IRoleStore<IdentityRole>
{
    private readonly CsvUnitOfWork _unitOfWork;

    public CsvRoleStore(CsvUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public void Dispose()
    {
        // Lifecycle is managed by the DI container
    }

    public async Task<IdentityResult> CreateAsync(IdentityRole role, CancellationToken cancellationToken)
    {
        var roles = await _unitOfWork.GetTableAsync<IdentityRole>();
        if (string.IsNullOrWhiteSpace(role.Id))
            role.Id = Guid.NewGuid().ToString();

        roles.Add(role);
        _unitOfWork.MarkDirty<IdentityRole>();
        await _unitOfWork.CompleteAsync();
        return IdentityResult.Success;
    }

    public async Task<IdentityResult> UpdateAsync(IdentityRole role, CancellationToken cancellationToken)
    {
        var roles = await _unitOfWork.GetTableAsync<IdentityRole>();
        var index = roles.FindIndex(r => r.Id == role.Id);
        if (index >= 0)
            roles[index] = role;
        else
            roles.Add(role);

        _unitOfWork.MarkDirty<IdentityRole>();
        await _unitOfWork.CompleteAsync();
        return IdentityResult.Success;
    }

    public async Task<IdentityResult> DeleteAsync(IdentityRole role, CancellationToken cancellationToken)
    {
        var roles = await _unitOfWork.GetTableAsync<IdentityRole>();
        roles.RemoveAll(r => r.Id == role.Id);
        _unitOfWork.MarkDirty<IdentityRole>();
        await _unitOfWork.CompleteAsync();
        return IdentityResult.Success;
    }

    public Task<string> GetRoleIdAsync(IdentityRole role, CancellationToken cancellationToken)
        => Task.FromResult(role.Id);

    public Task<string?> GetRoleNameAsync(IdentityRole role, CancellationToken cancellationToken)
        => Task.FromResult(role.Name);

    public Task SetRoleNameAsync(IdentityRole role, string? roleName, CancellationToken cancellationToken)
    {
        role.Name = roleName;
        return Task.CompletedTask;
    }

    public Task<string?> GetNormalizedRoleNameAsync(IdentityRole role, CancellationToken cancellationToken)
        => Task.FromResult(role.NormalizedName);

    public Task SetNormalizedRoleNameAsync(IdentityRole role, string? normalizedName, CancellationToken cancellationToken)
    {
        role.NormalizedName = normalizedName;
        return Task.CompletedTask;
    }

    public async Task<IdentityRole?> FindByIdAsync(string roleId, CancellationToken cancellationToken)
    {
        var roles = await _unitOfWork.GetTableAsync<IdentityRole>();
        return roles.FirstOrDefault(r => r.Id == roleId);
    }

    public async Task<IdentityRole?> FindByNameAsync(string normalizedRoleName, CancellationToken cancellationToken)
    {
        var roles = await _unitOfWork.GetTableAsync<IdentityRole>();
        return roles.FirstOrDefault(r =>
            string.Equals(r.NormalizedName, normalizedRoleName, StringComparison.OrdinalIgnoreCase));
    }
}