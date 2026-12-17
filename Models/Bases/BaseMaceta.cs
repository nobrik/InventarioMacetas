using SQLite;
namespace Macetas.Models.Bases;

[Table("BasesMaceta")]
public class BaseMaceta
{
    [PrimaryKey, AutoIncrement]
    public int Id_Base { get; set; }

    [MaxLength(100)]
    public string Nombre { get; set; } = string.Empty;

    public decimal Precio { get; set; }

    public int Stock { get; set; }

    [Indexed]
    public int Id_TamañoBase { get; set; }

    [Indexed]
    public int Id_ColorBase { get; set; }

    [Indexed]
    public int Id_MedidaBase { get; set; }

    [Indexed]
    public int Id_MaterialBase { get; set; }

    public string? ImagenPathBase { get; set; }
}
