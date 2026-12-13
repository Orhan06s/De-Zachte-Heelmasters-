using Microsoft.VisualStudio.TestTools.UnitTesting;
using De_zachte_heelmeester.Models;
using De_zachte_heelmeester.Repositories;
using De_zachte_heelmeester.Services;
using Moq;

namespace DeZachteHeelmeestersTests.Management;

[TestClass]
public class AccountManagementServiceTest
{
    private Mock<IUserRepository> _mockUserRepository = null!;
    private Mock<IEmployeeRepository> _mockEmployeeRepository = null!;
    private Mock<IPatientRepository> _mockPatientRepository = null!;
    private AccountManagementService _service = null!;

    [TestInitialize]
    public void Setup()
    {
        _mockUserRepository = new Mock<IUserRepository>();
        _mockEmployeeRepository = new Mock<IEmployeeRepository>();
        _mockPatientRepository = new Mock<IPatientRepository>();
        _service = new AccountManagementService(_mockUserRepository.Object, _mockEmployeeRepository.Object, _mockPatientRepository.Object);
    }

    [TestMethod]
    [TestProperty("BEH-01", "AC1")]
    public async Task TC_BEH_01_CreateEmployeeAccountAsync_GeneralPractitioner_CreatesAccountWithOnlyGpRoleAndNoEmployee()
    {
        // Arrange
        var request = new CreateAccountRequest
        {
            Name = "Dr. Bakker",
            Email = "huisarts@praktijk.nl",
            Password = "!Test2026",
            Role = "Huisarts"
        };

        _mockUserRepository.Setup(r => r.GetByEmailAsync(request.Email)).ReturnsAsync((User?)null);
        _mockUserRepository.Setup(r => r.CreateStaffAccountAsync("Dr. Bakker", "huisarts@praktijk.nl", "!Test2026", "Huisarts")).ReturnsAsync("user-gp-1");

        // Act
        var errors = await _service.CreateEmployeeAccountAsync(request);

        // Assert
        Assert.AreEqual(0, errors.Count);
        _mockUserRepository.Verify(r => r.CreateStaffAccountAsync("Dr. Bakker", "huisarts@praktijk.nl", "!Test2026", "Huisarts"), Times.Once);
        _mockUserRepository.Verify(r => r.CreateAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        _mockEmployeeRepository.Verify(r => r.AddAsync(It.IsAny<Employee>()), Times.Never);
    }

    [TestMethod]
    [TestProperty("BEH-01", "AC2")]
    public async Task TC_BEH_02_CreateEmployeeAccountAsync_SpecialistWithMultipleSpecializations_SavesAllSpecializations()
    {
        // Arrange
        var request = new CreateAccountRequest
        {
            Name = "Dr. De Vries",
            Email = "devries@ziekenhuis.nl",
            Password = "!Test2026",
            Role = "Specialist",
            Specializations = new List<string> { "Cardiologie", "Chirurgie" }
        };

        _mockUserRepository.Setup(r => r.GetByEmailAsync(request.Email)).ReturnsAsync((User?)null);
        _mockUserRepository.Setup(r => r.CreateStaffAccountAsync(request.Name, request.Email, request.Password, "Specialist")).ReturnsAsync("user-spec-1");

        // Act
        var errors = await _service.CreateEmployeeAccountAsync(request);

        // Assert
        Assert.AreEqual(0, errors.Count);
        _mockEmployeeRepository.Verify(r => r.AddAsync(It.Is<Employee>(e =>
            e.UserId == "user-spec-1" &&
            e.Specializations.Count == 2 &&
            e.Specializations.Any(s => s.Specialization == "Cardiologie") &&
            e.Specializations.Any(s => s.Specialization == "Chirurgie"))), Times.Once);
    }
    
    [TestMethod]
    [TestProperty("BEH-01", "AC2")]
    public async Task TC_BEH_02_CreateEmployeeAccountAsync_SpecialistWithoutSpecializations_ReturnsSpecializationsErrorAndCreatesNothing()
    {
        // Arrange
        var request = new CreateAccountRequest
        {
            Name = "Dr. De Vries",
            Email = "devries@ziekenhuis.nl",
            Password = "!Test2026",
            Role = "Specialist",
            Specializations = new List<string>()
        };

        // Act
        var errors = await _service.CreateEmployeeAccountAsync(request);

        // Assert
        Assert.IsTrue(errors.Any(e => e.Field == "specializations"));
        _mockUserRepository.Verify(r => r.CreateStaffAccountAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }
    
    [TestMethod]
    [TestProperty("BEH-01", "AC2")]
    public async Task TC_BEH_02_ChangeUserRoleAsync_ToSpecialistWithoutSpecializations_ReturnsSpecializationsErrorAndChangesNothing()
    {
        // Arrange: an existing medewerker
        var user = new User { Id = "user-emp-1", Email = "medewerker@ziekenhuis.nl", Name = "Sanne de Boer" };
        _mockUserRepository.Setup(r => r.GetByIdAsync("user-emp-1")).ReturnsAsync(user);
        _mockUserRepository.Setup(r => r.GetRolesAsync("user-emp-1")).ReturnsAsync(new List<string> { "Medewerker" });

        // Act
        var errors = await _service.ChangeUserRoleAsync("user-emp-1", "Specialist", new List<string>());

        // Assert
        Assert.IsTrue(errors.Any(e => e.Field == "specializations"));
        _mockUserRepository.Verify(r => r.RemoveFromRolesAsync(It.IsAny<string>(), It.IsAny<IEnumerable<string>>()), Times.Never);
        _mockUserRepository.Verify(r => r.AddToRoleAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }
    
    [TestMethod]
    [TestProperty("BEH-01", "AC2")]
    public async Task TC_BEH_02_ChangeUserRoleAsync_FormerSpecialistBecomesSpecialistAgain_SetsNewSpecializationsOnSameEmployee()
    {
        // Arrange
        var user = new User { Id = "user-spec-1", Email = "devries@ziekenhuis.nl", Name = "Dr. De Vries" };
        var employee = new Employee { EmployeeId = 7, UserId = "user-spec-1", Name = "Dr. De Vries", Specialization = "" };

        _mockUserRepository.Setup(r => r.GetByIdAsync("user-spec-1")).ReturnsAsync(user);
        _mockUserRepository.Setup(r => r.GetRolesAsync("user-spec-1")).ReturnsAsync(new List<string> { "Medewerker" });
        _mockEmployeeRepository.Setup(r => r.GetByUserIdAsync("user-spec-1")).ReturnsAsync(employee);

        // Act
        var errors = await _service.ChangeUserRoleAsync("user-spec-1", "Specialist", new List<string> { "Cardiologie", "Chirurgie" });

        // Assert
        Assert.AreEqual(0, errors.Count);
        _mockEmployeeRepository.Verify(r => r.SetSpecializationsAsync(7, It.Is<IEnumerable<string>>(list =>
            list.Count() == 2 &&
            list.Contains("Cardiologie") &&
            list.Contains("Chirurgie"))), Times.Once);
        _mockEmployeeRepository.Verify(r => r.AddAsync(It.IsAny<Employee>()), Times.Never);
    }
    
    [TestMethod]
    [TestProperty("BEH-01", "AC2")]
    public void TC_BEH_02_GetSpecializations_ReturnsEachSpecializationOfTheCareTreatmentsOnceInAlphabeticalOrder()
    {
        // Act
        var specializations = _service.GetSpecializations();

        // Assert
        Assert.IsTrue(specializations.Contains("Chirurgie"));
        Assert.AreEqual(1, specializations.Count(s => s == "Cardiologie"));
        CollectionAssert.AreEqual(specializations.Order().ToList(), specializations);
    }
    
    [TestMethod]
    [TestProperty("BEH-01", "AC2")]
    public async Task TC_BEH_02_CreateEmployeeAccountAsync_UnknownSpecialization_ReturnsSpecializationsErrorAndCreatesNothing()
    {
        //Arrange
        var request = new CreateAccountRequest
        {
            Name = "Dr. De Vries",
            Email = "devries@ziekenhuis.nl",
            Password = "!Test2026",
            Role = "Specialist",
            Specializations = new List<string> { "Cardiologie", "Neurologie" }
        };

        // Act
        var errors = await _service.CreateEmployeeAccountAsync(request);

        // Assert
        Assert.IsTrue(errors.Any(e => e.Field == "specializations"));
        _mockUserRepository.Verify(r => r.CreateStaffAccountAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }
    
    [TestMethod]
    [TestProperty("BEH-01", "AC2")]
    public async Task TC_BEH_02_ChangeUserRoleAsync_UnknownSpecialization_ReturnsSpecializationsErrorAndChangesNothing()
    {
        // Arrange
        var user = new User { Id = "user-emp-1", Email = "medewerker@ziekenhuis.nl", Name = "Sanne de Boer" };
        _mockUserRepository.Setup(r => r.GetByIdAsync("user-emp-1")).ReturnsAsync(user);
        _mockUserRepository.Setup(r => r.GetRolesAsync("user-emp-1")).ReturnsAsync(new List<string> { "Medewerker" });

        // Act
        var errors = await _service.ChangeUserRoleAsync("user-emp-1", "Specialist", new List<string> { "Cardiologie", "Neurologie" });

        // Assert
        Assert.IsTrue(errors.Any(e => e.Field == "specializations"));
        _mockUserRepository.Verify(r => r.RemoveFromRolesAsync(It.IsAny<string>(), It.IsAny<IEnumerable<string>>()), Times.Never);
        _mockUserRepository.Verify(r => r.AddToRoleAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [TestMethod]
    [TestProperty("BEH-01", "AC3")]
    public async Task TC_BEH_03_ChangeUserRoleAsync_MedewerkerToSpecialist_ReplacesRoleAndCreatesEmployeeWithName()
    {
        // Arrange
        var user = new User { Id = "user-emp-1", Email = "medewerker@ziekenhuis.nl", Name = "Sanne de Boer" };

        _mockUserRepository.Setup(r => r.GetByIdAsync("user-emp-1")).ReturnsAsync(user);
        _mockUserRepository.Setup(r => r.GetRolesAsync("user-emp-1")).ReturnsAsync(new List<string> { "Medewerker" });
        _mockEmployeeRepository.Setup(r => r.GetByUserIdAsync("user-emp-1")).ReturnsAsync((Employee?)null);

        // Act
        var errors = await _service.ChangeUserRoleAsync("user-emp-1", "Specialist", new List<string> { "Cardiologie" });

        // Assert
        Assert.AreEqual(0, errors.Count);
        _mockUserRepository.Verify(r => r.RemoveFromRolesAsync("user-emp-1", It.Is<IEnumerable<string>>(roles => roles.Contains("Medewerker"))), Times.Once);
        _mockUserRepository.Verify(r => r.AddToRoleAsync("user-emp-1", "Specialist"), Times.Once);
        _mockEmployeeRepository.Verify(r => r.AddAsync(It.Is<Employee>(e =>
            e.UserId == "user-emp-1" &&
            e.Name == "Sanne de Boer" &&
            e.Specializations.Any(s => s.Specialization == "Cardiologie"))), Times.Once);
    }
    
    [TestMethod]
    [TestProperty("BEH-01", "AC3")]
    public async Task TC_BEH_03_ChangeUserRoleAsync_PatientAndMedewerkerToHuisarts_RemovesOnlyMedewerkerAndKeepsPatient()
    {
        // Arrange: a medewerker who is also a patient in this hospital
        var user = new User { Id = "user-1", Email = "sanne@ziekenhuis.nl", Name = "Sanne de Boer" };
        _mockUserRepository.Setup(r => r.GetByIdAsync("user-1")).ReturnsAsync(user);
        _mockUserRepository.Setup(r => r.GetRolesAsync("user-1")).ReturnsAsync(new List<string> { "Patient", "Medewerker" });

        // Act
        var errors = await _service.ChangeUserRoleAsync("user-1", "Huisarts", new List<string>());

        // Assert
        Assert.AreEqual(0, errors.Count);
        _mockUserRepository.Verify(r => r.RemoveFromRolesAsync("user-1", It.Is<IEnumerable<string>>(roles =>
            roles.Contains("Medewerker") && !roles.Contains("Patient"))), Times.Once);
        _mockUserRepository.Verify(r => r.AddToRoleAsync("user-1", "Huisarts"), Times.Once);
    }
    
    [TestMethod]
    [TestProperty("BEH-01", "AC3")]
    [DataRow("Huisarts")]
    [DataRow("Medewerker")]
    public async Task TC_BEH_03_ChangeUserRoleAsync_ToHuisartsOrMedewerker_CreatesNoEmployee(string newRole)
    {
        // Arrange
        var user = new User { Id = "user-1", Email = "jan@ziekenhuis.nl", Name = "Jan de Wit" };
        _mockUserRepository.Setup(r => r.GetByIdAsync("user-1")).ReturnsAsync(user);
        _mockUserRepository.Setup(r => r.GetRolesAsync("user-1")).ReturnsAsync(new List<string> { "Patient" });
        _mockEmployeeRepository.Setup(r => r.GetByUserIdAsync("user-1")).ReturnsAsync((Employee?)null);

        // Act
        var errors = await _service.ChangeUserRoleAsync("user-1", newRole, new List<string>());

        // Assert
        Assert.AreEqual(0, errors.Count);
        _mockUserRepository.Verify(r => r.AddToRoleAsync("user-1", newRole), Times.Once);
        _mockEmployeeRepository.Verify(r => r.AddAsync(It.IsAny<Employee>()), Times.Never);
    }
    
    [TestMethod]
    [TestProperty("BEH-01", "AC3")]
    public async Task TC_BEH_03_ChangeUserRoleAsync_SpecialistToMedewerker_ClearsSpecializations()
    {
        // Arrange
        var user = new User { Id = "user-spec-1", Email = "cardioloog@ziekenhuis.nl", Name = "Dr. De Vries" };
        var employee = new Employee { EmployeeId = 7, UserId = "user-spec-1", Name = "Dr. De Vries", Specialization = "Cardiologie" };

        _mockUserRepository.Setup(r => r.GetByIdAsync("user-spec-1")).ReturnsAsync(user);
        _mockUserRepository.Setup(r => r.GetRolesAsync("user-spec-1")).ReturnsAsync(new List<string> { "Specialist" });
        _mockEmployeeRepository.Setup(r => r.GetByUserIdAsync("user-spec-1")).ReturnsAsync(employee);

        // Act
        var errors = await _service.ChangeUserRoleAsync("user-spec-1", "Medewerker", new List<string>());

        // Assert
        Assert.AreEqual(0, errors.Count);
        _mockEmployeeRepository.Verify(r => r.UpdateAsync(It.Is<Employee>(e => e.Specialization == "")), Times.Once);
        _mockEmployeeRepository.Verify(r => r.AddAsync(It.IsAny<Employee>()), Times.Never);
        _mockEmployeeRepository.Verify(r => r.SetSpecializationsAsync(7, It.Is<IEnumerable<string>>(list => !list.Any())), Times.Once);
    }
    
    [TestMethod]
    [TestProperty("BEH-01", "Rol")]
    [DataRow("Beheerder")]
    [DataRow("Patient")]
    [DataRow("")]
    public async Task ChangeUserRoleAsync_RoleNotAllowed_ReturnsRoleErrorAndChangesNothing(string role)
    {
        // Arrange: an existing medewerker, so the only problem is the new role
        var user = new User { Id = "user-emp-1", Email = "medewerker@ziekenhuis.nl", Name = "Sanne de Boer" };
        _mockUserRepository.Setup(r => r.GetByIdAsync("user-emp-1")).ReturnsAsync(user);
        _mockUserRepository.Setup(r => r.GetRolesAsync("user-emp-1")).ReturnsAsync(new List<string> { "Medewerker" });

        // Act
        var errors = await _service.ChangeUserRoleAsync("user-emp-1", role, new List<string>());

        // Assert
        Assert.IsTrue(errors.Any(e => e.Field == "role"));
        _mockUserRepository.Verify(r => r.RemoveFromRolesAsync(It.IsAny<string>(), It.IsAny<IEnumerable<string>>()), Times.Never);
        _mockUserRepository.Verify(r => r.AddToRoleAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [TestMethod]
    [TestProperty("BEH-01", "AC4")]
    public async Task TC_BEH_04_CreateEmployeeAccountAsync_ExistingEmail_ReturnsErrorAndCreatesNoSecondAccount()
    {
        // Arrange
        var request = new CreateAccountRequest
        {
            Name = "Dr. Dubbel",
            Email = "bestaat@ziekenhuis.nl",
            Password = "!Test2026",
            Role = "Huisarts"
        };

        _mockUserRepository.Setup(r => r.GetByEmailAsync("bestaat@ziekenhuis.nl")).ReturnsAsync(new User { Id = "bestaand-1", Email = "bestaat@ziekenhuis.nl" });

        // Act
        var errors = await _service.CreateEmployeeAccountAsync(request);

        // Assert
        Assert.IsTrue(errors.Count > 0);
        Assert.IsTrue(errors.Any(e => e.Field == "email"));
        _mockUserRepository.Verify(r => r.CreateStaffAccountAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [TestMethod]
    [TestProperty("BEH-01", "AC5")]
    public async Task TC_BEH_03_ChangeUserRoleAsync_ExistingPatientBecomesSpecialist_KeepsPatientRoleAndAddsSpecialist()
    {
        // Arrange
        var patientUser = new User { Id = "user-pat-1", Email = "patient.arts@ziekenhuis.nl" };
        _mockUserRepository.Setup(r => r.GetByIdAsync("user-pat-1")).ReturnsAsync(patientUser);
        _mockUserRepository.Setup(r => r.GetRolesAsync("user-pat-1")).ReturnsAsync(new List<string> { "Patient" });
        _mockEmployeeRepository.Setup(r => r.GetByUserIdAsync("user-pat-1")).ReturnsAsync((Employee?)null);
        _mockPatientRepository.Setup(r => r.GetByUserIdAsync("user-pat-1")).ReturnsAsync(new Patient { BSN = "123456782", UserId = "user-pat-1", FirstName = "Jan", LastName = "Jansen" });

        // Act
        var errors = await _service.ChangeUserRoleAsync("user-pat-1", "Specialist", new List<string> { "Chirurgie" });

        // Assert
        Assert.AreEqual(0, errors.Count);
        _mockUserRepository.Verify(r => r.RemoveFromRolesAsync(It.IsAny<string>(), It.IsAny<IEnumerable<string>>()), Times.Never);
        _mockUserRepository.Verify(r => r.AddToRoleAsync("user-pat-1", "Specialist"), Times.Once);
        _mockEmployeeRepository.Verify(r => r.AddAsync(It.Is<Employee>(e => e.UserId == "user-pat-1" && e.Name == "Jan Jansen")), Times.Once);
    }
    
    [TestMethod]
    [TestProperty("BEH-01", "Rol")]
    [DataRow("Beheerder")]
    [DataRow("Patient")]
    [DataRow("")]
    public async Task CreateEmployeeAccountAsync_RoleNotAllowed_ReturnsRoleErrorAndCreatesNothing(string role)
    {
        // Arrange
        var request = new CreateAccountRequest
        {
            Name = "Dr. Bakker",
            Email = "nieuw@ziekenhuis.nl",
            Password = "!Test2026",
            Role = role
        };

        // Act
        var errors = await _service.CreateEmployeeAccountAsync(request);

        // Assert
        Assert.IsTrue(errors.Any(e => e.Field == "role"));
        _mockUserRepository.Verify(r => r.CreateStaffAccountAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }
    
    [TestMethod]
    [TestProperty("BEH-01", "Filter")]
    public async Task GetAllUsersAsync_FilterOnSpecialization_ReturnsOnlySpecialistsWithThatSpecialization()
    {
        // Arrange
        SetupOverview();
        var filter = new UserFilter { Specialization = "Cardiologie" };

        // Act
        var users = await _service.GetAllUsersAsync(filter);

        // Assert
        Assert.AreEqual(1, users.Count);
        Assert.AreEqual("user-1", users[0].Id);
    }
    
    private void SetupOverview()
    {
        _mockUserRepository.Setup(r => r.GetAllUsersWithRolesAsync()).ReturnsAsync(
        [
            new UserRoleOverview("user-1", "Dr. De Vries", "devries@ziekenhuis.nl", ["Specialist"], ["Cardiologie", "Chirurgie"]),
            new UserRoleOverview("user-2", "Amber de Geel", "amber@praktijk.nl", ["Huisarts"], []),
            new UserRoleOverview("user-3", "Jan Jansen", "jan@mail.nl", ["Patient"], [])
        ]);
    }
    
    [TestMethod]
    [TestProperty("BEH-01", "Filter")]
    public async Task GetAllUsersAsync_FilterOnRole_ReturnsOnlyAccountsWithThatRole()
    {
        // Arrange
        SetupOverview();
        var filter = new UserFilter { Role = "Huisarts" };

        // Act
        var users = await _service.GetAllUsersAsync(filter);

        // Assert
        Assert.AreEqual(1, users.Count);
        Assert.AreEqual("user-2", users[0].Id);
    }
}