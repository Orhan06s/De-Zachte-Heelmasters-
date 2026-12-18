namespace De_zachte_heelmeester.Models;

public class PatientAccess
{
    public string PatientBSN { get; set; } = string.Empty;
    public int EmployeeId { get; set; }
    public Patient Patient { get; set; } = null!;
    public Employee Employee { get; set; } = null!;
}
