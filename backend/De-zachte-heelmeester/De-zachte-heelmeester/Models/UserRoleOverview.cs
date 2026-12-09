namespace De_zachte_heelmeester.Models;

public record UserRoleOverview(string Id, string Name,  string Email, List<string> Roles, List<string>Specializations);