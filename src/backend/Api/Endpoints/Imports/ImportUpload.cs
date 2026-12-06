using System.Text.Json;
using Application.Imports;
using Domain.Common;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;

namespace Api.Endpoints.Imports
{
    // The file and the mapping as the form sent them, read only when the file is within the size limit.
    internal static class ImportUpload
    {
        public static async Task<Result<(string FileName, byte[] Content)>> ReadFileAsync(
            IFormFile? file, ImportOptions options, CancellationToken cancellationToken)
        {
            if (file is null)
                return Result.Failure<(string, byte[])>(ImportErrors.FileMissing);

            if (file.Length > options.MaxFileSizeBytes)
                return Result.Failure<(string, byte[])>(ImportErrors.FileTooLarge(options.MaxFileSizeKilobytes));

            using var stream = new MemoryStream((int)file.Length);
            await file.CopyToAsync(stream, cancellationToken);

            return (Path.GetFileName(file.FileName), stream.ToArray());
        }

        public static Result<ImportMapping?> ReadMapping(string? mapping, IOptions<JsonOptions> jsonOptions)
        {
            if (string.IsNullOrWhiteSpace(mapping))
                return Result.Success<ImportMapping?>(null);

            try
            {
                return JsonSerializer.Deserialize<ImportMapping>(mapping, jsonOptions.Value.SerializerOptions);
            }
            catch (JsonException)
            {
                return Result.Failure<ImportMapping?>(ImportErrors.MappingInvalid);
            }
        }
    }
}
