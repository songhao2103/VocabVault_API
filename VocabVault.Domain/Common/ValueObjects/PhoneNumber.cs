namespace VocabVault.Domain.Common.ValueObjects;

public sealed record PhoneNumber
{
    public string Value { get; }

    private PhoneNumber(string value)
    {
        Value = value;
    }

    public static PhoneNumber Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Phone number is required.");

        value = value.Trim();

        if (!System.Text.RegularExpressions.Regex
            .IsMatch(value, @"^\+?[0-9]{9,15}$"))
        {
            throw new ArgumentException("Invalid phone number.");
        }

        return new PhoneNumber(value);
    }

    public override string ToString() => Value;
}
