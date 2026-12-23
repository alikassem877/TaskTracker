using Npgsql;
using TaskApi.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Logging;
using TaskTracker.Models;
using System.Security.Claims;
using Microsoft.Data.SqlClient;
using TaskApi.DTOs;
using TaskApi.ExceptionHandlers;
using TaskTracker.Data;
using TaskTracker.Repositories;
using System.Net;
using Microsoft.AspNetCore.HttpOverrides;
using TaskTracker.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<LoginEmailRateLimiter>();

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders =
        ForwardedHeaders.XForwardedFor |
        ForwardedHeaders.XForwardedProto;

    options.ForwardLimit = 1;

    var knownProxies =
        builder.Configuration
            .GetSection("ReverseProxy:KnownProxies")
            .Get<string[]>() ?? [];

    foreach (var proxy in knownProxies)
    {
        if (!IPAddress.TryParse(proxy, out var address))
        {
            throw new InvalidOperationException(
                $"Invalid trusted proxy IP address: {proxy}");
        }

        options.KnownProxies.Add(address);
    }
});



// OpenAPI and validation
builder.Services.AddOpenApi();

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(
        new System.Text.Json.Serialization.JsonStringEnumConverter()
    );
});

builder.Services.AddValidation();

// Exception handling
builder.Services.AddExceptionHandler<TaskNotFoundExceptionHandler>();
builder.Services.AddProblemDetails();

// Database configuration
var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' is not configured.");

var databaseProvider =
    builder.Configuration["DatabaseProvider"] ?? "PostgreSQL";

builder.Services.AddDbContext<AppDbContext>(options =>
{
    switch (databaseProvider.ToLowerInvariant())
    {
        case "postgresql":
            options.UseNpgsql(
                connectionString,
                npgsqlOptions => npgsqlOptions.EnableRetryOnFailure());
            break;

        case "sqlserver":
    options.UseSqlServer(
        connectionString,
        sqlOptions =>
        {
            sqlOptions.EnableRetryOnFailure();
            sqlOptions.MigrationsAssembly(
                "TaskTracker.SqlServerMigrations");
        });
    break;

        default:
            throw new InvalidOperationException(
                $"Unsupported database provider: {databaseProvider}");
    }

    if (builder.Environment.IsDevelopment() ||
        builder.Environment.IsEnvironment("Testing"))
    {
        options.LogTo(Console.WriteLine, LogLevel.Information);
    }
});


// JWT configuration
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("JWT key is missing.");

var jwtIssuer = builder.Configuration["Jwt:Issuer"]
    ?? throw new InvalidOperationException("JWT issuer is missing.");

var jwtAudience = builder.Configuration["Jwt:Audience"]
    ?? throw new InvalidOperationException("JWT audience is missing.");

var keyBytes = Convert.FromBase64String(jwtKey);

if (keyBytes.Length < 32)
{
    throw new InvalidOperationException(
        "JWT key must be at least 256 bits.");
}

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,

            ValidateAudience = true,
            ValidAudience = jwtAudience,

            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(keyBytes),

            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy =>
        policy.RequireRole("Admin"));
});

var allowedOrigins =
    builder.Configuration.GetSection("AllowedOrigins").Get<string[]>()
    ?? [];

if (allowedOrigins.Length == 0 ||
    allowedOrigins.Any(string.IsNullOrWhiteSpace))
{
    throw new InvalidOperationException(
        "At least one valid AllowedOrigins entry must be configured.");
}

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

// Dependency injection
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<ITaskRepository, EfTaskRepository>();
builder.Services.AddScoped<TaskService>();

builder.Services.AddScoped<AdminSeeder>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var seeder = scope.ServiceProvider.GetRequiredService<AdminSeeder>();
    await seeder.SeedAsync();
}

// Get authenticated user's ID from JWT
static int GetUserId(ClaimsPrincipal user)
{
    var userIdClaim = user.FindFirstValue(ClaimTypes.NameIdentifier);

    if (!int.TryParse(userIdClaim, out var userId) || userId <= 0)
    {
        throw new UnauthorizedAccessException("Invalid user identity.");
    }

    return userId;
}

// HTTP pipeline
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseForwardedHeaders();
app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();

// GET: Retrieve all tasks belonging to the authenticated user
// GET: Retrieve paginated and filtered tasks
app.MapGet("/api/tasks", async (
    ClaimsPrincipal user,
    TaskService service,
    int? page,
    int? pageSize,
    bool? isDone,
    Priority? priority,
    string? search,
    int? projectId,
    CancellationToken cancellationToken) =>
{
    var userId = GetUserId(user);

    var currentPage = page ?? 1;
    var currentPageSize = pageSize ?? 10;

    if (currentPage < 1 || currentPageSize < 1)
        return Results.BadRequest("Page and pageSize must be positive.");

    currentPageSize = Math.Min(currentPageSize, 50);

    var result = await service.GetAllTasksAsync(
        userId,
        currentPage,
        currentPageSize,
        isDone,
        priority,
        search,
        projectId,
        cancellationToken);

    return Results.Ok(new
    {
        items = result.Items,
        page = currentPage,
        pageSize = currentPageSize,
        totalCount = result.TotalCount
    });
}).RequireAuthorization();

// GET: Retrieve one task belonging to the authenticated user
app.MapGet("/api/tasks/{id}", async (
    int id,
    ClaimsPrincipal user,
    TaskService service,
    CancellationToken cancellationToken) =>
{
    var userId = GetUserId(user);

    var task = await service.GetTaskByIdAsync(
        id,
        userId,
        cancellationToken);

    return Results.Ok(task);
}).RequireAuthorization();

// POST: Create a task for the authenticated user
app.MapPost("/api/tasks", async (
    CreateTaskRequest request,
    ClaimsPrincipal user,
    TaskService service,
    AppDbContext db,
    CancellationToken cancellationToken) =>
{
    var userId = GetUserId(user);

    if (request.ProjectId.HasValue)
    {
        var projectExists = await db.Projects.AnyAsync(
            project => project.Id == request.ProjectId.Value &&
                       project.UserId == userId,
            cancellationToken);

        if (!projectExists)
            return Results.NotFound();
    }

    var task = await service.AddTaskAsync(
        request.Title,
        request.Priority,
        userId,
        request.ProjectId,
        cancellationToken);

    return Results.Created($"/api/tasks/{task.Id}", task);
}).RequireAuthorization();

// POST: Register (public)
app.MapPost("/api/auth/register", async (
    RegisterRequest request,
    AuthService authService) =>
{
    try
    {
        var user = await authService.RegisterAsync(
            request.Email,
            request.Password);

        return Results.Created(
            $"/api/users/{user.Id}",
            new { user.Id, user.Email });
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
});

// POST: Login (public)
app.MapPost("/api/auth/login", async (
    LoginRequest request,
    AuthService authService,
    LoginEmailRateLimiter rateLimiter) =>
{
    if (!await rateLimiter.TryAcquireAsync(request.Email))
    {
        return Results.StatusCode(
            StatusCodes.Status429TooManyRequests);
    }

    var user = await authService.LoginAsync(
        request.Email,
        request.Password);

    if (user is null)
    {
        return Results.Unauthorized();
    }

    return Results.Ok(new
    {
        user.Id,
        user.Email,
        token = authService.GenerateToken(user)
    });
});


// PUT: Complete a task belonging to the authenticated user
app.MapPut("/api/tasks/{id}/complete", async (
    int id,
    ClaimsPrincipal user,
    TaskService service,
    CancellationToken cancellationToken) =>
{
    var userId = GetUserId(user);

    await service.CompleteAsync(
        id,
        userId,
        cancellationToken);

    return Results.NoContent();
}).RequireAuthorization();

app.MapPut("/api/tasks/{id}/reopen", async (
    int id,
    ClaimsPrincipal user,
    TaskService service,
    CancellationToken cancellationToken) =>
{
    var userId = GetUserId(user);

    await service.ReopenAsync(id, userId, cancellationToken);

    return Results.NoContent();
}).RequireAuthorization();

// DELETE: Delete a task belonging to the authenticated user
app.MapDelete("/api/tasks/{id}", async (
    int id,
    ClaimsPrincipal user,
    TaskService service,
    CancellationToken cancellationToken) =>
{
    var userId = GetUserId(user);

    await service.DeleteTaskAsync(
        id,
        userId,
        cancellationToken);

    return Results.NoContent();
}).RequireAuthorization();


// GET: List the current user's projects with task counts.
// The projection executes as one SQL query.
app.MapGet("/api/projects", async (
    ClaimsPrincipal user,
    AppDbContext db,
    CancellationToken cancellationToken) =>
{
    var userId = GetUserId(user);

    var projects = await db.Projects
        .AsNoTracking()
        .Where(project => project.UserId == userId)
        .OrderBy(project => project.Name)
        .Select(project => new
        {
            project.Id,
            project.Name,
            project.CreatedAt,
            taskCount = db.Tasks.Count(task =>
                task.ProjectId == project.Id &&
                task.UserId == userId)
        })
        .ToListAsync(cancellationToken);

    return Results.Ok(projects);
}).RequireAuthorization();

// GET: Retrieve one project belonging to the current user.
app.MapGet("/api/projects/{id:int}", async (
    int id,
    ClaimsPrincipal user,
    AppDbContext db,
    CancellationToken cancellationToken) =>
{
    var userId = GetUserId(user);

    var project = await db.Projects
        .AsNoTracking()
        .Where(project => project.Id == id &&
                          project.UserId == userId)
        .Select(project => new
        {
            project.Id,
            project.Name,
            project.CreatedAt,
            taskCount = project.Tasks.Count()
        })
        .FirstOrDefaultAsync(cancellationToken);

    return project is null
        ? Results.NotFound()
        : Results.Ok(project);
}).RequireAuthorization();

// POST: Create a project for the current user.
app.MapPost("/api/projects", async (
    CreateProjectRequest request,
    ClaimsPrincipal user,
    AppDbContext db,
    CancellationToken cancellationToken) =>
{
    var userId = GetUserId(user);
    var name = request.Name.Trim();

    if (string.IsNullOrWhiteSpace(name))
        return Results.BadRequest("Project name is required.");

    var project = new Project
    {
        Name = name,
        UserId = userId
    };

    db.Projects.Add(project);

    try
    {
        await db.SaveChangesAsync(cancellationToken);
    }
    catch (DbUpdateException ex)
        when (ex.InnerException is PostgresException postgres &&
              postgres.SqlState == PostgresErrorCodes.UniqueViolation &&
              postgres.ConstraintName == "IX_Projects_UserId_Name")
    {
        return Results.Conflict(
            new { error = "You already have a project with this name." });
    }

    return Results.Created(
        $"/api/projects/{project.Id}",
        project);
}).RequireAuthorization();

// PUT: Rename a project belonging to the current user.
app.MapPut("/api/projects/{id:int}", async (
    int id,
    UpdateProjectRequest request,
    ClaimsPrincipal user,
    AppDbContext db,
    CancellationToken cancellationToken) =>
{
    var userId = GetUserId(user);
    var name = request.Name.Trim();

    if (string.IsNullOrWhiteSpace(name))
        return Results.BadRequest("Project name is required.");

    var project = await db.Projects.FirstOrDefaultAsync(
        project => project.Id == id &&
                   project.UserId == userId,
        cancellationToken);

    if (project is null)
        return Results.NotFound();

    project.Name = name;

    try
    {
        await db.SaveChangesAsync(cancellationToken);
    }
    catch (DbUpdateException ex)
        when (ex.InnerException is PostgresException postgres &&
              postgres.SqlState == PostgresErrorCodes.UniqueViolation &&
              postgres.ConstraintName == "IX_Projects_UserId_Name")
    {
        return Results.Conflict(
            new { error = "You already have a project with this name." });
    }

    return Results.NoContent();
}).RequireAuthorization();

// DELETE: Delete an owned project.
// SetNull preserves its tasks and removes their project association.
app.MapDelete("/api/projects/{id:int}", async (
    int id,
    ClaimsPrincipal user,
    AppDbContext db,
    CancellationToken cancellationToken) =>
{
    var userId = GetUserId(user);

    var project = await db.Projects.FirstOrDefaultAsync(
        project => project.Id == id &&
                   project.UserId == userId,
        cancellationToken);

    if (project is null)
        return Results.NotFound();

    db.Projects.Remove(project);
    await db.SaveChangesAsync(cancellationToken);

    return Results.NoContent();
}).RequireAuthorization();




app.MapGet("/health", async (
    AppDbContext db,
    ILogger<Program> logger,
    CancellationToken cancellationToken) =>
{
    try
    {
        var isConnected =
            await db.Database.CanConnectAsync(cancellationToken);

        if (!isConnected)
        {
            logger.LogWarning(
                "Health check failed: database unavailable.");

            return Results.Problem(
                statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "Service Unavailable",
                detail: "The database is currently unavailable.");
        }

        return Results.Ok(
            new { status = "Healthy", database = "Connected" });
    }
    catch (OperationCanceledException)
        when (cancellationToken.IsCancellationRequested)
    {
        throw;
    }
    catch (Exception exception)
    {
        logger.LogError(
            exception,
            "Health check failed while connecting to the database.");

        return Results.Problem(
            statusCode: StatusCodes.Status503ServiceUnavailable,
            title: "Service Unavailable",
            detail: "The database is currently unavailable.");
    }
});



// GET: Paginated users with task counts (Admin only)
app.MapGet("/api/admin/users", async (
    AppDbContext db,
    int? page,
    int? pageSize,
    CancellationToken cancellationToken) =>
{
    var currentPage = page ?? 1;
    var currentPageSize = Math.Clamp(pageSize ?? 10, 1, 50);

    if (currentPage < 1)
        return Results.BadRequest("Page must be positive.");

    var totalCount = await db.Users.CountAsync(cancellationToken);

    var users = await db.Users
        .OrderByDescending(user => user.Id)
        .Skip((currentPage - 1) * currentPageSize)
        .Take(currentPageSize)
        .Select(user => new
        {
            user.Id,
            user.Email,
            user.Role,
            taskCount = db.Tasks.Count(task => task.UserId == user.Id)
        })
        .ToListAsync(cancellationToken);

    return Results.Ok(new
    {
        items = users,
        page = currentPage,
        pageSize = currentPageSize,
        totalCount
    });
})
.RequireAuthorization("AdminOnly");

// PUT: Update a user's role (Admin only)

// PUT: Update a user's role (Admin only)
app.MapPut("/api/admin/users/{id:int}/role", async (
    int id,
    UpdateUserRoleRequest request,
    ClaimsPrincipal currentUser,
    AppDbContext db,
    CancellationToken cancellationToken) =>
{
    if (request.Role is not ("User" or "Admin"))
        return Results.BadRequest("Role must be User or Admin.");

    var currentUserId = GetUserId(currentUser);

    if (id == currentUserId && request.Role == "User")
        return Results.BadRequest("Administrators cannot demote themselves.");

    var strategy = db.Database.CreateExecutionStrategy();

    return await strategy.ExecuteAsync<IResult>(async () =>
    {
        await using var transaction =
            await db.Database.BeginTransactionAsync(cancellationToken);

        // Serialize role changes across concurrent requests.
        if (db.Database.IsSqlServer())
        {
            var lockResult = new SqlParameter(
                "@result",
                System.Data.SqlDbType.Int)
            {
                Direction = System.Data.ParameterDirection.Output
            };

            await db.Database.ExecuteSqlRawAsync(
                """
        EXEC @result = sp_getapplock
            @Resource = 'TaskTracker_AdminRoleChanges',
            @LockMode = 'Exclusive',
            @LockOwner = 'Transaction',
            @LockTimeout = 10000;
        """,
                [lockResult],
                cancellationToken);

            if ((int)lockResult.Value < 0)
                throw new InvalidOperationException(
                    "Could not acquire administrator role lock.");
        }
        else
        {
            await db.Database.ExecuteSqlRawAsync(
                "SELECT pg_advisory_xact_lock(74201931)",
                cancellationToken);
        }

        var adminCount = await db.Users
            .CountAsync(user => user.Role == "Admin", cancellationToken);

        var user = await db.Users
            .FirstOrDefaultAsync(user => user.Id == id, cancellationToken);

        if (user is null)
            return Results.NotFound();

        if (user.Role == "Admin" &&
            request.Role == "User" &&
            adminCount <= 1)
        {
            return Results.BadRequest(
                "Cannot demote the last administrator.");
        }

        user.Role = request.Role;

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Results.NoContent();
    });
})
.RequireAuthorization("AdminOnly");

app.Run();

public partial class Program { }