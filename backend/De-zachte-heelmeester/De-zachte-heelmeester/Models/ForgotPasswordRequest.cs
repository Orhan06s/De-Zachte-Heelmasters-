using System.ComponentModel.DataAnnotations;

namespace De_zachte_heelmeester.Models;

public class ForgotPasswordRequest
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;
}
