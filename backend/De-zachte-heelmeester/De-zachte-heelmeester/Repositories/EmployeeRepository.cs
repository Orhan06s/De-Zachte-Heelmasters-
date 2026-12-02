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

    public async Task AddAsync(Employee employee)
    {
        _context.Employees.Add(employee);
        await _context.SaveChangesAsync();
    }

    public Task<Employee?> GetByUserIdAsync(string userId)
    {
        return _context.Employees.FirstOrDefaultAsync(e => e.UserId == userId);
    }

    public async Task UpdateAsync(Employee employee)
    {
        _context.Employees.Update(employee);
        await _context.SaveChangesAsync();
    }

    public Task<bool> ExistsAsync(int employeeId)
    {
        return _context.Employees.AnyAsync(e => e.EmployeeId == employeeId);
    }
}