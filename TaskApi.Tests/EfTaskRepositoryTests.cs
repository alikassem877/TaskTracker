
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskTracker.Data;
using TaskTracker.Models;
using TaskTracker.Repositories;

[Collection("Database tests")]
public class EfTaskRepositoryTests : IClassFixture<PostgreSqlContainerFixture>
{
    private readonly PostgreSqlContainerFixture _fixture;

    public EfTaskRepositoryTests(PostgreSqlContainerFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task UpdateAsync_ExistingTask_UpdatesTaskAndReturnsTrue()
    {
        // Arrange
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var user = new User
        {
            Email = $"update-{Guid.NewGuid()}@example.com",
            PasswordHash = "test-hash"
        };

        db.Users.Add(user);
        await db.SaveChangesAsync();

        var originalTask = new TaskItem(
            0, "Old title", Priority.Low, false, user.Id);

        db.Tasks.Add(originalTask);
        await db.SaveChangesAsync();

        var updatedTask = originalTask with
        {
            Title = "Updated title",
            Priority = Priority.High,
            IsDone = true
        };

        var repository = new EfTaskRepository(db);

        // Act
        var result = await repository.UpdateAsync(updatedTask, user.Id);

        // Assert
        Assert.True(result);

        var savedTask = await db.Tasks
            .AsNoTracking()
            .SingleAsync(task => task.Id == originalTask.Id);

        Assert.Equal("Updated title", savedTask.Title);
        Assert.Equal(Priority.High, savedTask.Priority);
        Assert.True(savedTask.IsDone);
    }

    [Fact]
    public async Task UpdateAsync_TaskDoesNotExist_ReturnsFalse()
    {
        // Arrange
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var repository = new EfTaskRepository(db);

        var task = new TaskItem(
            999999, "Missing task", Priority.Low, false, 999999);

        // Act
        var result = await repository.UpdateAsync(task, 999999);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task UpdateAsync_TaskBelongsToAnotherUser_ReturnsFalse()
    {
        // Arrange
        await using var scope = _fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var owner = new User
        {
            Email = $"owner-{Guid.NewGuid()}@example.com",
            PasswordHash = "test-hash"
        };

        var otherUser = new User
        {
            Email = $"other-{Guid.NewGuid()}@example.com",
            PasswordHash = "test-hash"
        };

        db.Users.AddRange(owner, otherUser);
        await db.SaveChangesAsync();

        var originalTask = new TaskItem(
            0, "Original title", Priority.Low, false, owner.Id);

        db.Tasks.Add(originalTask);
        await db.SaveChangesAsync();

        var attemptedUpdate = originalTask with
        {
            Title = "Unauthorized change",
            IsDone = true
        };

        var repository = new EfTaskRepository(db);

        // Act
        var result = await repository.UpdateAsync(
            attemptedUpdate, otherUser.Id);

        // Assert
        Assert.False(result);

        var savedTask = await db.Tasks
            .AsNoTracking()
            .SingleAsync(task => task.Id == originalTask.Id);

        Assert.Equal("Original title", savedTask.Title);
        Assert.False(savedTask.IsDone);
    }
}
