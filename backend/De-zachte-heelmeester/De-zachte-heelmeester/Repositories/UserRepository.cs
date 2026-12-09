using De_zachte_heelmeester.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using De_zachte_heelmeester.Data;

namespace De_zachte_heelmeester.Repositories;

public class UserRepository : IUserRepository
{
    private readonly UserManager<User> _userManager;
    private readonly ApplicationDbContext _dbContext;

    public UserRepository(UserManager<User> userManager,  ApplicationDbContext dbContext)
    {
        _userManager = userManager;
        _dbContext = dbContext;
    }

    public async Task<string?> CreateAsync(string email, string password)
    {
        var user = new User { UserName = email, Email = email };
        var result = await _userManager.CreateAsync(user, password);

        if (!result.Succeeded)
        {
            return null;
        }
                // A user who registers himself is always a patient
        await _userManager.AddToRoleAsync(user, "Patient");

        return user.Id;
    }
    
    public async Task<string?> CreateStaffAccountAsync(string name, string email, string password, string role)
    {
        var user = new User { UserName = email, Email = email, Name = name };
        var result = await _userManager.CreateAsync(user, password);

        if (!result.Succeeded)
        {
            return null;
        }

        await _userManager.AddToRoleAsync(user, role);
        return user.Id;
    }
    
    public Task<User?> GetByIdAsync(string userId)
    {
        return _userManager.FindByIdAsync(userId);
    }

    public Task<User?> GetByEmailAsync(string email)
    {
        return _userManager.FindByEmailAsync(email);
    }

    public async Task<List<string>> GetRolesAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
        {
            return [];
        }

        var roles = await _userManager.GetRolesAsync(user);
        return roles.ToList();
    }

    public async Task AddToRoleAsync(string userId, string role)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user != null && !await _userManager.IsInRoleAsync(user, role))
        {
            await _userManager.AddToRoleAsync(user, role);
        }
    }

    public async Task RemoveFromRolesAsync(string userId, IEnumerable<string> roles)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user != null)
        {
            await _userManager.RemoveFromRolesAsync(user, roles);
        }
    }

    public async Task<List<UserRoleOverview>> GetAllUsersWithRolesAsync()
    {
        var users = await _userManager.Users.ToListAsync();

        // A patient has his name in Patient, not in User
        var patientNames = await _dbContext.Patients
            .Where(p => p.UserId != null)
            .ToDictionaryAsync(p => p.UserId!, p => p.FirstName + " " + p.LastName);

        // The specialisms per account, from the new table
        var specializations = await _dbContext.EmployeeSpecializations
            .Select(s => new { s.Employee.UserId, s.Specialization })
            .ToListAsync();

        var result = new List<UserRoleOverview>();
        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);

            var name = user.Name
                       ?? patientNames.GetValueOrDefault(user.Id)
                       ?? user.Email
                       ?? string.Empty;

            var userSpecializations = specializations
                .Where(s => s.UserId == user.Id)
                .Select(s => s.Specialization)
                .Order()
                .ToList();

            result.Add(new UserRoleOverview(user.Id, name, user.Email ?? string.Empty, roles.ToList(), userSpecializations));
        }

        return result.OrderBy(u => u.Name).ToList();
    }
}