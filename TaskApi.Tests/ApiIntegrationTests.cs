using System.Net.Http.Json;
using System.Text.Json;
using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Identity;
using TaskTracker.Repositories;
using TaskTracker.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using TaskTracker.Services;
using TaskTracker.Data;

[Collection("Database tests")]
public class ApiIntegrationTests :
    IClassFixture<PostgreSqlContainerFixture>,
    IAsyncLifetime
{
    private readonly CustomWebApplicationFactory _factory;
    private HttpClient _client = null!;

    public ApiIntegrationTests(PostgreSqlContainerFixture fixture)
    {
        _factory = fixture.Factory;
    }

    public Task InitializeAsync()
    {
        _client = _factory.CreateClient();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task GetTasks_ReturnsCorrectPaginationMetadata()
    {
        // Arrange
        var email = $"pagination-{Guid.NewGuid()}@example.com";
        const string password = "StrongPassword123!";

        await _client.PostAsJsonAsync(
            "/api/auth/register",
            new { Email = email, Password = password });

        var loginResponse = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new { Email = email, Password = password });

        var loginData = await loginResponse.Content.ReadFromJsonAsync<JsonElement>();
        var token = loginData.GetProperty("token").GetString();

        _client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await _client.GetAsync("/api/tasks?page=1&pageSize=5");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(1, result.GetProperty("page").GetInt32());
        Assert.Equal(5, result.GetProperty("pageSize").GetInt32());
        Assert.Equal(0, result.GetProperty("totalCount").GetInt32());
        Assert.Empty(result.GetProperty("items").EnumerateArray());
    }


    [Fact]
    public async Task GetTasks_ReturnsCorrectPagesWithDistinctItems()
    {
        // Arrange
        var email = $"pagination-{Guid.NewGuid()}@example.com";
        const string password = "StrongPassword123!";

        var registerResponse = await _client.PostAsJsonAsync(
            "/api/auth/register",
            new { Email = email, Password = password });

        Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);

        var loginResponse = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new { Email = email, Password = password });

        var loginData = await loginResponse.Content.ReadFromJsonAsync<JsonElement>();
        var token = loginData.GetProperty("token").GetString();

        _client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        // Create 3 tasks
        for (var i = 1; i <= 3; i++)
        {
            var createResponse = await _client.PostAsJsonAsync(
                "/api/tasks",
                new { Title = $"Pagination Task {i}", Priority = 1 });

            Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        }

        // Act
        var page1Response = await _client.GetAsync(
            "/api/tasks?page=1&pageSize=2");

        var page2Response = await _client.GetAsync(
            "/api/tasks?page=2&pageSize=2");

        // Assert
        Assert.Equal(HttpStatusCode.OK, page1Response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, page2Response.StatusCode);

        var page1 = await page1Response.Content.ReadFromJsonAsync<JsonElement>();
        var page2 = await page2Response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(1, page1.GetProperty("page").GetInt32());
        Assert.Equal(2, page2.GetProperty("page").GetInt32());

        Assert.Equal(3, page1.GetProperty("totalCount").GetInt32());
        Assert.Equal(3, page2.GetProperty("totalCount").GetInt32());

        var page1Items = page1.GetProperty("items").EnumerateArray().ToList();
        var page2Items = page2.GetProperty("items").EnumerateArray().ToList();

        Assert.Equal(2, page1Items.Count);
        Assert.Single(page2Items);

        var page1Ids = page1Items
            .Select(item => item.GetProperty("id").GetInt32())
            .ToHashSet();

        var page2Ids = page2Items
            .Select(item => item.GetProperty("id").GetInt32())
            .ToHashSet();

        Assert.Empty(page1Ids.Intersect(page2Ids));
    }


    [Fact]
    public async Task GetTasks_Search_ReturnsOnlyMatchingTasks()
    {
        var email = $"search-{Guid.NewGuid()}@example.com";
        const string password = "StrongPassword123!";

        await _client.PostAsJsonAsync(
            "/api/auth/register",
            new { Email = email, Password = password });

        var loginResponse = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new { Email = email, Password = password });

        var loginData = await loginResponse.Content.ReadFromJsonAsync<JsonElement>();
        var token = loginData.GetProperty("token").GetString();

        _client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        await _client.PostAsJsonAsync("/api/tasks",
            new { Title = "Team Meeting", Priority = 1 });

        await _client.PostAsJsonAsync("/api/tasks",
            new { Title = "Buy groceries", Priority = 1 });

        await _client.PostAsJsonAsync("/api/tasks",
            new { Title = "100% Complete", Priority = 1 });

        await _client.PostAsJsonAsync("/api/tasks",
            new { Title = "Task_One", Priority = 1 });

        // Case-insensitive search
        var response = await _client.GetAsync("/api/tasks?search=mEeTiNg");
        var result = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(1, result.GetProperty("totalCount").GetInt32());
        Assert.Equal("Team Meeting",
            result.GetProperty("items")[0].GetProperty("title").GetString());

        // Percent must be treated literally
        response = await _client.GetAsync("/api/tasks?search=%25");
        result = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(1, result.GetProperty("totalCount").GetInt32());
        Assert.Equal("100% Complete",
            result.GetProperty("items")[0].GetProperty("title").GetString());

        // Underscore must be treated literally
        response = await _client.GetAsync("/api/tasks?search=%5F");
        result = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(1, result.GetProperty("totalCount").GetInt32());
        Assert.Equal("Task_One",
            result.GetProperty("items")[0].GetProperty("title").GetString());
    }


    [Fact]
    public async Task Login_WithLegacyPasswordHash_RehashesPassword()
    {
        const string password = "StrongPassword123!";
        var email = $"legacy-{Guid.NewGuid()}@example.com";

        var user = new User
        {
            Email = email,
            PasswordHash = string.Empty
        };

        var hasher = new PasswordHasher<User>(
            Microsoft.Extensions.Options.Options.Create(
                new PasswordHasherOptions
                {
                    CompatibilityMode = PasswordHasherCompatibilityMode.IdentityV2
                }));

        user.PasswordHash = hasher.HashPassword(user, password);

        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Users.Add(user);
            await db.SaveChangesAsync();
        }

        var legacyHash = user.PasswordHash;

        var response = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new { Email = email, Password = password });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var updatedUser = await db.Users
                .SingleAsync(u => u.Email == email);

            Assert.NotEqual(legacyHash, updatedUser.PasswordHash);
            Assert.StartsWith("AQAAAA", updatedUser.PasswordHash);
        }
    }



    [Fact]
    public async Task GetTasks_PageSizeAboveMaximum_IsCappedAt50()
    {
        var email = $"pagesize-{Guid.NewGuid()}@example.com";
        const string password = "StrongPassword123!";

        await _client.PostAsJsonAsync(
            "/api/auth/register",
            new { Email = email, Password = password });

        var loginResponse = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new { Email = email, Password = password });

        var loginData = await loginResponse.Content.ReadFromJsonAsync<JsonElement>();
        var token = loginData.GetProperty("token").GetString();

        _client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var response = await _client.GetAsync("/api/tasks?pageSize=100");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(50, result.GetProperty("pageSize").GetInt32());
    }


    [Fact]
    public async Task TaskOwner_CanCreateCompleteAndDeleteTask()
    {
        var email = $"crud-{Guid.NewGuid()}@example.com";
        const string password = "StrongPassword123!";

        await _client.PostAsJsonAsync(
            "/api/auth/register",
            new { Email = email, Password = password });

        var loginResponse = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new { Email = email, Password = password });

        var loginData = await loginResponse.Content.ReadFromJsonAsync<JsonElement>();
        var token = loginData.GetProperty("token").GetString();

        _client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        // Create
        var createResponse = await _client.PostAsJsonAsync(
            "/api/tasks",
            new { Title = "CRUD integration test", Priority = 1 });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var createdTask = await createResponse.Content.ReadFromJsonAsync<JsonElement>();
        var taskId = createdTask.GetProperty("id").GetInt32();

        // Complete
        var completeResponse = await _client.PutAsync(
        $"/api/tasks/{taskId}/complete", null);

        Assert.Equal(HttpStatusCode.NoContent, completeResponse.StatusCode);

        // Delete
        var deleteResponse = await _client.DeleteAsync($"/api/tasks/{taskId}");

        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        // Verify deletion
        var getResponse = await _client.GetAsync($"/api/tasks/{taskId}");

        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }


    [Fact]
    public async Task Login_WithValidCredentials_ReturnsToken()
    {
        var email = $"login-{Guid.NewGuid()}@example.com";
        var password = "StrongPassword123!";

        var registerResponse = await _client.PostAsJsonAsync(
            "/api/auth/register",
            new { Email = email, Password = password });

        Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);

        var loginResponse = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new { Email = email, Password = password });

        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        var result = await loginResponse.Content.ReadFromJsonAsync<
            System.Text.Json.JsonElement>();

        Assert.Equal(email, result.GetProperty("email").GetString());

        var token = result.GetProperty("token").GetString();

        Assert.False(string.IsNullOrWhiteSpace(token));
    }


    [Fact]
    public async Task GetTasks_WithoutToken_ReturnsUnauthorized()
    {
        var response = await _client.GetAsync("/api/tasks");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task Login_ExceedingRateLimit_ReturnsTooManyRequests()
    {
        // Arrange
        var email = $"ratelimit-{Guid.NewGuid()}@example.com";
        var password = "StrongPassword123!";

        var registerResponse = await _client.PostAsJsonAsync(
            "/api/auth/register",
            new { Email = email, Password = password }
        );

        Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);

        // Act & Assert: First 5 login attempts should succeed
        for (var i = 0; i < 5; i++)
        {
            var response = await _client.PostAsJsonAsync(
                "/api/auth/login",
                new { Email = email, Password = password }
            );

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        // Sixth attempt should be rate limited
        var sixthResponse = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new { Email = email, Password = password }
        );

        Assert.Equal(
            HttpStatusCode.TooManyRequests,
            sixthResponse.StatusCode
        );
    }

    [Fact]
    public async Task Login_RateLimit_IsIndependentPerEmail()
    {
        const string password = "StrongPassword123!";
        var firstEmail = $"first-{Guid.NewGuid()}@example.com";
        var secondEmail = $"second-{Guid.NewGuid()}@example.com";

        foreach (var email in new[] { firstEmail, secondEmail })
        {
            var registerResponse = await _client.PostAsJsonAsync(
                "/api/auth/register",
                new { Email = email, Password = password });

            Assert.Equal(
                HttpStatusCode.Created,
                registerResponse.StatusCode);
        }

        for (var i = 0; i < 5; i++)
        {
            using var response = await _client.PostAsJsonAsync(
                "/api/auth/login",
                new { Email = firstEmail, Password = password });

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        using var blockedResponse = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new { Email = firstEmail, Password = password });

        Assert.Equal(
            HttpStatusCode.TooManyRequests,
            blockedResponse.StatusCode);

        using var secondEmailResponse = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new { Email = secondEmail, Password = password });

        Assert.Equal(
            HttpStatusCode.OK,
            secondEmailResponse.StatusCode);
    }

    [Fact]
    public async Task GetTasks_WithValidToken_ReturnsOk()
    {
        var email = $"protected-{Guid.NewGuid()}@example.com";
        var password = "StrongPassword123!";

        await _client.PostAsJsonAsync(
            "/api/auth/register",
            new { Email = email, Password = password });

        var loginResponse = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new { Email = email, Password = password });

        var loginResult = await loginResponse.Content.ReadFromJsonAsync<
            System.Text.Json.JsonElement>();

        var token = loginResult.GetProperty("token").GetString();

        _client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer",
                token);

        var response = await _client.GetAsync("/api/tasks");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }


    [Fact]
    public async Task GetTask_BelongingToAnotherUser_ReturnsNotFound()
    {
        const string password = "StrongPassword123!";

        // Register User A
        var emailA = $"owner-{Guid.NewGuid()}@example.com";

        await _client.PostAsJsonAsync(
            "/api/auth/register",
            new { Email = emailA, Password = password });

        // Login User A
        var loginA = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new { Email = emailA, Password = password });

        var resultA = await loginA.Content.ReadFromJsonAsync<
            System.Text.Json.JsonElement>();

        var tokenA = resultA.GetProperty("token").GetString();

        _client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer", tokenA);

        // User A creates a task
        var createResponse = await _client.PostAsJsonAsync(
            "/api/tasks",
            new { Title = "User A private task", Priority = 1 });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var createdTask = await createResponse.Content.ReadFromJsonAsync<
            System.Text.Json.JsonElement>();

        var taskId = createdTask.GetProperty("id").GetInt32();

        // Register and login User B
        var emailB = $"other-{Guid.NewGuid()}@example.com";

        await _client.PostAsJsonAsync(
            "/api/auth/register",
            new { Email = emailB, Password = password });

        var loginB = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new { Email = emailB, Password = password });

        var resultB = await loginB.Content.ReadFromJsonAsync<
            System.Text.Json.JsonElement>();

        var tokenB = resultB.GetProperty("token").GetString();

        // Switch to User B's token
        _client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer", tokenB);

        // User B attempts to access User A's task
        var response = await _client.GetAsync($"/api/tasks/{taskId}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }


    [Fact]
    public async Task DeleteTask_BelongingToAnotherUser_ReturnsNotFound()
    {
        const string password = "StrongPassword123!";

        // Register and login User A
        var emailA = $"delete-owner-{Guid.NewGuid()}@example.com";

        await _client.PostAsJsonAsync(
            "/api/auth/register",
            new { Email = emailA, Password = password });

        var loginA = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new { Email = emailA, Password = password });

        var resultA = await loginA.Content.ReadFromJsonAsync<
            System.Text.Json.JsonElement>();

        var tokenA = resultA.GetProperty("token").GetString();

        _client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer", tokenA);

        // User A creates a task
        var createResponse = await _client.PostAsJsonAsync(
            "/api/tasks",
            new { Title = "Private task", Priority = 1 });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var createdTask = await createResponse.Content.ReadFromJsonAsync<
            System.Text.Json.JsonElement>();

        var taskId = createdTask.GetProperty("id").GetInt32();

        // Register and login User B
        var emailB = $"delete-other-{Guid.NewGuid()}@example.com";

        await _client.PostAsJsonAsync(
            "/api/auth/register",
            new { Email = emailB, Password = password });

        var loginB = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new { Email = emailB, Password = password });

        var resultB = await loginB.Content.ReadFromJsonAsync<
            System.Text.Json.JsonElement>();

        var tokenB = resultB.GetProperty("token").GetString();

        _client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer", tokenB);

        // User B attempts to delete User A's task
        var response = await _client.DeleteAsync(
            $"/api/tasks/{taskId}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }


    [Fact]
    public async Task CompleteTask_BelongingToAnotherUser_ReturnsNotFound()
    {
        const string password = "StrongPassword123!";

        var emailA = $"complete-owner-{Guid.NewGuid()}@example.com";

        await _client.PostAsJsonAsync(
            "/api/auth/register",
            new { Email = emailA, Password = password });

        var loginA = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new { Email = emailA, Password = password });

        var resultA = await loginA.Content.ReadFromJsonAsync<
            System.Text.Json.JsonElement>();

        var tokenA = resultA.GetProperty("token").GetString();

        _client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer", tokenA);

        var createResponse = await _client.PostAsJsonAsync(
            "/api/tasks",
            new { Title = "Private task", Priority = 1 });

        var createdTask = await createResponse.Content.ReadFromJsonAsync<
            System.Text.Json.JsonElement>();

        var taskId = createdTask.GetProperty("id").GetInt32();

        var emailB = $"complete-other-{Guid.NewGuid()}@example.com";

        await _client.PostAsJsonAsync(
            "/api/auth/register",
            new { Email = emailB, Password = password });

        var loginB = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new { Email = emailB, Password = password });

        var resultB = await loginB.Content.ReadFromJsonAsync<
            System.Text.Json.JsonElement>();

        var tokenB = resultB.GetProperty("token").GetString();

        _client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer", tokenB);

        var response = await _client.PutAsync(
            $"/api/tasks/{taskId}/complete",
            null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }


    [Fact]
    public async Task GetTasks_ReturnsOnlyCurrentUsersTasks()
    {
        const string password = "StrongPassword123!";

        // User A
        var emailA = $"list-owner-{Guid.NewGuid()}@example.com";

        await _client.PostAsJsonAsync(
            "/api/auth/register",
            new { Email = emailA, Password = password });

        var loginA = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new { Email = emailA, Password = password });

        var resultA = await loginA.Content.ReadFromJsonAsync<
            System.Text.Json.JsonElement>();

        var tokenA = resultA.GetProperty("token").GetString();

        _client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer", tokenA);

        await _client.PostAsJsonAsync(
            "/api/tasks",
            new { Title = "User A task", Priority = 1 });

        // User B
        var emailB = $"list-other-{Guid.NewGuid()}@example.com";

        await _client.PostAsJsonAsync(
            "/api/auth/register",
            new { Email = emailB, Password = password });

        var loginB = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new { Email = emailB, Password = password });

        var resultB = await loginB.Content.ReadFromJsonAsync<
            System.Text.Json.JsonElement>();

        var tokenB = resultB.GetProperty("token").GetString();

        _client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer", tokenB);

        await _client.PostAsJsonAsync(
            "/api/tasks",
            new { Title = "User B task", Priority = 1 });

        // Verify User B only sees their own task
        var response = await _client.GetAsync("/api/tasks");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<
            System.Text.Json.JsonElement>();

        var items = result.GetProperty("items");

        Assert.Equal(1, items.GetArrayLength());
        Assert.Equal(
            "User B task",
            items[0].GetProperty("title").GetString());
    }


    [Fact]
    public async Task Login_WithInvalidCredentials_ReturnsUnauthorized()
    {
        var request = new
        {
            Email = $"unknown-{Guid.NewGuid()}@example.com",
            Password = "WrongPassword123!"
        };

        var response = await _client.PostAsJsonAsync(
            "/api/auth/login",
            request);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }


    [Fact]
    public async Task Login_WithIncorrectPassword_ReturnsUnauthorized()
    {
        var email = $"wrong-password-{Guid.NewGuid()}@example.com";

        var registerResponse = await _client.PostAsJsonAsync(
            "/api/auth/register",
            new
            {
                Email = email,
                Password = "StrongPassword123!"
            });

        Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);

        var loginResponse = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new
            {
                Email = email,
                Password = "IncorrectPassword123!"
            });

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            loginResponse.StatusCode);
    }



    [Fact]
    public async Task Register_WithDuplicateEmail_ReturnsConflict()
    {
        var request = new
        {
            Email = $"duplicate-{Guid.NewGuid()}@example.com",
            Password = "StrongPassword123!"
        };

        var firstResponse = await _client.PostAsJsonAsync(
            "/api/auth/register",
            request);

        var secondResponse = await _client.PostAsJsonAsync(
            "/api/auth/register",
            request);

        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);
    }


    [Theory]
    [InlineData("invalid-email")]
    [InlineData("")]
    public async Task Register_WithInvalidEmail_ReturnsBadRequest(string email)
    {
        var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            new
            {
                Email = email,
                Password = "StrongPassword123!"
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("short")]
    [InlineData("")]
    public async Task Register_WithInvalidPassword_ReturnsBadRequest(string password)
    {
        var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            new
            {
                Email = $"invalid-password-{Guid.NewGuid()}@example.com",
                Password = password
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }



    [Fact]
    public async Task GetAdminUsers_WithoutToken_ReturnsUnauthorized()
    {
        var response = await _client.GetAsync(
        "/api/admin/users?page=1&pageSize=50");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetAdminUsers_AsNormalUser_ReturnsForbidden()
    {
        var email = $"normal-{Guid.NewGuid()}@example.com";
        const string password = "StrongPassword123!";

        await _client.PostAsJsonAsync(
            "/api/auth/register",
            new { Email = email, Password = password });

        var login = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new { Email = email, Password = password });

        var loginData = await login.Content.ReadFromJsonAsync<JsonElement>();
        var token = loginData.GetProperty("token").GetString();

        _client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer", token);

        var response = await _client.GetAsync(
        "/api/admin/users?page=1&pageSize=50");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetAdminUsers_AsAdmin_ReturnsUsersWithTaskCounts()
    {
        var email = $"admin-{Guid.NewGuid()}@example.com";
        const string password = "StrongPassword123!";

        var registration = await _client.PostAsJsonAsync(
            "/api/auth/register",
            new { Email = email, Password = password });

        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);

        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var admin = await db.Users.SingleAsync(
                user => user.Email == email);

            admin.Role = "Admin";
            await db.SaveChangesAsync();
        }

        var login = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new { Email = email, Password = password });

        var loginData = await login.Content.ReadFromJsonAsync<JsonElement>();
        var token = loginData.GetProperty("token").GetString();

        _client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer", token);

        var response = await _client.GetAsync(
        "/api/admin/users?page=1&pageSize=50");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.True(result.GetProperty("totalCount").GetInt32() > 0);

        var adminResult = result.GetProperty("items")
            .EnumerateArray()
            .Single(user => user.GetProperty("email").GetString() == email);

        Assert.Equal("Admin", adminResult.GetProperty("role").GetString());
        Assert.Equal(0, adminResult.GetProperty("taskCount").GetInt32());
    }

    public Task DisposeAsync()
    {
        _client.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task Health_ReturnsOk()
    {
        var response = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }


    [Fact]
    public async Task Register_WithValidData_ReturnsCreated()
    {
        var request = new
        {
            Email = $"test-{Guid.NewGuid()}@example.com",
            Password = "StrongPassword123!"
        };

        var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<
            System.Text.Json.JsonElement>();

        Assert.True(result.GetProperty("id").GetInt32() > 0);

        Assert.Equal(
            request.Email,
            result.GetProperty("email").GetString());
    }


    [Fact]
    public async Task ReopenTask_BelongingToAnotherUser_ReturnsNotFound()
    {
        const string password = "StrongPassword123!";

        // Register and login User A
        var emailA = $"reopen-owner-{Guid.NewGuid()}@example.com";

        await _client.PostAsJsonAsync(
            "/api/auth/register",
            new { Email = emailA, Password = password });

        var loginA = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new { Email = emailA, Password = password });

        var resultA = await loginA.Content.ReadFromJsonAsync<JsonElement>();
        var tokenA = resultA.GetProperty("token").GetString();

        _client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer", tokenA);

        // User A creates and completes a task
        var createResponse = await _client.PostAsJsonAsync(
            "/api/tasks",
            new { Title = "User A task", Priority = 1 });

        var createdTask = await createResponse.Content.ReadFromJsonAsync<JsonElement>();
        var taskId = createdTask.GetProperty("id").GetInt32();

        var completeResponse = await _client.PutAsync(
            $"/api/tasks/{taskId}/complete", null);

        Assert.Equal(HttpStatusCode.NoContent, completeResponse.StatusCode);

        // Register and login User B
        var emailB = $"reopen-other-{Guid.NewGuid()}@example.com";

        await _client.PostAsJsonAsync(
            "/api/auth/register",
            new { Email = emailB, Password = password });

        var loginB = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new { Email = emailB, Password = password });

        var resultB = await loginB.Content.ReadFromJsonAsync<JsonElement>();
        var tokenB = resultB.GetProperty("token").GetString();

        _client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer", tokenB);

        // User B attempts to reopen User A's task
        var response = await _client.PutAsync(
            $"/api/tasks/{taskId}/reopen", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private async Task AuthenticateAsync(string email)
    {
        const string password = "StrongPassword123!";

        var register = await _client.PostAsJsonAsync(
            "/api/auth/register",
            new { Email = email, Password = password });

        Assert.Equal(HttpStatusCode.Created, register.StatusCode);

        var login = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new { Email = email, Password = password });

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var result = await login.Content.ReadFromJsonAsync<JsonElement>();
        var token = result.GetProperty("token").GetString();

        _client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer", token);
    }


    [Fact]
    public async Task CreateProject_WithDuplicateName_ReturnsConflict()
    {
        await AuthenticateAsync($"project-{Guid.NewGuid()}@example.com");

        var first = await _client.PostAsJsonAsync(
            "/api/projects",
            new { Name = "Work" });

        var second = await _client.PostAsJsonAsync(
            "/api/projects",
            new { Name = "Work" });

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task GetProject_BelongingToAnotherUser_ReturnsNotFound()
    {
        await AuthenticateAsync($"owner-{Guid.NewGuid()}@example.com");

        var create = await _client.PostAsJsonAsync(
            "/api/projects",
            new { Name = "Private project" });

        Assert.Equal(HttpStatusCode.Created, create.StatusCode);

        var project = await create.Content.ReadFromJsonAsync<JsonElement>();
        var projectId = project.GetProperty("id").GetInt32();

        await AuthenticateAsync($"other-{Guid.NewGuid()}@example.com");

        var response = await _client.GetAsync(
            $"/api/projects/{projectId}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task CreateTask_WithAnotherUsersProject_ReturnsNotFound()
    {
        await AuthenticateAsync($"owner-{Guid.NewGuid()}@example.com");

        var create = await _client.PostAsJsonAsync(
            "/api/projects",
            new { Name = "Private project" });

        Assert.Equal(HttpStatusCode.Created, create.StatusCode);

        var project = await create.Content.ReadFromJsonAsync<JsonElement>();
        var projectId = project.GetProperty("id").GetInt32();

        await AuthenticateAsync($"other-{Guid.NewGuid()}@example.com");

        var response = await _client.PostAsJsonAsync(
            "/api/tasks",
            new
            {
                Title = "Unauthorized task",
                Priority = 1,
                ProjectId = projectId
            });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }


    [Fact]
    public async Task GetProjects_ReturnsCorrectTaskCounts()
    {
        await AuthenticateAsync($"counts-{Guid.NewGuid()}@example.com");

        var createProject = await _client.PostAsJsonAsync(
            "/api/projects",
            new { Name = "Development" });

        Assert.Equal(HttpStatusCode.Created, createProject.StatusCode);

        var project = await createProject.Content.ReadFromJsonAsync<JsonElement>();
        var projectId = project.GetProperty("id").GetInt32();

        // Create two tasks in this project.
        foreach (var title in new[] { "Task one", "Task two" })
        {
            var response = await _client.PostAsJsonAsync(
                "/api/tasks",
                new { Title = title, Priority = 1, ProjectId = projectId });

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        }

        var projectsResponse = await _client.GetAsync("/api/projects");

        Assert.Equal(HttpStatusCode.OK, projectsResponse.StatusCode);

        var projects = await projectsResponse.Content.ReadFromJsonAsync<JsonElement>();
        var createdProject = projects.EnumerateArray()
            .Single(p => p.GetProperty("id").GetInt32() == projectId);

        Assert.Equal(2, createdProject.GetProperty("taskCount").GetInt32());
    }

    [Fact]
    public async Task GetTasks_WithProjectId_ReturnsOnlyTasksInThatProject()
    {
        await AuthenticateAsync($"filter-{Guid.NewGuid()}@example.com");

        var firstProjectResponse = await _client.PostAsJsonAsync(
            "/api/projects",
            new { Name = "Project A" });

        var secondProjectResponse = await _client.PostAsJsonAsync(
            "/api/projects",
            new { Name = "Project B" });

        var firstProject = await firstProjectResponse.Content.ReadFromJsonAsync<JsonElement>();
        var secondProject = await secondProjectResponse.Content.ReadFromJsonAsync<JsonElement>();

        var firstId = firstProject.GetProperty("id").GetInt32();
        var secondId = secondProject.GetProperty("id").GetInt32();

        await _client.PostAsJsonAsync(
            "/api/tasks",
            new { Title = "Task A", Priority = 1, ProjectId = firstId });

        await _client.PostAsJsonAsync(
            "/api/tasks",
            new { Title = "Task B", Priority = 1, ProjectId = secondId });

        var response = await _client.GetAsync(
            $"/api/tasks?projectId={firstId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<JsonElement>();
        var items = result.GetProperty("items");

        Assert.Single(items.EnumerateArray());
        Assert.Equal("Task A", items[0].GetProperty("title").GetString());
    }


    [Fact]
    public async Task GetTasks_Search_IsCaseInsensitiveAndTreatsWildcardsLiterally()
    {
        await AuthenticateAsync($"search-{Guid.NewGuid()}@example.com");

        var titles = new[]
        {
        "100% Complete",
        "100X Complete",
        "Build_feature",
        "BuildXfeature"
    };

        foreach (var title in titles)
        {
            var response = await _client.PostAsJsonAsync(
                "/api/tasks",
                new { Title = title, Priority = 1 });

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        }

        // A percent sign must be treated as a literal character.
        var percentResponse = await _client.GetAsync(
            "/api/tasks?search=%25");

        var percentResult =
            await percentResponse.Content.ReadFromJsonAsync<JsonElement>();

        var percentItems = percentResult.GetProperty("items");

        Assert.Single(percentItems.EnumerateArray());
        Assert.Equal(
            "100% Complete",
            percentItems[0].GetProperty("title").GetString());

        // An underscore must also be treated literally.
        var underscoreResponse = await _client.GetAsync(
            "/api/tasks?search=_");

        var underscoreResult =
            await underscoreResponse.Content.ReadFromJsonAsync<JsonElement>();

        var underscoreItems = underscoreResult.GetProperty("items");

        Assert.Single(underscoreItems.EnumerateArray());
        Assert.Equal(
            "Build_feature",
            underscoreItems[0].GetProperty("title").GetString());

        // Search must ignore letter casing.
        var caseResponse = await _client.GetAsync(
            "/api/tasks?search=bUiLd");

        var caseResult =
            await caseResponse.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            2,
            caseResult.GetProperty("items").GetArrayLength());
    }

    [Fact]
    public async Task ConcurrentAdminDemotions_KeepAtLeastOneAdmin()
    {
        const string password = "StrongPassword123!";
        var emailA = $"admin-a-{Guid.NewGuid()}@example.com";
        var emailB = $"admin-b-{Guid.NewGuid()}@example.com";

        foreach (var email in new[] { emailA, emailB })
        {
            var registration = await _client.PostAsJsonAsync(
                "/api/auth/register",
                new { Email = email, Password = password });

            Assert.Equal(HttpStatusCode.Created, registration.StatusCode);
        }

        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var existingAdmins = await db.Users
                .Where(user =>
                    user.Role == "Admin" &&
                    user.Email != emailA &&
                    user.Email != emailB)
                .ToListAsync();

            foreach (var admin in existingAdmins)
                admin.Role = "User";

            var testAdmins = await db.Users
                .Where(user => user.Email == emailA || user.Email == emailB)
                .ToListAsync();

            foreach (var admin in testAdmins)
                admin.Role = "Admin";

            await db.SaveChangesAsync();

            Assert.Equal(
                2,
                await db.Users.CountAsync(user => user.Role == "Admin"));
        }

        using var clientA = _factory.CreateClient();
        using var clientB = _factory.CreateClient();

        foreach (var (client, email) in new[]
        {
        (clientA, emailA),
        (clientB, emailB)
    })
        {
            var login = await client.PostAsJsonAsync(
                "/api/auth/login",
                new { Email = email, Password = password });

            Assert.Equal(HttpStatusCode.OK, login.StatusCode);

            var data = await login.Content.ReadFromJsonAsync<JsonElement>();
            var token = data.GetProperty("token").GetString();

            client.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue(
                    "Bearer", token);
        }

        var responses = await Task.WhenAll(
            clientA.PutAsJsonAsync(
                $"/api/admin/users/{(await GetUserIdAsync(emailB))}/role",
                new { Role = "User" }),
            clientB.PutAsJsonAsync(
                $"/api/admin/users/{(await GetUserIdAsync(emailA))}/role",
                new { Role = "User" }));

        Assert.Single(responses, response =>
            response.StatusCode == HttpStatusCode.NoContent);

        Assert.Single(responses, response =>
            response.StatusCode == HttpStatusCode.BadRequest);

        await using var verificationScope =
            _factory.Services.CreateAsyncScope();

        var verificationDb =
            verificationScope.ServiceProvider.GetRequiredService<AppDbContext>();

        var remainingAdmins = await verificationDb.Users
            .CountAsync(user => user.Role == "Admin");

        Assert.True(remainingAdmins >= 1);
    }

    private async Task<int> GetUserIdAsync(string email)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        return await db.Users
            .Where(user => user.Email == email)
            .Select(user => user.Id)
            .SingleAsync();
    }

    [Fact]
    public async Task AdminSeeder_DoesNotPromoteExistingUser()
    {
        // Arrange: register a normal user with the configured admin email.
        var email = $"existing-admin-{Guid.NewGuid()}@example.com";
        const string originalPassword = "OriginalPassword123!";
        const string seedPassword = "SeedPassword123!";

        var registration = await _client.PostAsJsonAsync(
            "/api/auth/register",
            new { Email = email, Password = originalPassword });

        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);

        await using var scope = _factory.Services.CreateAsyncScope();

        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<AppDbContext>();
        var logger = services.GetRequiredService<ILogger<AdminSeeder>>();

        var existingUser = await db.Users
            .SingleAsync(user => user.Email == email);

        var originalPasswordHash = existingUser.PasswordHash;

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AdminSeed:Email"] = email,
                ["AdminSeed:Password"] = seedPassword
            })
            .Build();

        var seeder = new AdminSeeder(db, configuration, logger);

        // Act
        await seeder.SeedAsync();

        // Assert: existing account remains unchanged.
        Assert.Equal("User", existingUser.Role);
        Assert.Equal(originalPasswordHash, existingUser.PasswordHash);

        Assert.Equal(
            1,
            await db.Users.CountAsync(user => user.Email == email));
    }


    [Fact]
    public async Task AdminSeeder_CreatesAdmin_WhenUserDoesNotExist()
    {
        var email = $"seed-admin-{Guid.NewGuid()}@example.com";

        await using var scope = _factory.Services.CreateAsyncScope();

        var services = scope.ServiceProvider;
        var db = services.GetRequiredService<AppDbContext>();
        var logger = services.GetRequiredService<ILogger<AdminSeeder>>();

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AdminSeed:Email"] = email,
                ["AdminSeed:Password"] = "StrongPassword123!"
            })
            .Build();

        var seeder = new AdminSeeder(db, configuration, logger);

        await seeder.SeedAsync();

        var admin = await db.Users.SingleAsync(user => user.Email == email);

        Assert.Equal("Admin", admin.Role);
        Assert.NotEqual(string.Empty, admin.PasswordHash);
    }

    [Fact]
    public async Task AdminSeeder_RejectsShortPassword()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AdminSeed:Email"] = "admin@example.com",
                ["AdminSeed:Password"] = "short"
            })
            .Build();

        await using var scope = _factory.Services.CreateAsyncScope();

        var services = scope.ServiceProvider;

        var seeder = new AdminSeeder(
            services.GetRequiredService<AppDbContext>(),
            configuration,
            services.GetRequiredService<ILogger<AdminSeeder>>());

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => seeder.SeedAsync());
    }



    public sealed class UnavailableDatabaseWebApplicationFactory
        : CustomWebApplicationFactory
    {
        protected override void ConfigureWebHost(
            Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);

            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<
                    DbContextOptions<TaskTracker.Data.AppDbContext>>();

                services.AddDbContext<TaskTracker.Data.AppDbContext>(
                    options => options.UseNpgsql(
                        "Host=127.0.0.1;Port=1;Database=UnavailableDb;" +
                        "Username=test;Password=test;Timeout=1"));
            });
        }
    }

[Collection("Database tests")]
    public class HealthCheckFailureTests
    {

        [Fact]
        public async Task Health_WhenDatabaseIsUnavailable_Returns503ProblemDetails()
        {
            await using var factory =
                new UnavailableDatabaseWebApplicationFactory();

            using var client = factory.CreateClient();

            var response = await client.GetAsync("/health");

            Assert.Equal(
                HttpStatusCode.ServiceUnavailable,
                response.StatusCode);

            Assert.Equal(
                "application/problem+json",
                response.Content.Headers.ContentType?.MediaType);

            var body = await response.Content.ReadFromJsonAsync<JsonElement>();

            Assert.Equal(
                503,
                body.GetProperty("status").GetInt32());

            Assert.Equal(
                "Service Unavailable",
                body.GetProperty("title").GetString());

            Assert.Equal(
                "The database is currently unavailable.",
                body.GetProperty("detail").GetString());

            var json = body.GetRawText();

            Assert.DoesNotContain("UnavailableDb", json);
            Assert.DoesNotContain("127.0.0.1", json);
        }

    }

    [Fact]
public async Task GetTasks_WithStatusAndPriorityFilters_ReturnsMatchingTasks()
{
    await AuthenticateAsync($"filters-{Guid.NewGuid()}@example.com");

    var tasks = new[]
    {
        new { Title = "Low active", Priority = 0 },
        new { Title = "High active", Priority = 2 },
        new { Title = "High completed", Priority = 2 }
    };

    foreach (var task in tasks)
    {
        var response = await _client.PostAsJsonAsync("/api/tasks", task);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    // Complete the third task.
    var allResponse = await _client.GetAsync("/api/tasks");
    var allTasks = await allResponse.Content.ReadFromJsonAsync<JsonElement>();
    var completedTaskId = allTasks.GetProperty("items")[2]
        .GetProperty("id").GetInt32();

    var completeResponse = await _client.PutAsync(
        $"/api/tasks/{completedTaskId}/complete", null);

    Assert.Equal(HttpStatusCode.NoContent, completeResponse.StatusCode);

    // Filter by status.
    var activeResponse = await _client.GetAsync("/api/tasks?isDone=false");
    var activeTasks = await activeResponse.Content.ReadFromJsonAsync<JsonElement>();

    Assert.Equal(2, activeTasks.GetProperty("items").GetArrayLength());

    // Filter by priority (High = 2).
    var priorityResponse = await _client.GetAsync("/api/tasks?priority=2");
    var priorityTasks = await priorityResponse.Content.ReadFromJsonAsync<JsonElement>();

    Assert.Equal(2, priorityTasks.GetProperty("items").GetArrayLength());
}

}
