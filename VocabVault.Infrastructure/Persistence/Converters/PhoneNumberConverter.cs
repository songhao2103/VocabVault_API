using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using VocabVault.Domain.Common.ValueObjects;

namespace VocabVault.Infrastructure.Persistence.Converters;

public sealed class PhoneNumberConverter : ValueConverter<PhoneNumber, string>
{
    public PhoneNumberConverter()
        : base(
            phone => phone.Value,
            value => PhoneNumber.Create(value))
    {
    }
}
