using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using VocabVault.Domain.Common.ValueObjects;

namespace VocabVault.Infrastructure.Persistence.Converters;

public sealed class EmailConverter : ValueConverter<Email, string>
{
    public EmailConverter()
        : base(
            email => email.Value,
            value => Email.Create(value))
    {
    }
}
