using Application.Imports;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints.Imports
{
    public static class DownloadProductImportTemplate
    {
        public static FileContentHttpResult Handle() =>
            TypedResults.File(ProductImportTemplate.Content(), "text/csv; charset=utf-8", ProductImportTemplate.FileName);
    }
}
