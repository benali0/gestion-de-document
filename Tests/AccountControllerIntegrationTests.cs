using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using gestion_de_document.Data;
using gestion_de_document.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace gestion_de_document.Tests;

/// <summary>
/// Tests d'intégration pour la migration du groupe Account vers MVC
/// Valide les requirements 3.5, 6.5, 12.4
/// </summary>
public class AccountControllerIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public AccountControllerIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    private HttpClient CreateClient(bool authenticated = false, string role = "Student", int userId = 1)
    {
        var client = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureTestServices(services =>
            {
                // Remplacer la base de données SQLite par InMemory pour les tests
                var descriptor = services.SingleOrDefault(
                    d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
                if (descriptor != null)
                {
                    services.Remove(descriptor);
                }

                services.AddDbContext<AppDbContext>(options =>
                {
                    options.UseInMemoryDatabase("TestDb_" + Guid.NewGuid());
                });

                // Initialiser la base de données de test
                var sp = services.BuildServiceProvider();
                using var scope = sp.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                SeedTestData(db);

                // Configurer l'authentification de test si nécessaire
                if (authenticated)
                {
                    services.AddAuthentication("TestAuth")
                        .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("TestAuth", options =>
                        {
                            options.ClaimsIssuer = "TestAuth";
                        });
                }
            });
        }).CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        if (authenticated)
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("TestAuth");
        }

        return client;
    }

    private void SeedTestData(AppDbContext db)
    {
        // Créer un département de test
        var dept = new Departement
        {
            Id = 1,
            Name = "Informatique",
            IsActive = true
        };
        db.Departements.Add(dept);

        // Créer des utilisateurs de test
        var student = new User
        {
            Id = 1,
            Nom = "Dupont",
            Prenom = "Jean",
            Email = "student@test.com",
            PasswordHash = BCryptHelper.HashPassword("Password123"),
            Role = UserRole.Student,
            Matricule = "STU001",
            Classe = "L3",
            DepartementId = 1
        };

        var admin = new User
        {
            Id = 2,
            Nom = "Admin",
            Prenom = "Super",
            Email = "admin@test.com",
            PasswordHash = BCryptHelper.HashPassword("Admin123"),
            Role = UserRole.Admin,
            DepartementId = 1
        };

        db.Users.AddRange(student, admin);
        db.SaveChanges();
    }

    #region Login Tests

    [Fact]
    public async Task Login_GET_ReturnsLoginView()
    {
        // Arrange
        var client = CreateClient();

        // Act
        var response = await client.GetAsync("/mvc/Account/Login");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var content = await response.Content.ReadAsStringAsync();
        Assert.Contains("Login", content);
    }

    [Fact]
    public async Task Login_POST_WithValidCredentials_RedirectsBasedOnRole()
    {
        // Arrange
        var client = CreateClient();
        var formData = new Dictionary<string, string>
        {
            ["Email"] = "student@test.com",
            ["Password"] = "Password123"
        };
        var content = new FormUrlEncodedContent(formData);

        // Act
        var response = await client.PostAsync("/mvc/Account/Login", content);

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        // Student devrait être redirigé vers Home/Dashboard
        Assert.Contains("/Home/Dashboard", response.Headers.Location?.ToString() ?? "");
    }

    [Fact]
    public async Task Login_POST_WithAdminCredentials_RedirectsToAdminDashboard()
    {
        // Arrange
        var client = CreateClient();
        var formData = new Dictionary<string, string>
        {
            ["Email"] = "admin@test.com",
            ["Password"] = "Admin123"
        };
        var content = new FormUrlEncodedContent(formData);

        // Act
        var response = await client.PostAsync("/mvc/Account/Login", content);

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        // Admin devrait être redirigé vers Admin/Dashboard
        Assert.Contains("/Admin/Dashboard", response.Headers.Location?.ToString() ?? "");
    }

    [Fact]
    public async Task Login_POST_WithInvalidCredentials_ReturnsErrorMessage()
    {
        // Arrange
        var client = CreateClient();
        var formData = new Dictionary<string, string>
        {
            ["Email"] = "student@test.com",
            ["Password"] = "WrongPassword"
        };
        var content = new FormUrlEncodedContent(formData);

        // Act
        var response = await client.PostAsync("/mvc/Account/Login", content);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var responseContent = await response.Content.ReadAsStringAsync();
        Assert.Contains("Email ou mot de passe incorrect", responseContent);
    }

    #endregion

    #region Register Tests

    [Fact]
    public async Task Register_GET_ReturnsRegisterView()
    {
        // Arrange
        var client = CreateClient();

        // Act
        var response = await client.GetAsync("/mvc/Account/Register");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var content = await response.Content.ReadAsStringAsync();
        Assert.Contains("Register", content);
    }

    [Fact]
    public async Task Register_POST_WithNewEmail_CreatesAccount()
    {
        // Arrange
        var client = CreateClient();
        var formData = new Dictionary<string, string>
        {
            ["Nom"] = "Martin",
            ["Prenom"] = "Pierre",
            ["Email"] = "newuser@test.com",
            ["Password"] = "Password123",
            ["ConfirmPassword"] = "Password123",
            ["Role"] = "Student",
            ["Matricule"] = "STU002",
            ["Classe"] = "L2",
            ["DepartementId"] = "1"
        };
        var content = new FormUrlEncodedContent(formData);

        // Act
        var response = await client.PostAsync("/mvc/Account/Register", content);

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Account/Login", response.Headers.Location?.ToString() ?? "");
    }

    [Fact]
    public async Task Register_POST_WithExistingEmail_ReturnsError()
    {
        // Arrange
        var client = CreateClient();
        var formData = new Dictionary<string, string>
        {
            ["Nom"] = "Dupont",
            ["Prenom"] = "Jean",
            ["Email"] = "student@test.com", // Email déjà existant
            ["Password"] = "Password123",
            ["ConfirmPassword"] = "Password123",
            ["Role"] = "Student",
            ["Matricule"] = "STU003",
            ["Classe"] = "L2",
            ["DepartementId"] = "1"
        };
        var content = new FormUrlEncodedContent(formData);

        // Act
        var response = await client.PostAsync("/mvc/Account/Register", content);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var responseContent = await response.Content.ReadAsStringAsync();
        Assert.Contains("Cet email est déjà utilisé", responseContent);
    }

    #endregion

    #region Profile Tests

    [Fact]
    public async Task Profile_GET_WithoutAuth_RedirectsToLogin()
    {
        // Arrange
        var client = CreateClient(authenticated: false);

        // Act
        var response = await client.GetAsync("/mvc/Account/Profile");

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Account/Login", response.Headers.Location?.ToString() ?? "");
    }

    [Fact]
    public async Task Profile_GET_WithAuth_ReturnsProfileView()
    {
        // Arrange
        var client = CreateClient(authenticated: true);

        // Act
        var response = await client.GetAsync("/mvc/Account/Profile");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var content = await response.Content.ReadAsStringAsync();
        Assert.Contains("Profile", content);
    }

    [Fact]
    public async Task Profile_POST_WithAuth_UpdatesUserData()
    {
        // Arrange
        var client = CreateClient(authenticated: true);
        var formData = new Dictionary<string, string>
        {
            ["Nom"] = "Dupont Updated",
            ["Prenom"] = "Jean Updated",
            ["Email"] = "student@test.com",
            ["Matricule"] = "STU001",
            ["Classe"] = "M1",
            ["DepartementId"] = "1"
        };
        var content = new FormUrlEncodedContent(formData);

        // Act
        var response = await client.PostAsync("/mvc/Account/Profile", content);

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Account/Profile", response.Headers.Location?.ToString() ?? "");
    }

    #endregion

    #region Logout Tests

    [Fact]
    public async Task Logout_POST_RedirectsToLogin()
    {
        // Arrange
        var client = CreateClient(authenticated: true);
        var content = new FormUrlEncodedContent(new Dictionary<string, string>());

        // Act
        var response = await client.PostAsync("/mvc/Account/Logout", content);

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Account/Login", response.Headers.Location?.ToString() ?? "");
    }

    #endregion

    #region AccessDenied Tests

    [Fact]
    public async Task AccessDenied_GET_ReturnsAccessDeniedView()
    {
        // Arrange
        var client = CreateClient();

        // Act
        var response = await client.GetAsync("/mvc/Account/AccessDenied");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var content = await response.Content.ReadAsStringAsync();
        Assert.Contains("AccessDenied", content);
    }

    #endregion

    #region Authentication Claims Tests

    [Fact]
    public async Task Login_POST_CreatesCookieWithCorrectClaims()
    {
        // Arrange
        var client = CreateClient();
        var formData = new Dictionary<string, string>
        {
            ["Email"] = "student@test.com",
            ["Password"] = "Password123"
        };
        var content = new FormUrlEncodedContent(formData);

        // Act
        var response = await client.PostAsync("/mvc/Account/Login", content);

        // Assert
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        
        // Vérifier que le cookie d'authentification est créé
        Assert.True(response.Headers.Contains("Set-Cookie"));
        var cookies = response.Headers.GetValues("Set-Cookie");
        Assert.Contains(cookies, c => c.Contains("CookieAuth"));
    }

    #endregion
}

/// <summary>
/// Handler d'authentification de test pour simuler un utilisateur authentifié
/// </summary>
public class TestAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public TestAuthHandler(
        Microsoft.Extensions.Options.IOptionsMonitor<AuthenticationSchemeOptions> options,
        Microsoft.Extensions.Logging.ILoggerFactory logger,
        System.Text.Encodings.Web.UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "1"),
            new Claim(ClaimTypes.Name, "Jean Dupont"),
            new Claim(ClaimTypes.Email, "student@test.com"),
            new Claim(ClaimTypes.Role, "Student"),
            new Claim("Role", "Student")
        };

        var identity = new ClaimsIdentity(claims, "TestAuth");
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, "TestAuth");

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
