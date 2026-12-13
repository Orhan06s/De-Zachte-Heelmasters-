namespace De_zachte_heelmeester.Models;

public class ChangeRoleRequest
{
    public string UserId { get; set; } = string.Empty;
    public string NewRole { get; set; } = string.Empty;
    public List<string> Specializations { get; set; } = new();
}