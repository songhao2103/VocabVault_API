using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Serilog;
using VocabVault.Api.Extensions;
using VocabVault.Application;
using VocabVault.Application.Interfaces;
using VocabVault.Infrastructure;
using VocabVault.Infrastructure.Persistence;
using VocabVault.Infrastructure.Persistence.Seeder;
using VocabVault_API.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy
            .AllowAnyOrigin()
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApplication();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddSwaggerDocumentation();
builder.Services.AddProblemDetails();
builder.Services.AddSingleton<IAuthorizationMiddlewareResultHandler, ApiAuthorizationResultHandler>();
builder.Host.UseSerilog();
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();   // trong .NET bản mới có thể đổi tên/báo obsolete — xem gợi ý của IDE
    options.KnownProxies.Clear();
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

var logger = app.Services
    .GetRequiredService<ILogger<Program>>();

try
{
    logger.LogInformation("Starting database initialization...");

    await using (var scope = app.Services.CreateAsyncScope())
    {
        var services = scope.ServiceProvider;

        var dbContext = services
            .GetRequiredService<ApplicationDbContext>();

        // Migration
        logger.LogInformation("Applying database migrations...");

        var pendingMigrations = await dbContext.Database
            .GetPendingMigrationsAsync();

        foreach (var migration in pendingMigrations)
        {
            logger.LogInformation("Pending migration: {Migration}", migration);
        }

        await dbContext.Database.MigrateAsync();

        logger.LogInformation("Database migrations applied successfully.");

        // Seeder
        logger.LogInformation("Starting database seeding...");

        var config = services
            .GetRequiredService<IOptions<AdminUserOption>>();

        var passwordHasher = services
            .GetRequiredService<IPasswordHasher>();

        await DbSeeder.SeedUserAsync(
            dbContext,
            config,
            passwordHasher
        );

        await services.GetRequiredService<AuthorizationSeeder>().SeedAsync();

        logger.LogInformation("Database seeding completed successfully.");
    }

    logger.LogInformation("Database initialization completed.");
}
catch (Exception ex)
{
    logger.LogCritical(ex, "Database initialization failed.");
    throw;
}

app.UseForwardedHeaders();
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseCors("AllowAll");
app.UsePronunciationAudioFiles();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
