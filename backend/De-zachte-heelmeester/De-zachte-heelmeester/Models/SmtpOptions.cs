namespace De_zachte_heelmeester.Models
{
    /// <summary>
    /// Settings for the mail server, from the "Smtp" section. The password is never in the code.
    /// </summary>
    public class SmtpOptions
    {
        public string Host { get; set; } = string.Empty;
        public int Port { get; set; } = 587;
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string From { get; set; } = string.Empty;
    }
}