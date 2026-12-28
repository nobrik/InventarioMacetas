using SQLite;
namespace Macetas.Models.Figuritas;

[Table("Figuritas")]
public class Figuritas
{
    [PrimaryKey, AutoIncrement]
    public int Id_Figurita { get; set; }

    [MaxLength(100)]
    public string Nombre { get; set; } = string.Empty;

    public decimal Precio { get; set; }

    public int Stock { get; set; }

    [Indexed]
    public int Id_Material { get; set; }

    [Indexed]
    public int Id_Diseño { get; set; }

    public string? ImagenPathBase { get; set; }
}
