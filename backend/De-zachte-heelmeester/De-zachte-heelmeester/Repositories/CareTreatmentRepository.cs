using De_zachte_heelmeester.Data;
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
}