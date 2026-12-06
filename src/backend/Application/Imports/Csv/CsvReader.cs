using System.Text;
using Domain.Common;

namespace Application.Imports.Csv
{
    // LineNumber is the row the record starts on in the spreadsheet: the header is line 1.
    public sealed record CsvRow(int LineNumber, IReadOnlyList<string> Cells, bool HasValuesBeyondHeader);

    public sealed record CsvTable(IReadOnlyList<string> Headers, IReadOnlyList<CsvRow> Rows, string EncodingName, char Delimiter);

    // Reads the CSV that spreadsheets save: comma or semicolon, fields in quotes with doubled quotes
    // inside, line breaks inside quoted fields. Every value is kept as plain text; nothing in the file
    // is interpreted or run.
    public static class CsvReader
    {
        private static readonly Encoding StrictUtf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

        private static readonly Encoding Windows1252 = LoadWindows1252();

        public static Result<CsvTable> Read(byte[] content, int maxLines)
        {
            var decodedResult = Decode(content);
            if (decodedResult.IsFailure)
                return Result.Failure<CsvTable>(decodedResult.Error);

            var (text, encodingName) = decodedResult.Value;
            var delimiter = DetectDelimiter(text);

            var recordsResult = Parse(text, delimiter);
            if (recordsResult.IsFailure)
                return Result.Failure<CsvTable>(recordsResult.Error);

            var records = recordsResult.Value;
            if (records.Count == 0 || records[0].All(string.IsNullOrWhiteSpace))
                return Result.Failure<CsvTable>(ImportErrors.Empty);

            var headers = records[0].Select(header => header.Trim()).ToList();

            var rows = new List<CsvRow>();
            for (var index = 1; index < records.Count; index++)
            {
                var cells = records[index];
                if (cells.All(string.IsNullOrWhiteSpace))
                    continue;

                var fitted = Enumerable.Range(0, headers.Count).Select(column => column < cells.Count ? cells[column] : string.Empty).ToList();
                var hasValuesBeyondHeader = cells.Skip(headers.Count).Any(cell => !string.IsNullOrWhiteSpace(cell));
                rows.Add(new CsvRow(index + 1, fitted, hasValuesBeyondHeader));
            }

            if (rows.Count == 0)
                return Result.Failure<CsvTable>(ImportErrors.NoLines);

            if (rows.Count > maxLines)
                return Result.Failure<CsvTable>(ImportErrors.TooManyLines(maxLines));

            return new CsvTable(headers, rows, encodingName, delimiter);
        }

        // UTF8 with or without byte order mark, falling back to code page 1252, which spreadsheets on
        // Windows use when they save "CSV (separado por vírgulas)" without UTF8.
        private static Result<(string Text, string EncodingName)> Decode(byte[] content)
        {
            if (content.Length >= 2 && (content[0], content[1]) is (0xFF, 0xFE) or (0xFE, 0xFF))
                return Result.Failure<(string, string)>(ImportErrors.EncodingNotSupported);

            string text;
            string encodingName;
            var hasUtf8Bom = content.Length >= 3 && content[0] == 0xEF && content[1] == 0xBB && content[2] == 0xBF;

            try
            {
                text = StrictUtf8.GetString(content, hasUtf8Bom ? 3 : 0, content.Length - (hasUtf8Bom ? 3 : 0));
                encodingName = "UTF-8";
            }
            catch (DecoderFallbackException)
            {
                if (hasUtf8Bom)
                    return Result.Failure<(string, string)>(ImportErrors.EncodingNotSupported);

                text = Windows1252.GetString(content);
                encodingName = "Windows-1252";
            }

            if (text.Contains('\0'))
                return Result.Failure<(string, string)>(ImportErrors.NotText);

            return (text, encodingName);
        }

        // The one of the two that appears more often in the header line, outside quotes.
        private static char DetectDelimiter(string text)
        {
            var semicolons = 0;
            var commas = 0;
            var inQuotes = false;

            foreach (var character in text)
            {
                if (character == '"')
                    inQuotes = !inQuotes;
                else if (!inQuotes && character is '\r' or '\n')
                    break;
                else if (!inQuotes && character == ';')
                    semicolons++;
                else if (!inQuotes && character == ',')
                    commas++;
            }

            return commas > semicolons ? ',' : ';';
        }

        private static Result<List<List<string>>> Parse(string text, char delimiter)
        {
            var records = new List<List<string>>();
            var record = new List<string>();
            var field = new StringBuilder();
            var inQuotes = false;
            var quoteStartRecord = 0;

            void EndField()
            {
                record.Add(field.ToString());
                field.Clear();
            }

            void EndRecord()
            {
                EndField();
                records.Add(record);
                record = [];
            }

            for (var index = 0; index < text.Length; index++)
            {
                var character = text[index];

                if (inQuotes)
                {
                    if (character != '"')
                        field.Append(character);
                    else if (index + 1 < text.Length && text[index + 1] == '"')
                        field.Append(text[++index]);
                    else
                        inQuotes = false;
                }
                else if (character == '"' && field.Length == 0)
                {
                    inQuotes = true;
                    quoteStartRecord = records.Count;
                }
                else if (character == delimiter)
                {
                    EndField();
                }
                else if (character is '\r' or '\n')
                {
                    if (character == '\r' && index + 1 < text.Length && text[index + 1] == '\n')
                        index++;

                    EndRecord();
                }
                else
                {
                    field.Append(character);
                }
            }

            if (inQuotes)
                return Result.Failure<List<List<string>>>(ImportErrors.UnclosedQuote(quoteStartRecord + 1));

            if (field.Length > 0 || record.Count > 0)
                EndRecord();

            return records;
        }

        private static Encoding LoadWindows1252()
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            return Encoding.GetEncoding(1252);
        }
    }
}
