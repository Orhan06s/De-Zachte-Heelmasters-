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
        public const string TestAdminEmail = "beheerder@test.nl";
        public const string TestSpecialistPatientEmail = "longarts-patient@test.nl";
        public const string TestNoRoleEmail = "geen-rol@test.nl";

        // A made-up BSN that passes the elfproef
        private const string TestPatientBsn = "123456782";
        private const string TestPatient2Bsn = "314159265";
        private const string TestPatient3Bsn = "271828183";
        private const string TestSpecialistPatientBsn = "111222333";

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
        }

        /// <summary>
        /// Adds a test account for every role for the demo: a huisarts, three patients, two cardiologists,
        /// a medewerker, a beheerder, a specialist who is also a patient (LOG-05 AC3) and an account without a role (LOG-05 AC4).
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

            // DOS-01: medical records of patient 1 and 2. Patient 3 has none, to show the empty record.
            await AddMedicalRecordsAsync(context,
                TestEmail(emailBase, "cardioloog", TestSpecialistEmail),
                TestEmail(emailBase, "cardioloog2", TestSecondSpecialistEmail));

            // Medewerker and beheerder, so every role can be shown in the demo
            await GetOrCreateUserAsync(userManager, TestEmail(emailBase, "medewerker", TestEmployeeEmail), "Medewerker", password);
            var admin = await GetOrCreateUserAsync(userManager, TestEmail(emailBase, "beheerder", TestAdminEmail), "Beheerder", password);
            if (string.IsNullOrEmpty(admin.Name))
            {
                admin.Name = "Test Beheerder";
                await userManager.UpdateAsync(admin);
            }

            // LOG-05 AC3: a lung specialist who is also a patient, so he chooses as who he continues.
            // Another specialism than the cardiologists, so patients do not see him as a choice for a heart consult.
            var specialistPatientEmail = TestEmail(emailBase, "longarts-patient", TestSpecialistPatientEmail);
            await AddPatientAsync(context, userManager, password, TestSpecialistPatientBsn, "Lisa", "de Longarts",
                specialistPatientEmail, generalPractitioner.Id, TestCareCode);
            await AddSpecialistAsync(context, userManager, specialistPatientEmail,
                "Test Longarts", WorkDays.MondayToFriday, password, "Longgeneeskunde");

            // LOG-05 AC4: an account without a role, to show the message when logging in
            await GetOrCreateUserAsync(userManager, TestEmail(emailBase, "geen-rol", TestNoRoleEmail), null, password);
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

        // DOS-01: events with reactions and attachments, only added if the patient has no events yet
        private static async Task AddMedicalRecordsAsync(
            ApplicationDbContext context,
            string cardiologistEmail,
            string secondCardiologistEmail)
        {
            var cardiologist = await context.Employees.FirstAsync(e => e.User.Email == cardiologistEmail);
            var secondCardiologist = await context.Employees.FirstAsync(e => e.User.Email == secondCardiologistEmail);
            var now = DateTime.UtcNow;

            if (!await context.MedicalRecordEntries.AnyAsync(e => e.PatientBSN == TestPatientBsn))
            {
                // AC1: three events on different days
                context.MedicalRecordEntries.Add(NewEntry(TestPatientBsn, cardiologist, now.AddDays(-20),
                    "Verwijzing ontvangen voor een consult hart."));

                // AC1 and AC2: an event with a pdf and two reactions, the first reaction has a photo
                var bloodTest = NewEntry(TestPatientBsn, cardiologist, now.AddDays(-3),
                    "De uitslag van het bloedonderzoek staat in de bijlage.");
                bloodTest.Attachments.Add(NewPdf("Uitslag bloedonderzoek.pdf"));

                var ecgComment = NewComment(secondCardiologist, now.AddDays(-2), "Ik heb de uitslag bekeken. Het ECG staat erbij.");
                ecgComment.Attachments.Add(new MedicalRecordAttachment
                {
                    FileName = "ECG.png",
                    ContentType = "image/png",
                    Data = MedicalRecordTestFiles.Png
                });
                bloodTest.Comments.Add(ecgComment);
                bloodTest.Comments.Add(NewComment(cardiologist, now.AddDays(-1), "Wij bespreken dit bij het volgende consult."));
                context.MedicalRecordEntries.Add(bloodTest);

                context.MedicalRecordEntries.Add(NewEntry(TestPatientBsn, secondCardiologist, now.AddHours(-1),
                    "Bloeddruk en hartslag gemeten, geen bijzonderheden."));
            }

            if (!await context.MedicalRecordEntries.AnyAsync(e => e.PatientBSN == TestPatient2Bsn))
            {
                // AC3: an event and an attachment that patient 1 may not see
                var result = NewEntry(TestPatient2Bsn, cardiologist, now.AddDays(-5), "De uitslag van het onderzoek staat in de bijlage.");
                result.Attachments.Add(NewPdf("Uitslag onderzoek.pdf"));
                context.MedicalRecordEntries.Add(result);
            }

            await context.SaveChangesAsync();
        }

        private static MedicalRecordEntry NewEntry(string bsn, Employee author, DateTime createdAt, string text)
        {
            return new MedicalRecordEntry
            {
                PatientBSN = bsn,
                AuthorUserId = author.UserId,
                AuthorName = author.Name,
                AuthorRole = "Specialist",
                CreatedAt = createdAt,
                Text = text
            };
        }

        private static MedicalRecordComment NewComment(Employee author, DateTime createdAt, string text)
        {
            return new MedicalRecordComment
            {
                AuthorUserId = author.UserId,
                AuthorName = author.Name,
                AuthorRole = "Specialist",
                CreatedAt = createdAt,
                Text = text
            };
        }

        private static MedicalRecordAttachment NewPdf(string fileName)
        {
            return new MedicalRecordAttachment
            {
                FileName = fileName,
                ContentType = "application/pdf",
                Data = MedicalRecordTestFiles.Pdf
            };
        }

        // A specialist with an account, only added if he does not exist yet. Without a specialism he is a cardiologist.
        // An account that already exists (like a patient) also gets the role Specialist.
        private static async Task AddSpecialistAsync(
            ApplicationDbContext context,
            UserManager<User> userManager,
            string email,
            string name,
            WorkDays workDays,
            string password,
            string specialization = "Cardiologie")
        {
            var user = await GetOrCreateUserAsync(userManager, email, "Specialist", password);
            if (!await userManager.IsInRoleAsync(user, "Specialist"))
            {
                await userManager.AddToRoleAsync(user, "Specialist");
            }

            if (!await context.Employees.AnyAsync(e => e.UserId == user.Id))
            {
                context.Employees.Add(new Employee
                {
                    UserId = user.Id,
                    Name = name,
                    Specialization = specialization,
                    Specializations = { new EmployeeSpecialization { Specialization = specialization } },
                    WorkDays = workDays
                });
                await context.SaveChangesAsync();
            }
        }

        // An account with the role, or without a role when role is null. Only added if it does not exist yet.
        private static async Task<User> GetOrCreateUserAsync(UserManager<User> userManager, string email, string? role, string password)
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

            if (role != null)
            {
                await userManager.AddToRoleAsync(user, role);
            }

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