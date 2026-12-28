using System.Text.Json.Serialization;

namespace Macetas.ModelsDTO;

public class FiguritaImportDto
{
    public string? Nombre { get; set; }

    public int? Stock { get; set; }

    public decimal? Precio { get; set; }

    [JsonPropertyName("Material")]
    public string? Material { get; set; }

    [JsonPropertyName("Diseño")]
    public string? Diseno { get; set; }

    public string? ImagenPathBase { get; set; }
}

public record ResultadoValidacionFiguritas(
    bool EsValido,
    string Mensaje,
    List<FiguritaImportDto> Elementos
);

public record ResultadoImportacionFiguritas(
    bool Exitoso,
    string Mensaje,
    int FiguritasInsertadas,
    int CatalogosCreados
);