using SQLite;
using System.Text.Json.Serialization;

namespace Macetas.ModelsDTO;

public class BaseImportDto
{
    [MaxLength(100)]
    public string Nombre { get; set; } = string.Empty;

    public decimal Precio { get; set; }

    public int Stock { get; set; }

    [JsonPropertyName("Diseño")]
    public string? Id_TamañoBase { get; set; }

    [JsonPropertyName("Color")]
    public string? Id_ColorBase { get; set; }

    [JsonPropertyName("Medida")]
    public string? Id_MedidaBase { get; set; }

    [JsonPropertyName("Material")]
    public string? Id_MaterialBase { get; set; }

    public string? ImagenPathBase { get; set; }
}

public record ResultadoValidacionBases(
    bool EsValido,
    string Mensaje,
    List<BaseImportDto> Elementos
);

public record ResultadoImportacionBases(
    bool Exitoso,
    string Mensaje,
    int MacetasInsertadas,
    int CatalogosCreados);