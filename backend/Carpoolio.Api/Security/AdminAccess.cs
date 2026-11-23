using Carpoolio.Api.Contracts;

namespace Carpoolio.Api.Security;

// Phone numbers are self-declared, so only an explicitly selected session user ID grants access.
public sealed class AdminAccess(IConfiguration configuration)
{
    private readonly HashSet<Guid> _userIds = (configuration["ADMIN_USER_IDS"] ?? "")
        .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
        .Select(value => Guid.TryParse(value, out var id) ? id : Guid.Empty)
        .Where(id => id != Guid.Empty)
        .ToHashSet();

    public bool Allows(UserDto? user) => user is not null && _userIds.Contains(user.Id);
}
