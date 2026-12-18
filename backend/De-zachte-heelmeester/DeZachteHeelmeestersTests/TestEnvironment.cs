using De_zachte_heelmeester;
using De_zachte_heelmeester.Data;
using De_zachte_heelmeester.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
namespace DeZachteHeelmeestersTests;

/// <summary>
/// Starts the API once for all integration tests, with its own test database in LocalDB.
/// </summary>
[TestClass]
public class TestEnvironment
{
    private const string TestDatabaseName = "De zachte heelmasters - Test";

    // Another SQL Server can be set with TEST_DB_CONNECTION, for example Docker on a Mac.
    // Without it the tests use LocalDB.
    private static readonly string TestConnectionString =
        Environment.GetEnvironmentVariable("TEST_DB_CONNECTION")
        ?? "Server=(localdb)\\MSSQLLocalDB;Database=" + TestDatabaseName + ";Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";
    
    public static WebApplicationFactory<Program> Api { get; private set; } = null!;

    [AssemblyInitialize]
    public static async Task StartAsync(TestContext _)
    {
        // Delete the old test database before the API starts. The API runs the migrations when it starts,
        // and old test data can block a new migration. This connection only points to the test database.
        var testDatabaseOptions = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(TestConnectionString)
            .Options;
        await using (var oldDb = new ApplicationDbContext(testDatabaseOptions))
        {
            await oldDb.Database.EnsureDeletedAsync();
        }

        // The API also reads the connection string from environment variables, so it uses the test database.
        Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection", TestConnectionString);
        // Tests never use your own settings: no email verification and no real email
        Api = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, config) =>
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Login:RequireEmailVerification"] = "false",
                    ["Smtp:Host"] = ""
                })));

        using var scope = Api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        // Safety check: the tests may only write to the test database.
        if (db.Database.GetConnectionString()?.Contains(TestDatabaseName) != true)
        {
            throw new InvalidOperationException("The tests are not using the test database. Stopped to protect data.");
        }

        // Create the tables, then the roles (the seeder no longer runs migrations)
        await db.Database.MigrateAsync();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        await DbSeeder.SeedAsync(db, roleManager);
    }

    [AssemblyCleanup]
    public static void Stop() => Api.Dispose();

    /// <summary>
    /// A client that behaves like a browser: it keeps cookies but does not follow redirects, so the test sees the real status code of the API.
    /// </summary>
    public static HttpClient CreateClient() =>
        Api.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    /// <summary>
    /// Creates a test user with a unique email address and the given role. Returns the email address.
    /// </summary>
    public static async Task<string> CreateUserAsync(string role, string password)
    {
        var email = $"test-{Guid.NewGuid():N}@test.nl";

        using var scope = Api.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();

        var user = new User { UserName = email, Email = email };
        var created = await userManager.CreateAsync(user, password);
        Assert.IsTrue(created.Succeeded, "The test user could not be created.");

        await userManager.AddToRoleAsync(user, role);
        return email;
    }

    /// <summary>
    /// Creates a test user with a unique email address and the given roles, or no role at all (LOG-05).
    /// Returns the email address.
    /// </summary>
    public static async Task<string> CreateUserWithRolesAsync(string password, params string[] roles)
    {
        var email = $"test-{Guid.NewGuid():N}@test.nl";

        using var scope = Api.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();

        var user = new User { UserName = email, Email = email };
        var created = await userManager.CreateAsync(user, password);
        Assert.IsTrue(created.Succeeded, "The test user could not be created.");

        if (roles.Length > 0)
        {
            await userManager.AddToRolesAsync(user, roles);
        }

        return email;
    }
}