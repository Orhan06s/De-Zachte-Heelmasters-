using De_zachte_heelmeester.Data;
using De_zachte_heelmeester.Models;
using Microsoft.EntityFrameworkCore;

namespace De_zachte_heelmeester.Repositories;

public class EmployeeRepository : IEmployeeRepository
{
    private readonly ApplicationDbContext _context;

    public EmployeeRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<Employee>> GetBySpecializationAsync(string specialization)
    {
        return await _context.Employees
            .Where(e => e.Specialization == specialization)
            .OrderBy(e => e.Name)
            .ToListAsync();
    }

    public async Task<Employee?> GetByUserIdAsync(string userId)
    {
        return await _context.Employees
            .FirstOrDefaultAsync(e => e.UserId == userId);
    }
    
    public async Task AddAsync(Employee employee)
    {
        _context.Employees.Add(employee);
        await _context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Employee employee)
    {
        _context.Employees.Update(employee);
        await _context.SaveChangesAsync();
    }
    
    public async Task SetSpecializationsAsync(int employeeId, IEnumerable<string> specializations)
    {
        var oldRows = await _context.EmployeeSpecializations
            .Where(s => s.EmployeeId == employeeId)
            .ToListAsync();
        _context.EmployeeSpecializations.RemoveRange(oldRows);

        foreach (var specialization in specializations.Distinct())
        {
            _context.EmployeeSpecializations.Add(new EmployeeSpecialization
            {
                EmployeeId = employeeId,
                Specialization = specialization
            });
        }

        await _context.SaveChangesAsync();
    }
}
