using Microsoft.AspNetCore.Identity;
using SIMS.Domain.Entities;

namespace SIMS.Persistence.CsvStorage;

public class CsvUserStore :
    IUserStore<AppUser>,
    IUserPasswordStore<AppUser>,
    IUserEmailStore<AppUser>,
    IUserRoleStore<AppUser>,
    IUserLockoutStore<AppUser>,
    IUserPhoneNumberStore<AppUser>,
    IUserSecurityStampStore<AppUser>
{
    private readonly CsvUnitOfWork _unitOfWork;

    public CsvUserStore(CsvUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public void Dispose()
    {
        // Lifecycle is managed by the DI container
    }

    // ===== IUserStore<AppUser> =====
    public Task<string> GetUserIdAsync(AppUser user, CancellationToken cancellationToken)
        => Task.FromResult(user.Id);

    public Task<string?> GetUserNameAsync(AppUser user, CancellationToken cancellationToken)
        => Task.FromResult(user.UserName);

    public Task SetUserNameAsync(AppUser user, string? userName, CancellationToken cancellationToken)
    {
        user.UserName = userName;
        return Task.CompletedTask;
    }

    public Task<string?> GetNormalizedUserNameAsync(AppUser user, CancellationToken cancellationToken)
        => Task.FromResult(user.NormalizedUserName);

    public Task SetNormalizedUserNameAsync(AppUser user, string? normalizedName, CancellationToken cancellationToken)
    {
        user.NormalizedUserName = normalizedName;
        return Task.CompletedTask;
    }

    public async Task<IdentityResult> CreateAsync(AppUser user, CancellationToken cancellationToken)
    {
        var users = await _unitOfWork.GetTableAsync<AppUser>();
        if (string.IsNullOrWhiteSpace(user.Id))
            user.Id = Guid.NewGuid().ToString();

        users.Add(user);
        _unitOfWork.MarkDirty<AppUser>();
        await _unitOfWork.CompleteAsync();
        return IdentityResult.Success;
    }

    public async Task<IdentityResult> UpdateAsync(AppUser user, CancellationToken cancellationToken)
    {
        var users = await _unitOfWork.GetTableAsync<AppUser>();
        var index = users.FindIndex(u => u.Id == user.Id);
        if (index >= 0)
            users[index] = user;
        else
            users.Add(user);

        _unitOfWork.MarkDirty<AppUser>();
        await _unitOfWork.CompleteAsync();
        return IdentityResult.Success;
    }

    public async Task<IdentityResult> DeleteAsync(AppUser user, CancellationToken cancellationToken)
    {
        var users = await _unitOfWork.GetTableAsync<AppUser>();
        users.RemoveAll(u => u.Id == user.Id);
        _unitOfWork.MarkDirty<AppUser>();

        var userRoles = await _unitOfWork.GetTableAsync<IdentityUserRole<string>>();
        if (userRoles.RemoveAll(ur => ur.UserId == user.Id) > 0)
            _unitOfWork.MarkDirty<IdentityUserRole<string>>();

        await _unitOfWork.CompleteAsync();
        return IdentityResult.Success;
    }

    public async Task<AppUser?> FindByIdAsync(string userId, CancellationToken cancellationToken)
    {
        var users = await _unitOfWork.GetTableAsync<AppUser>();
        return users.FirstOrDefault(u => u.Id == userId);
    }

    public async Task<AppUser?> FindByNameAsync(string normalizedUserName, CancellationToken cancellationToken)
    {
        var users = await _unitOfWork.GetTableAsync<AppUser>();
        return users.FirstOrDefault(u =>
            string.Equals(u.NormalizedUserName, normalizedUserName, StringComparison.OrdinalIgnoreCase));
    }

    // ===== IUserPasswordStore<AppUser> =====
    public Task SetPasswordHashAsync(AppUser user, string? passwordHash, CancellationToken cancellationToken)
    {
        user.PasswordHash = passwordHash;
        return Task.CompletedTask;
    }

    public Task<string?> GetPasswordHashAsync(AppUser user, CancellationToken cancellationToken)
        => Task.FromResult(user.PasswordHash);

    public Task<bool> HasPasswordAsync(AppUser user, CancellationToken cancellationToken)
        => Task.FromResult(!string.IsNullOrEmpty(user.PasswordHash));

    // ===== IUserEmailStore<AppUser> =====
    public Task SetEmailAsync(AppUser user, string? email, CancellationToken cancellationToken)
    {
        user.Email = email;
        return Task.CompletedTask;
    }

    public Task<string?> GetEmailAsync(AppUser user, CancellationToken cancellationToken)
        => Task.FromResult(user.Email);

    public Task<bool> GetEmailConfirmedAsync(AppUser user, CancellationToken cancellationToken)
        => Task.FromResult(user.EmailConfirmed);

    public Task SetEmailConfirmedAsync(AppUser user, bool confirmed, CancellationToken cancellationToken)
    {
        user.EmailConfirmed = confirmed;
        return Task.CompletedTask;
    }

    public async Task<AppUser?> FindByEmailAsync(string normalizedEmail, CancellationToken cancellationToken)
    {
        var users = await _unitOfWork.GetTableAsync<AppUser>();
        return users.FirstOrDefault(u =>
            string.Equals(u.NormalizedEmail, normalizedEmail, StringComparison.OrdinalIgnoreCase));
    }

    public Task<string?> GetNormalizedEmailAsync(AppUser user, CancellationToken cancellationToken)
        => Task.FromResult(user.NormalizedEmail);

    public Task SetNormalizedEmailAsync(AppUser user, string? normalizedEmail, CancellationToken cancellationToken)
    {
        user.NormalizedEmail = normalizedEmail;
        return Task.CompletedTask;
    }

    // ===== IUserRoleStore<AppUser> =====
    public async Task AddToRoleAsync(AppUser user, string roleName, CancellationToken cancellationToken)
    {
        var roles = await _unitOfWork.GetTableAsync<IdentityRole>();
        var role = roles.FirstOrDefault(r =>
            string.Equals(r.NormalizedName, roleName, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(r.Name, roleName, StringComparison.OrdinalIgnoreCase));

        if (role == null)
            throw new InvalidOperationException($"Role '{roleName}' does not exist.");

        var userRoles = await _unitOfWork.GetTableAsync<IdentityUserRole<string>>();
        if (!userRoles.Any(ur => ur.UserId == user.Id && ur.RoleId == role.Id))
        {
            userRoles.Add(new IdentityUserRole<string> { UserId = user.Id, RoleId = role.Id });
            _unitOfWork.MarkDirty<IdentityUserRole<string>>();
            await _unitOfWork.CompleteAsync();
        }
    }

    public async Task RemoveFromRoleAsync(AppUser user, string roleName, CancellationToken cancellationToken)
    {
        var roles = await _unitOfWork.GetTableAsync<IdentityRole>();
        var role = roles.FirstOrDefault(r =>
            string.Equals(r.NormalizedName, roleName, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(r.Name, roleName, StringComparison.OrdinalIgnoreCase));

        if (role == null) return;

        var userRoles = await _unitOfWork.GetTableAsync<IdentityUserRole<string>>();
        if (userRoles.RemoveAll(ur => ur.UserId == user.Id && ur.RoleId == role.Id) > 0)
        {
            _unitOfWork.MarkDirty<IdentityUserRole<string>>();
            await _unitOfWork.CompleteAsync();
        }
    }

    public async Task<IList<string>> GetRolesAsync(AppUser user, CancellationToken cancellationToken)
    {
        var roles = await _unitOfWork.GetTableAsync<IdentityRole>();
        var userRoles = await _unitOfWork.GetTableAsync<IdentityUserRole<string>>();

        var roleIds = userRoles.Where(ur => ur.UserId == user.Id).Select(ur => ur.RoleId).ToHashSet();
        return roles
            .Where(r => roleIds.Contains(r.Id) && !string.IsNullOrEmpty(r.Name))
            .Select(r => r.Name!)
            .ToList();
    }

    public async Task<bool> IsInRoleAsync(AppUser user, string roleName, CancellationToken cancellationToken)
    {
        var userRoleNames = await GetRolesAsync(user, cancellationToken);
        return userRoleNames.Any(r => string.Equals(r, roleName, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<IList<AppUser>> GetUsersInRoleAsync(string roleName, CancellationToken cancellationToken)
    {
        var roles = await _unitOfWork.GetTableAsync<IdentityRole>();
        var role = roles.FirstOrDefault(r =>
            string.Equals(r.NormalizedName, roleName, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(r.Name, roleName, StringComparison.OrdinalIgnoreCase));

        if (role == null) return new List<AppUser>();

        var userRoles = await _unitOfWork.GetTableAsync<IdentityUserRole<string>>();
        var userIds = userRoles.Where(ur => ur.RoleId == role.Id).Select(ur => ur.UserId).ToHashSet();

        var users = await _unitOfWork.GetTableAsync<AppUser>();
        return users.Where(u => userIds.Contains(u.Id)).ToList();
    }

    // ===== IUserLockoutStore<AppUser> =====
    public Task<DateTimeOffset?> GetLockoutEndDateAsync(AppUser user, CancellationToken cancellationToken)
        => Task.FromResult(user.LockoutEnd);

    public Task SetLockoutEndDateAsync(AppUser user, DateTimeOffset? lockoutEnd, CancellationToken cancellationToken)
    {
        user.LockoutEnd = lockoutEnd;
        return Task.CompletedTask;
    }

    public Task<int> IncrementAccessFailedCountAsync(AppUser user, CancellationToken cancellationToken)
    {
        user.AccessFailedCount++;
        return Task.FromResult(user.AccessFailedCount);
    }

    public Task ResetAccessFailedCountAsync(AppUser user, CancellationToken cancellationToken)
    {
        user.AccessFailedCount = 0;
        return Task.CompletedTask;
    }

    public Task<int> GetAccessFailedCountAsync(AppUser user, CancellationToken cancellationToken)
        => Task.FromResult(user.AccessFailedCount);

    public Task<bool> GetLockoutEnabledAsync(AppUser user, CancellationToken cancellationToken)
        => Task.FromResult(user.LockoutEnabled);

    public Task SetLockoutEnabledAsync(AppUser user, bool enabled, CancellationToken cancellationToken)
    {
        user.LockoutEnabled = enabled;
        return Task.CompletedTask;
    }

    // ===== IUserPhoneNumberStore<AppUser> =====
    public Task SetPhoneNumberAsync(AppUser user, string? phoneNumber, CancellationToken cancellationToken)
    {
        user.PhoneNumber = phoneNumber;
        return Task.CompletedTask;
    }

    public Task<string?> GetPhoneNumberAsync(AppUser user, CancellationToken cancellationToken)
        => Task.FromResult(user.PhoneNumber);

    public Task<bool> GetPhoneNumberConfirmedAsync(AppUser user, CancellationToken cancellationToken)
        => Task.FromResult(user.PhoneNumberConfirmed);

    public Task SetPhoneNumberConfirmedAsync(AppUser user, bool confirmed, CancellationToken cancellationToken)
    {
        user.PhoneNumberConfirmed = confirmed;
        return Task.CompletedTask;
    }

    // ===== IUserSecurityStampStore<AppUser> =====
    public Task SetSecurityStampAsync(AppUser user, string stamp, CancellationToken cancellationToken)
    {
        user.SecurityStamp = stamp;
        return Task.CompletedTask;
    }

    public Task<string?> GetSecurityStampAsync(AppUser user, CancellationToken cancellationToken)
        => Task.FromResult(user.SecurityStamp);
}