namespace VocabVault.Domain.Common.ValueObjects;

public sealed record Email
{
    public string Value { get; }

    private Email(string value)
    {
        Value = value;
    }

    public static Email Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Email is required.");

        value = value.Trim();

        if (!System.Net.Mail.MailAddress.TryCreate(value, out var address)
            || address.Address != value)
        {
            throw new ArgumentException("Invalid email address.");
        }

        return new Email(value);
    }

    public override string ToString() => Value;

    public static implicit operator string(Email email)
        => email.Value;
}
