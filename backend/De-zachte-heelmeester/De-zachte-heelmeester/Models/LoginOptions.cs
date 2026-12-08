namespace De_zachte_heelmeester.Models
{
    /// <summary>
    /// Settings for logging in, from the "Login" section in appsettings.
    /// </summary>
    public class LoginOptions
    {
        // LOG-04: off until there is a real mail service
        public bool RequireEmailVerification { get; set; }

        // The frontend page the link in the email points to
        public string VerifyUrl { get; set; } = string.Empty;
    }
}