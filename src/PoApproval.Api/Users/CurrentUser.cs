using PoApproval.Domain;

namespace PoApproval.Api.Users;

// The user making the request, resolved from X-User-Id by RequireUserFilter (scoped per request).
public sealed class CurrentUser
{
    private User? _user;

    public User User => _user ?? throw new InvalidOperationException("The current user has not been resolved.");

    internal void Set(User user) => _user = user;
}
