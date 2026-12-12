using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VocabVault.Application;
using VocabVault.Application.Interfaces;
using VocabVault.Infrastructure;
using VocabVault.Infrastructure.Persistence;
using VocabVault.Infrastructure.Persistence.Seeder;
using VocabVault_API.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApplication();
builder.Services.AddSwaggerDocumentation();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

await using (var scope = app.Services.CreateAsyncScope())
{
    var services = scope.ServiceProvider;

    var dbContext = services
        .GetRequiredService<ApplicationDbContext>();

    // Tự động chạy migration
    await dbContext.Database.MigrateAsync();

    // Lấy cấu hình Admin
    var config = services
        .GetRequiredService<IOptions<AdminUserOption>>();

    // Lấy PasswordHasher
    var passwordHasher = services
        .GetRequiredService<IPasswordHasher>();

    // Seed dữ liệu
    await DbSeeder.SeedUserAsync(
        dbContext,
        config,
        passwordHasher
    );
}

app.Run();


app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
