using System.ComponentModel.DataAnnotations;
using De_zachte_heelmeester.Data;
using De_zachte_heelmeester.Models;
using De_zachte_heelmeester.Repositories;
using De_zachte_heelmeester.Validators;

namespace De_zachte_heelmeester.Services;

public class AccountManagementService : IAccountManagementService
{
    public static readonly string[] AssignableRoles = ["Huisarts", "Specialist", "Medewerker"];
    
    private readonly IUserRepository _userRepository;
    private readonly IEmployeeRepository _employeeRepository;
    private readonly IPatientRepository _patientRepository;

    public AccountManagementService( IUserRepository userRepository, IEmployeeRepository employeeRepository, IPatientRepository patientRepository)
    {
        _userRepository = userRepository;
        _employeeRepository = employeeRepository;
        _patientRepository = patientRepository;
    }
    
    public async Task<List<AccountError>> CreateEmployeeAccountAsync(CreateAccountRequest request)
    {
        if (!AssignableRoles.Contains(request.Role))
        {
            return [new AccountError("role", "Kies een rol: huisarts, specialist of administratief medewerker.")];
        }

        if (request.Role == "Specialist" && request.Specializations.Count == 0)
        {
            return [new AccountError("specializations", "Kies minimaal één specialisme.")];
        }
        
        var knownSpecializations = GetSpecializations();
        if (request.Specializations.Any(specialization => !knownSpecializations.Contains(specialization)))
        {
            return [new AccountError("specializations", "Kies alleen specialismen uit de lijst.")];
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
                Specialization = string.Join(", ", request.Specializations), // TODO (pepijn): Deze moet weg nadat afspraak ook Specializations gebruikt
                Specializations = request.Specializations
                    .Distinct()
                    .Select(specialization => new EmployeeSpecialization { Specialization = specialization })
                    .ToList()
            });
        }

        return [];
    }

    public async Task<List<AccountError>> ChangeUserRoleAsync(string userId, string newRole,
        List<string>? specializations = null)
    {
        if (!AssignableRoles.Contains(newRole))
        {
            return [new AccountError("role", "Kies een rol: huisarts, specialist of administratief medewerker.")];
        }
        
        if (newRole == "Specialist" && (specializations == null || specializations.Count == 0))
        {
            return [new AccountError("specializations", "Kies minimaal één specialisme.")];
        }
        
        var knownSpecializations = GetSpecializations();
        if ((specializations ?? []).Any(specialization => !knownSpecializations.Contains(specialization)))
        {
            return [new AccountError("specializations", "Kies alleen specialismen uit de lijst.")];
        }

        var user = await _userRepository.GetByIdAsync(userId);
        if (user == null)
        {
            return [new AccountError("userId", "Gebruiker niet gevonden.")];
        }

        var currentRoles = await _userRepository.GetRolesAsync(userId);

        var rolesToRemove = currentRoles.Where(role => AssignableRoles.Contains(role)).ToList();
        if (rolesToRemove.Count > 0)
        {
            await _userRepository.RemoveFromRolesAsync(userId, rolesToRemove);
        }

        await _userRepository.AddToRoleAsync(userId, newRole);
        
        if (newRole == "Specialist")
        {
            var specializationText = string.Join(", ", specializations ?? []);
            var employee = await _employeeRepository.GetByUserIdAsync(userId);

            if (employee == null)
            {
                var name = await GetNameAsync(user);

                await _employeeRepository.AddAsync(new Employee
                {
                    UserId = userId,
                    Name = name,
                    Specialization = specializationText, // TODO (Pepijn): weghalen als het afspraak maken Specializations gebruikt
                    Specializations = (specializations ?? [])
                        .Distinct()
                        .Select(specialization => new EmployeeSpecialization { Specialization = specialization })
                        .ToList()
                });
            }
            else
            {
                employee.Specialization = specializationText; // TODO (Pepijn): weghalen als het afspraak maken Specializations gebruikt
                await _employeeRepository.UpdateAsync(employee);

                await _employeeRepository.SetSpecializationsAsync(employee.EmployeeId, specializations ?? new List<string>());
            }
        }
        else
        {
            var employee = await _employeeRepository.GetByUserIdAsync(userId);
            if (employee != null)
            {
                employee.Specialization = ""; // TODO (Pepijn): weghalen als het afspraak maken Specializations gebruikt
                await _employeeRepository.UpdateAsync(employee);

                await _employeeRepository.SetSpecializationsAsync(employee.EmployeeId, new List<string>());
            }
        }

        return [];
    }
    
    private async Task<string> GetNameAsync(User user)
    {
        if (!string.IsNullOrWhiteSpace(user.Name))
        {
            return user.Name;
        }

        var patient = await _patientRepository.GetByUserIdAsync(user.Id);
        if (patient != null)
        {
            return $"{patient.FirstName} {patient.LastName}";
        }

        return user.Email ?? string.Empty;
    }

    public Task<List<UserRoleOverview>> GetAllUsersAsync()
    {
        return _userRepository.GetAllUsersWithRolesAsync();
    }
    
    public List<string> GetSpecializations()
    {
        return CareTreatmentData.All
            .Select(treatment => treatment.Specialization)
            .Distinct()
            .Order()
            .ToList();
    }
    
    public async Task<List<UserRoleOverview>> GetAllUsersAsync(UserFilter filter)
    {
        var users = await _userRepository.GetAllUsersWithRolesAsync();

        if (!string.IsNullOrWhiteSpace(filter.Role))
        {
            users = users.Where(user => user.Roles.Contains(filter.Role)).ToList();
        }
        
        if (!string.IsNullOrWhiteSpace(filter.Specialization))
        {
            users = users.Where(user => user.Specializations.Contains(filter.Specialization)).ToList();
        }

        return users;
    }
}