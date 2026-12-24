using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using System.Linq.Expressions;
using VocabVault.Domain.Aggregates.Auth;
using VocabVault.Domain.Aggregates.Exercises;
using VocabVault.Domain.Aggregates.User;
using VocabVault.Domain.Aggregates.Vocabulary;
using VocabVault.Domain.Common.Abstractions;
using VocabVault.Domain.Common.ValueObjects;
using VocabVault.Infrastructure.Persistence.Converters;

namespace VocabVault.Infrastructure.Persistence;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<UserPermission> UserPermissions => Set<UserPermission>();
    public DbSet<Word> Words => Set<Word>();
    public DbSet<WordSense> WordSenses => Set<WordSense>();
    public DbSet<WordExample> WordExamples => Set<WordExample>();
    public DbSet<WordForm> WordForms => Set<WordForm>();
    public DbSet<WordPronunciation> WordPronunciations => Set<WordPronunciation>();
    public DbSet<PronunciationAudio> PronunciationAudios => Set<PronunciationAudio>();
    public DbSet<WordRelation> WordRelations => Set<WordRelation>();
    public DbSet<Topic> Topics => Set<Topic>();
    public DbSet<WordTopic> WordTopics => Set<WordTopic>();
    public DbSet<ExerciseSession> ExerciseSessions => Set<ExerciseSession>();
    public DbSet<ExerciseQuestion> ExerciseQuestions => Set<ExerciseQuestion>();
    public DbSet<WordProgress> WordProgress => Set<WordProgress>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        // Apply configurations from the current assembly
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            // Global Query Filter cho mọi entity ISoftDelete (chỉ áp cho root của hierarchy)
            if (entityType.BaseType is null &&
                typeof(ISoftDeleteEntity).IsAssignableFrom(entityType.ClrType))
            {
                ApplySoftDeleteFilter(modelBuilder, entityType);
            }
        }


        base.OnModelCreating(modelBuilder);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);

        configurationBuilder.Properties<Email>()
            .HaveConversion<EmailConverter>();

        configurationBuilder.Properties<PhoneNumber>()
            .HaveConversion<PhoneNumberConverter>();
    }

    private static void ApplySoftDeleteFilter(ModelBuilder modelBuilder, IMutableEntityType entityType)
    {
        // e => e.IsDeleted == 0
        var param = Expression.Parameter(entityType.ClrType, "e");
        var isDeleted = Expression.Property(param, nameof(ISoftDeleteEntity.IsDeleted));
        var body = Expression.Equal(isDeleted, Expression.Constant(0));

        modelBuilder.Entity(entityType.ClrType)
            .HasQueryFilter(Expression.Lambda(body, param));
    }

   
}
