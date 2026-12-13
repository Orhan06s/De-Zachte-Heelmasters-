namespace De_zachte_heelmeester.Models
{
    /// <summary>
    /// Settings for the test accounts, from the "TestData" section (see DbSeeder).
    /// </summary>
    public class TestDataOptions
    {
        // Base address of the test accounts, like zachteheelmeester@gmail.com
        public string? Email { get; set; }

        // Extra addresses that also get the login code of a test account, like the teacher and the team.
        // More addresses are separated by ; Only set on acceptatie and test, never on production.
        public string? CodeCopyTo { get; set; }
    }
}