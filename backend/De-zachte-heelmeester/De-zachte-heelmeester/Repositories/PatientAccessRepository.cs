using De_zachte_heelmeester.Data;
using De_zachte_heelmeester.Models;
using Microsoft.EntityFrameworkCore;

namespace De_zachte_heelmeester.Repositories;

public class PatientAccessRepository(ApplicationDbContext db) : IPatientAccessRepository
{
    private IQueryable<Employee> Specialists => db.Employees.Where(e =>
        db.UserRoles.Any(ur => ur.UserId == e.UserId &&
            db.Roles.Any(r => r.Id == ur.RoleId && r.NormalizedName == "SPECIALIST")));

    public Task<List<PatientAccessResponse>> AvailableAsync() => Specialists.OrderBy(e => e.Name)
        .Select(e => new PatientAccessResponse(e.EmployeeId, e.Name, e.Specialization)).ToListAsync();

    public Task<bool> IsSpecialistAsync(int employeeId) => Specialists.AnyAsync(e => e.EmployeeId == employeeId);

    public Task<List<PatientAccessResponse>> ListAsync(string bsn) =>
        (from permission in db.PatientAccesses
         join employee in Specialists on permission.EmployeeId equals employee.EmployeeId
         where permission.PatientBSN == bsn
         orderby employee.Name, employee.EmployeeId
         select new PatientAccessResponse(employee.EmployeeId, employee.Name, employee.Specialization)).ToListAsync();

    public async Task GrantAsync(string bsn, int employeeId)
    {
        // SQL Server key-range lock makes repeated/concurrent grants idempotent.
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO [PatientAccesses] ([PatientBSN], [EmployeeId])
            SELECT {bsn}, {employeeId}
            WHERE NOT EXISTS (SELECT 1 FROM [PatientAccesses] WITH (UPDLOCK, HOLDLOCK)
                WHERE [PatientBSN] = {bsn} AND [EmployeeId] = {employeeId})
            """);
    }

    public async Task RevokeAsync(string bsn, int employeeId) =>
        await db.PatientAccesses.Where(a => a.PatientBSN == bsn && a.EmployeeId == employeeId).ExecuteDeleteAsync();

    public Task<bool> CanAccessAsync(string bsn, string specialistUserId) =>
        db.PatientAccesses.AnyAsync(a => a.PatientBSN == bsn &&
            Specialists.Any(e => e.EmployeeId == a.EmployeeId && e.UserId == specialistUserId));

    /// <summary>
    /// TOE-02: the BSN of every patient whose medical record this specialist may see.
    /// </summary>
    public Task<List<string>> GetAccessibleBsnsAsync(string specialistUserId) =>
        db.PatientAccesses
            .Where(a => Specialists.Any(e => e.EmployeeId == a.EmployeeId && e.UserId == specialistUserId))
            .Select(a => a.PatientBSN)
            .ToListAsync();
}
