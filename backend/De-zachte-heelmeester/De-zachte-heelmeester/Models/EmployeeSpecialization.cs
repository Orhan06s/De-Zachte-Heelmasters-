using System.ComponentModel.DataAnnotations;

namespace De_zachte_heelmeester.Models;

public class EmployeeSpecialization
{
    public int EmployeeId { get; set; }

    [Required]
    [StringLength(100)]
    public string Specialization { get; set; } = string.Empty;

    public Employee Employee { get; set; } = null!;
}