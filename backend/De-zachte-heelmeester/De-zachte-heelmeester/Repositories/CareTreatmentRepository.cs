using De_zachte_heelmeester.Data;
using De_zachte_heelmeester.Models;
using Microsoft.EntityFrameworkCore;

namespace De_zachte_heelmeester.Repositories;

public class CareTreatmentRepository : ICareTreatmentRepository
{
    private readonly ApplicationDbContext _context;

    public CareTreatmentRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<bool> ExistsAsync(string careCode)
    {
        return await _context.CareTreatments.AnyAsync(c => c.CareCode == careCode);
    }
    
    public async Task<List<CareTreatment>> GetAllAsync()
    {
        return await _context.CareTreatments
            .OrderBy(c => c.Specialization)
            .ThenBy(c => c.Description)
            .ToListAsync();
    }
}