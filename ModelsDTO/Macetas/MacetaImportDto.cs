
using System.Text.Json.Serialization;

namespace Macetas.ModelsDTO;

public class MacetaImportDto
{
    public string? Nombre { get; set; }

    public int? Stock { get; set; }

    public string? Color { get; set; }

    [JsonPropertyName("Diseño")]
    public string? Diseno { get; set; }

    public string? Modelo { get; set; }

    [JsonPropertyName("Tamaño")]
    public string? Tamano { get; set; }

    public decimal? Precio { get; set; }

    public string? ImagenPath { get; set; }
}

public record ResultadoValidacionMacetas(
    bool EsValido,
    string Mensaje,
    List<MacetaImportDto> Elementos
);

public record ResultadoImportacionMacetas(
    bool Exitoso,
    string Mensaje,
    int MacetasInsertadas,
    int CatalogosCreados); 