using System.Security.Claims;

namespace De_zachte_heelmeester.Services;

/// <summary>
/// LOG-05: a user with more roles chooses as who he continues.
/// After that the login cookie only has that one role, so the API only allows what belongs to that role.
/// </summary>
public static class ActiveRole
{
    // Remembers the chosen role in the cookie, so it stays when Identity refreshes the cookie
    public const string ClaimType = "active_role";

    // A user with more roles who has not chosen yet has no role at all, so he cannot use any page
    public const string NotChosenYet = "";

    /// <summary>
    /// Removes every role from the user except the chosen one. With NotChosenYet every role is removed.
    /// </summary>
    public static void Keep(ClaimsPrincipal principal, string role)
    {
        foreach (var identity in principal.Identities)
        {
            var otherRoles = identity.FindAll(identity.RoleClaimType).Where(c => c.Value != role).ToList();
            foreach (var claim in otherRoles)
            {
                identity.RemoveClaim(claim);
            }
        }

        if (principal.Identity is ClaimsIdentity identityWithRole && !identityWithRole.HasClaim(ClaimType, role))
        {
            identityWithRole.AddClaim(new Claim(ClaimType, role));
        }
    }
}