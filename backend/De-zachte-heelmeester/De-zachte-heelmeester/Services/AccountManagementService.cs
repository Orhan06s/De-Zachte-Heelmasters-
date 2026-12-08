using System.ComponentModel.DataAnnotations;
using De_zachte_heelmeester.Models;
using De_zachte_heelmeester.Repositories;
using De_zachte_heelmeester.Validators;

namespace De_zachte_heelmeester.Services;

public class AccountManagementService : IAccountManagementService
{
    public static readonly string[] AssignableRoles = ["Huisarts", "Specialist", "Medewerker"];
    
    private readonly IUserRepository _userRepository;
    private readonly IEmployeeRepository _employeeRepository;

    public AccountManagementService(IUserRepository userRepository, IEmployeeRepository employeeRepository)
    {
        _userRepository = userRepository;
        _employeeRepository = employeeRepository;
    }

    public async Task<List<AccountError>> CreateEmployeeAccountAsync(CreateAccountRequest request)
    {
        if (!AssignableRoles.Contains(request.Role))
        {
            return [new AccountError("role", "Kies een rol: huisarts, specialist of administratief medewerker.")];
        }
        
        if (string.IsNullOrWhiteSpace(request.Email) || !new EmailAddressAttribute().IsValid(request.Email))
        {
            return [new AccountError("email", "Vul een geldig e-mailadres in.")];
        }

        var passwordErrors = PasswordPolicy.Validate(request.Password);
        if (passwordErrors.Count > 0)
        {
            return passwordErrors.Select(message => new AccountError("password", message)).ToList();
        }

        var existingUser = await _userRepository.GetByEmailAsync(request.Email);
        if (existingUser != null)
        {
            return [new AccountError("email", "Er is al een account met dit e-mailadres.")];
        }

        var userId = await _userRepository.CreateStaffAccountAsync(request.Name, request.Email, request.Password, request.Role);
        if (userId == null)
        {
            return [new AccountError("email", "Account aanmaken is mislukt.")];
        }

        // Only a specialist gets an Employee, for his specialisms and agenda.
        // A huisarts and a medewerker only have an account with a role.
        if (request.Role == "Specialist")
        {
            await _employeeRepository.AddAsync(new Employee
            {
                UserId = userId,
                Name = request.Name,
                Specialization = string.Join(", ", request.Specializations)
            });
        }

        return [];
    }

    public async Task<List<AccountError>> ChangeUserRoleAsync(string userId, string newRole, List<string>? specializations = null)
    {
        if (!AssignableRoles.Contains(newRole))
        {
            return [new AccountError("role", "Kies een rol: huisarts, specialist of administratief medewerker.")];
        }
        
        var user = await _userRepository.GetByIdAsync(userId);
        if (user == null)
        {
            return [new AccountError("userId", "Gebruiker niet gevonden.")];
        }

        var currentRoles = await _userRepository.GetRolesAsync(userId);

        if (currentRoles.Contains("Patient") && newRole == "Specialist")
        {
            await _userRepository.AddToRoleAsync(userId, "Specialist");
        }
        else
        {
            if (currentRoles.Count > 0)
            {
                await _userRepository.RemoveFromRolesAsync(userId, currentRoles);
            }
            await _userRepository.AddToRoleAsync(userId, newRole);
        }

        var employee = await _employeeRepository.GetByUserIdAsync(userId);
        var specText = (specializations != null && specializations.Count > 0)
            ? string.Join(", ", specializations)
            : newRole;

        if (employee == null)
        {
            await _employeeRepository.AddAsync(new Employee
            {
                UserId = userId,
                Name = user.Name ?? user.Email ?? string.Empty,
                Specialization = specText
            });
        }
        else
        {
            employee.Specialization = specText;
            await _employeeRepository.UpdateAsync(employee);
        }

        return [];
    }

    public Task<List<UserRoleOverview>> GetAllUsersAsync()
    {
        return _userRepository.GetAllUsersWithRolesAsync();
    }
}