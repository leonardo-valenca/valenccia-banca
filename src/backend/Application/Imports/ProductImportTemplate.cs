using System.Text;

namespace Application.Imports
{
    // The file offered as a starting point. Semicolons and a UTF8 byte order mark, so the spreadsheet
    // programs used in Brazil open it in columns with the accents right. The examples show a model over
    // several lines, a SKU left blank to be generated and one typed by hand.
    public static class ProductImportTemplate
    {
        public const string FileName = "modelo-importacao-produtos.csv";

        private static readonly string[] Lines =
        [
            "Código do modelo;Nome;Categoria;Cor;Tamanho;SKU;Preço;Quantidade inicial",
            "BL001;Blusa Manga Curta;Blusas;Preta;P;;89,90;3",
            "BL001;;;Preta;M;;;4",
            "BL001;;;Azul;P;BL001-AZUL-P;;2",
            "CL010;Calça Jeans Reta;Calças;Azul;38;;189,90;5",
            "CL010;;;Azul;40;;;0"
        ];

        public static byte[] Content()
        {
            var text = string.Join("\r\n", Lines) + "\r\n";
            return [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(text)];
        }
    }
}
