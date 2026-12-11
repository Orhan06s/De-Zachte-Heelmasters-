using De_zachte_heelmeester.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace De_zachte_heelmeester.Data
{
    public static class DbSeeder
    {
        public static readonly string[] Roles = ["Patient", "Huisarts", "Specialist", "Medewerker", "Beheerder"];

        // Test accounts for trying the app locally. Only used in Development (see Program.cs).
        // The password is not in the code, it comes from user-secrets:
        // dotnet user-secrets set "TestData:Password" "<password>" --project backend/De-zachte-heelmeester/De-zachte-heelmeester
        public const string TestPasswordSetting = "TestData:Password";
        public const string TestPatientEmail = "patient@test.nl";
        public const string TestSpecialistEmail = "cardioloog@test.nl";
        public const string TestSecondSpecialistEmail = "cardioloog2@test.nl";
        public const string TestGeneralPractitionerEmail = "huisarts@test.nl";
        public const string TestEmployeeEmail = "medewerker@test.nl";

        // A made-up BSN that passes the elfproef
        private const string TestPatientBsn = "123456782";
        private const string TestPatient2Bsn = "314159265";
        private const string TestPatient3Bsn = "271828183";

        // Z0008 "Operatie hart", Cardiologie, 4 quarters of an hour
        private const string TestSurgeryCareCode = "Z0008";

        // Z0001 "Consult hart", Cardiologie, 3 quarters of an hour
        private const string TestCareCode = "Z0001";

        public static async Task SeedAsync(
            ApplicationDbContext context,
            RoleManager<IdentityRole> roleManager)
        {
        

            // Roles: only create a role if it does not exist yet, so starting the API twice is safe
            foreach (var role in Roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            // seeder data comes under this line
        }
        
        /// <summary>
        /// Adds a huisarts, three test patients, two cardiologists and an administrative employee for the demo.
        /// Every part is only added if it does not exist yet, so starting the API twice is safe.
        /// </summary>
        public static async Task SeedTestDataAsync(
            ApplicationDbContext context,
            UserManager<User> userManager,
            string password,
            string? emailBase = null)
        {
            // Test huisarts, who placed the referrals of the test patients (VWZ-01)
            var generalPractitioner = await GetOrCreateUserAsync(userManager,
                TestEmail(emailBase, "huisarts", TestGeneralPractitionerEmail), "Huisarts", password);

            // Patient 1: referrals for Z0001 and Z0008
            await AddPatientAsync(context, userManager, password, TestPatientBsn, "Jan", "Jansen",
                TestEmail(emailBase, "patient", TestPatientEmail), generalPractitioner.Id, TestCareCode, TestSurgeryCareCode);

            // Patient 2: own referral for Z0001
            await AddPatientAsync(context, userManager, password, TestPatient2Bsn, "Fatima", "El Amrani",
                TestEmail(emailBase, "patient2", "patient2@test.nl"), generalPractitioner.Id, TestCareCode);

            // Patient 3: no referral
            await AddPatientAsync(context, userManager, password, TestPatient3Bsn, "Piet", "de Vries",
                TestEmail(emailBase, "patient3", "patient3@test.nl"), generalPractitioner.Id);

            // Two cardiologists, so the patient can choose between specialists at the same time.
            // The second one does not work on Friday, so on Friday there is only one to choose from.
            await AddSpecialistAsync(context, userManager, TestEmail(emailBase, "cardioloog", TestSpecialistEmail),
                "Test Cardioloog", WorkDays.MondayToFriday, password);
            await AddSpecialistAsync(context, userManager, TestEmail(emailBase, "cardioloog2", TestSecondSpecialistEmail),
                "Test Cardioloog 2", WorkDays.Monday | WorkDays.Tuesday | WorkDays.Wednesday | WorkDays.Thursday, password);

            // An administrative employee (AFS-05), who sees all agendas and can reschedule appointments.
            // Only an account with the role, the employee needs no other details.
            await GetOrCreateUserAsync(userManager, TestEmail(emailBase, "medewerker", TestEmployeeEmail), "Medewerker", password);
        }

        // A patient with an account, a profile and referrals, only added if they do not exist yet
        private static async Task AddPatientAsync(
            ApplicationDbContext context,
            UserManager<User> userManager,
            string password,
            string bsn,
            string firstName,
            string lastName,
            string email,
            string generalPractitionerUserId,
            params string[] careCodes)
        {
            var user = await GetOrCreateUserAsync(userManager, email, "Patient", password);

            if (!await context.Patients.AnyAsync(p => p.BSN == bsn))
            {
                context.Patients.Add(new Patient
                {
                    BSN = bsn,
                    UserId = user.Id,
                    FirstName = firstName,
                    LastName = lastName,
                    Email = email
                });
                await context.SaveChangesAsync();
            }

            foreach (var careCode in careCodes)
            {
                if (!await context.Referrals.AnyAsync(r => r.PatientBSN == bsn && r.CareCode == careCode))
                {
                    context.Referrals.Add(new Referral
                    {
                        PatientBSN = bsn,
                        CareCode = careCode,
                        CreatedByUserId = generalPractitionerUserId,
                        CreatedAt = DateTime.UtcNow
                    });
                    await context.SaveChangesAsync();
                }
            }
        }
        // A cardiologist with an account, only added if he does not exist yet
        private static async Task AddSpecialistAsync(
            ApplicationDbContext context,
            UserManager<User> userManager,
            string email,
            string name,
            WorkDays workDays,
            string password)
        {
            var user = await GetOrCreateUserAsync(userManager, email, "Specialist", password);

            if (!await context.Employees.AnyAsync(e => e.UserId == user.Id))
            {
                context.Employees.Add(new Employee
                {
                    UserId = user.Id,
                    Name = name,
                    Specialization = "Cardiologie",
                    WorkDays = workDays
                });
                await context.SaveChangesAsync();
            }
        }

        private static async Task<User> GetOrCreateUserAsync(UserManager<User> userManager, string email, string role, string password)
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user != null)
            {
                return user;
            }

            user = new User { UserName = email, Email = email, EmailConfirmed = true };
            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException($"Test user {email} could not be created.");
            }

            await userManager.AddToRoleAsync(user, role);
            return user;
        }
        
        // With a real address like zachteheelmeester@gmail.com the test accounts become
        // zachteheelmeester+patient@gmail.com etc., so all emails land in that one inbox.
        private static string TestEmail(string? emailBase, string name, string fallback)
        {
            if (string.IsNullOrEmpty(emailBase))
            {
                return fallback;
            }

            var at = emailBase.IndexOf('@');
            return $"{emailBase[..at]}+{name}{emailBase[at..]}";
        }
        
        /// <summary>
        /// True for a test account made by TestEmail, like zachteheelmeester+patient@gmail.com.
        /// </summary>
        public static bool IsTestEmail(string email, string? emailBase)
        {
            if (string.IsNullOrEmpty(emailBase) || !emailBase.Contains('@'))
            {
                return false;
            }

            var at = emailBase.IndexOf('@');
            return email.StartsWith(emailBase[..at] + "+", StringComparison.OrdinalIgnoreCase)
                && email.EndsWith(emailBase[at..], StringComparison.OrdinalIgnoreCase);
        }
    }
}
