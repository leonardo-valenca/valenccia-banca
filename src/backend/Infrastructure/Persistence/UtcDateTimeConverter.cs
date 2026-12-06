using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Infrastructure.Persistence
{
    // SQL Server's datetime2 stores no time zone, so values come back with an unspecified kind and
    // would be serialized without an offset. Every timestamp in this model is written in UTC, so
    // reading it back as UTC is always correct.
    internal sealed class UtcDateTimeConverter()
        : ValueConverter<DateTime, DateTime>(value => value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
}
