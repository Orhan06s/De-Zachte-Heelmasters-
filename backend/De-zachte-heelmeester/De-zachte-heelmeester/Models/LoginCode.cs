using System.ComponentModel.DataAnnotations;

namespace De_zachte_heelmeester.Models
{
    /// <summary>
    /// A 6-digit code the user gets by email when logging in (LOG-04).
    /// </summary>
    public class LoginCode
    {
        [Key]
        public int LoginCodeId { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        // Only the hash is stored, never the code itself
        [Required]
        [MaxLength(64)]
        public string CodeHash { get; set; } = string.Empty;

        [Required]
        public DateTime ExpiresAt { get; set; }

        public DateTime? UsedAt { get; set; }

        // After too many wrong tries the code stops working
        public int FailedAttempts { get; set; }

        public User User { get; set; } = null!;
    }
}