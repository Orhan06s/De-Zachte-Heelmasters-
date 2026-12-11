using De_zachte_heelmeester.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;

namespace De_zachte_heelmeester.Services;

/// <summary>
/// LOG-05: logs the user in with his roles, or with only the role he chose.
/// </summary>
public class RoleSignInService : IRoleSignInService
{
    private readonly UserManager<User> _userManager;
    private readonly SignInManager<User> _signInManager;

    public RoleSignInService(UserManager<User> userManager, SignInManager<User> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    public Task<IList<string>> GetRolesAsync(User user) => _userManager.GetRolesAsync(user);

    /// <summary>
    /// Logs the user in with his role. With more roles he is logged in without a role,
    /// so he cannot use any page until he has chosen one (select-role).
    /// </summary>
    public async Task SignInAsync(User user)
    {
        var roles = await _userManager.GetRolesAsync(user);
        if (roles.Count <= 1)
        {
            await _signInManager.SignInAsync(user, isPersistent: false);
            return;
        }

        await SignInWithRoleAsync(user, ActiveRole.NotChosenYet);
    }

    /// <summary>
    /// Logs the user in again with only the chosen role. False when the user does not have this role.
    /// </summary>
    public async Task<bool> SignInAsRoleAsync(User user, string role)
    {
        var roles = await _userManager.GetRolesAsync(user);
        if (!roles.Contains(role))
        {
            return false;
        }

        await SignInWithRoleAsync(user, role);
        return true;
    }

    // Writes the login cookie with only this role, or without a role for NotChosenYet
    private async Task SignInWithRoleAsync(User user, string role)
    {
        var principal = await _signInManager.CreateUserPrincipalAsync(user);
        ActiveRole.Keep(principal, role);

        await _signInManager.Context.SignInAsync(
            IdentityConstants.ApplicationScheme,
            principal,
            new AuthenticationProperties { IsPersistent = false });
    }
}