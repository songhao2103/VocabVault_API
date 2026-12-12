namespace VocabVault.Infrastructure.Persistence.Seeder;

public class AdminUserOption
{
    public const string SectionName = "AdminUser";
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}
