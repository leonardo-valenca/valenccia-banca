namespace Application.Imports
{
    // Limits of a spreadsheet import, set in the Import section of the configuration.
    public sealed class ImportOptions
    {
        public const string SectionName = "Import";

        public int MaxFileSizeKilobytes { get; set; } = 1024;

        public int MaxLines { get; set; } = 2000;

        public int MaxFileSizeBytes => MaxFileSizeKilobytes * 1024;
    }
}
