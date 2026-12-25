namespace VocabVault.Infrastructure.Authentication;

public class GoogleAuthOptions
{
    public const string SectionName = "GoogleAuth";
    public string[] ClientIds { get; set; } = [];
}
