using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace De_zachte_heelmeester.Models
{
    public class User : IdentityUser
    {
        [StringLength(100)] public string? Name { get; set; }
    }
}