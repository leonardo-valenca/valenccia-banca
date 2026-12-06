using System.Text;
using Application.Imports;
using Application.Imports.Csv;

namespace Application.Tests.Imports;

public class CsvReaderTests
{
    static CsvReaderTests() => Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    private static byte[] Utf8(string text) => Encoding.UTF8.GetBytes(text);

    [Fact]
    public void Read_SemicolonFile_GivesHeadersAndRowsWithTheirSpreadsheetLineNumbers()
    {
        var table = CsvReader.Read(Utf8("Modelo;Nome;Cor\r\nBL001;Blusa;Preta\r\n\r\nBL002;Saia;Azul\r\n"), 100).Value;

        Assert.Equal(';', table.Delimiter);
        Assert.Equal("UTF-8", table.EncodingName);
        Assert.Equal(["Modelo", "Nome", "Cor"], table.Headers);
        Assert.Equal([2, 4], table.Rows.Select(row => row.LineNumber));
        Assert.Equal(["BL002", "Saia", "Azul"], table.Rows[1].Cells);
    }

    [Fact]
    public void Read_CommaFile_WithQuotedFields_KeepsCommasQuotesAndLineBreaksInside()
    {
        var table = CsvReader.Read(Utf8("Modelo,Nome,Descrição\nBL001,\"Blusa, manga \"\"curta\"\"\",\"linha 1\nlinha 2\"\n"), 100).Value;

        Assert.Equal(',', table.Delimiter);
        Assert.Equal(["BL001", "Blusa, manga \"curta\"", "linha 1\nlinha 2"], table.Rows[0].Cells);
    }

    [Fact]
    public void Read_Utf8WithBom_DropsTheBom()
    {
        var content = Encoding.UTF8.GetPreamble().Concat(Utf8("Código;Preço\nBL001;89,90\n")).ToArray();

        var table = CsvReader.Read(content, 100).Value;

        Assert.Equal(["Código", "Preço"], table.Headers);
        Assert.Equal("UTF-8", table.EncodingName);
    }

    [Fact]
    public void Read_Windows1252_KeepsTheAccents()
    {
        var content = Encoding.GetEncoding(1252).GetBytes("Código;Cor\nBL001;Açafrão\n");

        var table = CsvReader.Read(content, 100).Value;

        Assert.Equal("Windows-1252", table.EncodingName);
        Assert.Equal(["Código", "Cor"], table.Headers);
        Assert.Equal("Açafrão", table.Rows[0].Cells[1]);
    }

    [Fact]
    public void Read_ShortRowsAreFilledAndExtraValuesAreFlagged()
    {
        var table = CsvReader.Read(Utf8("A;B;C\n1\n1;2;3;;\n1;2;3;4\n"), 100).Value;

        Assert.Equal(["1", "", ""], table.Rows[0].Cells);
        Assert.False(table.Rows[1].HasValuesBeyondHeader);
        Assert.True(table.Rows[2].HasValuesBeyondHeader);
    }

    [Fact]
    public void Read_ProblemFiles_AreRefusedWithAReason()
    {
        Assert.Equal(ImportErrors.Empty, CsvReader.Read(Utf8("\n\n"), 100).Error);
        Assert.Equal(ImportErrors.NoLines, CsvReader.Read(Utf8("A;B\n;\n"), 100).Error);
        Assert.Equal(ImportErrors.TooManyLines(2), CsvReader.Read(Utf8("A\n1\n2\n3\n"), 2).Error);
        Assert.Equal(ImportErrors.UnclosedQuote(2), CsvReader.Read(Utf8("A;B\n\"aberto;2\n3;4\n"), 100).Error);
        Assert.Equal(ImportErrors.EncodingNotSupported, CsvReader.Read(Encoding.Unicode.GetPreamble().Concat(Encoding.Unicode.GetBytes("A;B\n1;2\n")).ToArray(), 100).Error);
        Assert.Equal(ImportErrors.NotText, CsvReader.Read([0x50, 0x4B, 0x03, 0x04, 0x00, 0x00], 100).Error);
    }

    [Fact]
    public void Read_ValuesThatLookLikeFormulas_StayPlainText()
    {
        var table = CsvReader.Read(Utf8("Nome\n=HYPERLINK(\"http://example.com\")\n"), 100).Value;

        Assert.Equal("=HYPERLINK(\"http://example.com\")", table.Rows[0].Cells[0]);
    }
}
