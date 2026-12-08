namespace De_zachte_heelmeester.Models;

/// <summary>
/// A message for the beheerder, with the field it belongs to, so the screen can show it at that field.
/// </summary>
public record AccountError(string Field, string Message);