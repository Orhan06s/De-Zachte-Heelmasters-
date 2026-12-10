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
    /// Logs the user in with all his roles. With more roles the frontend asks him to choose one first.
    /// </summary>
    public Task SignInAsync(User user) => _signInManager.SignInAsync(user, isPersistent: false);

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

        var principal = await _signInManager.CreateUserPrincipalAsync(user);
        ActiveRole.Keep(principal, role);

        await _signInManager.Context.SignInAsync(
            IdentityConstants.ApplicationScheme,
            principal,
            new AuthenticationProperties { IsPersistent = false });

        return true;
    }
}