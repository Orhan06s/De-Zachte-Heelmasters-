namespace De_zachte_heelmeester.Models
{
    /// <summary>
    /// Settings for the test accounts, from the "TestData" section (see DbSeeder).
    /// </summary>
    public class TestDataOptions
    {
        // Base address of the test accounts, like zachteheelmeester@gmail.com
        public string? Email { get; set; }

        // Extra address that also gets the login code of a test account, like the teacher's.
        // Only set on acceptatie, never on production.
        public string? CodeCopyTo { get; set; }
    }
}