using De_zachte_heelmeester.Data;
using De_zachte_heelmeester.Models;
using De_zachte_heelmeester.Repositories;
using De_zachte_heelmeester.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace De_zachte_heelmeester
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Database
            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(
                    builder.Configuration.GetConnectionString("DefaultConnection")
                )
            );

            // ASP.NET Identity
            builder.Services.AddIdentityCore<User>(options =>
            {
                options.Password.RequireDigit = true;
                options.Password.RequiredLength = 8;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireNonAlphanumeric = true;

                options.User.RequireUniqueEmail = true;
            })
            .AddRoles<IdentityRole>()
            .AddSignInManager()
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

            // Authentication with the standard Identity cookie
            builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();

            builder.Services.ConfigureApplicationCookie(options =>
            {
                options.Cookie.HttpOnly = true;

                options.Events.OnRedirectToLogin = context =>
                // An API returns a status code instead of redirecting to a login page
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                };
                options.Events.OnRedirectToAccessDenied = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return Task.CompletedTask;
                };
            });

            // Add services to the container
            builder.Services.AddControllers();
            builder.Services.AddOpenApi();

            builder.Services.AddDataProtection();

            // LOG-04: login codes
            builder.Services.AddSingleton(TimeProvider.System);
            builder.Services.AddScoped<ILoginCodeRepository, LoginCodeRepository>();
            builder.Services.AddScoped<ILoginCodeService, LoginCodeService>();
            builder.Services.Configure<TestDataOptions>(builder.Configuration.GetSection("TestData"));
            builder.Services.AddScoped<ITestReferralService, TestReferralService>();

            // LOG-05: log in with the roles of the user, or with only the role he chose
            builder.Services.AddScoped<IRoleSignInService, RoleSignInService>();
            // Identity renews the login cookie now and then. The chosen role has to stay, otherwise he gets all his roles back.
            builder.Services.Configure<SecurityStampValidatorOptions>(options =>
                options.OnRefreshingPrincipal = context =>
                {
                    var activeRole = context.CurrentPrincipal?.FindFirst(ActiveRole.ClaimType)?.Value;
                    if (activeRole != null && context.NewPrincipal != null)
                    {
                        ActiveRole.Keep(context.NewPrincipal, activeRole);
                    }
                    return Task.CompletedTask;
                });

            // Real email when a mail server is set, otherwise the email goes into the database
            builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection("Smtp"));
            builder.Services.AddScoped<IMailService>(services =>
            {
                var smtp = services.GetRequiredService<IOptions<SmtpOptions>>().Value;
                return string.IsNullOrEmpty(smtp.Host)
                    ? ActivatorUtilities.CreateInstance<DatabaseMailService>(services)
                    : ActivatorUtilities.CreateInstance<SmtpMailService>(services);
            });

            builder.Services.AddScoped<IPatientRepository, PatientRepository>();
            builder.Services.AddScoped<IUserRepository, UserRepository>();
            builder.Services.AddScoped<IRegistrationService, RegistrationService>();
            builder.Services.AddScoped<IEmployeeRepository, EmployeeRepository>();
            builder.Services.AddScoped<ITimeSlotRepository, TimeSlotRepository>();
            builder.Services.AddScoped<IReferralRepository, ReferralRepository>();
            builder.Services.AddScoped<IAppointmentRepository, AppointmentRepository>();
            builder.Services.AddScoped<IAppointmentService, AppointmentService>();
            builder.Services.AddScoped<ICareTreatmentRepository, CareTreatmentRepository>();
            builder.Services.AddScoped<IReferralService, ReferralService>();
            builder.Services.AddScoped<IAppointmentChangeService, AppointmentChangeService>();
            builder.Services.Configure<LoginOptions>(builder.Configuration.GetSection("Login"));
            builder.Services.AddScoped<IPlanningService, PlanningService>();
            builder.Services.AddScoped<IPatientAccessRepository, PatientAccessRepository>();
            builder.Services.AddScoped<IPatientAccessService, PatientAccessService>();
            builder.Services.AddScoped<IMedicalRecordRepository, MedicalRecordRepository>();
            builder.Services.AddScoped<IMedicalRecordService, MedicalRecordService>();
            builder.Services.AddScoped<IAccessRequestRepository, AccessRequestRepository>();
            builder.Services.AddScoped<IAccessRequestService, AccessRequestService>();

            builder.Services.AddCors(options =>
            {
                options.AddPolicy("VueFrontend", policy =>
                {
                    policy.WithOrigins("http://localhost:5173")
                        .AllowAnyHeader()
                        .AllowAnyMethod();
                });
            });
            var app = builder.Build();

            // Database: migrations only locally (online the pipeline does this), roles always
            using (var scope = app.Services.CreateScope())
            {
                var context = scope.ServiceProvider
                    .GetRequiredService<ApplicationDbContext>();
                var roleManager = scope.ServiceProvider
                    .GetRequiredService<RoleManager<IdentityRole>>();

                if (app.Environment.IsDevelopment())
                {
                    await context.Database.MigrateAsync();
                }

                await DbSeeder.SeedAsync(context, roleManager);

                // Test data: locally, and on acceptatie when TestData:Password is set there.
                // Never set TestData:Password on production. The password is not in the code.
                var testPassword = app.Configuration[DbSeeder.TestPasswordSetting];

                if (!string.IsNullOrEmpty(testPassword))
                {
                    var userManager = scope.ServiceProvider
                        .GetRequiredService<UserManager<User>>();

                    // Optional: a real address, so the test accounts can receive email (see DbSeeder)
                    var testEmail = app.Configuration["TestData:Email"];

                    await DbSeeder.SeedTestDataAsync(context, userManager, testPassword, testEmail);
                }
                else if (app.Environment.IsDevelopment())
                {
                    app.Logger.LogWarning("No test data: set {Setting} with dotnet user-secrets (see DbSeeder).", DbSeeder.TestPasswordSetting);
                }
            }
            // Configure HTTP request pipeline
            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi();
            }

            app.UseHttpsRedirection();
            // Serve the Vue frontend from wwwroot
            app.UseDefaultFiles();
            app.UseStaticFiles();

            app.UseCors("VueFrontend");
            app.UseAuthentication();
            app.UseAuthorization();

            app.MapControllers();
            // Health check for the deploy pipeline
            app.MapGet("/api/health", async (ApplicationDbContext db) =>
                await db.Database.CanConnectAsync()
                    ? Results.Ok(new { status = "ok" })
                    : Results.Problem("database onbereikbaar"));

            // Vue routes (like /login) go to index.html
            app.MapFallbackToFile("index.html");

            app.Run();
        }
    }
}