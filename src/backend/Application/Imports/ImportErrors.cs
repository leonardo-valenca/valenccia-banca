using Domain.Common;

namespace Application.Imports
{
    public static class ImportErrors
    {
        public static readonly Error FileMissing = new("Import.FileMissing", "Escolha um arquivo CSV.");

        public static readonly Error FileNameInvalid = new("Import.FileNameInvalid", "Use um arquivo com extensão .csv, salvo pela planilha como CSV.");

        public static readonly Error EncodingNotSupported = new("Import.EncodingNotSupported", "Salve a planilha como CSV em UTF-8 ou Windows-1252 e tente de novo.");

        public static readonly Error NotText = new("Import.NotText", "O arquivo não parece ser um CSV de texto. Salve a planilha como CSV e tente de novo.");

        public static readonly Error Empty = new("Import.Empty", "O arquivo está vazio.");

        public static readonly Error NoLines = new("Import.NoLines", "A planilha não tem linhas depois do cabeçalho.");

        public static readonly Error MappingInvalid = new("Import.MappingInvalid", "As colunas escolhidas não existem no arquivo. Gere a prévia de novo.");

        public static readonly Error MappingRepeated = new("Import.MappingRepeated", "Cada coluna do arquivo pode ser usada em um só campo.");

        public static readonly Error MappingIncomplete = new("Import.MappingIncomplete", "Indique a coluna de cada campo obrigatório antes de importar.");

        public static readonly Error HasErrors = new("Import.HasErrors", "A planilha tem linhas com erro e nada foi importado. Gere a prévia de novo para ver os erros.");

        public static Error FileTooLarge(int maxKilobytes) =>
            new("Import.FileTooLarge", $"O arquivo passa de {maxKilobytes} KB. Divida a planilha em arquivos menores.");

        public static Error TooManyLines(int maxLines) =>
            new("Import.TooManyLines", $"A planilha passa de {maxLines} linhas. Divida a planilha em arquivos menores.");

        public static Error UnclosedQuote(int line) =>
            new("Import.UnclosedQuote", $"Há aspas abertas sem fechamento a partir da linha {line}. Confira o arquivo na planilha.");
    }
}
