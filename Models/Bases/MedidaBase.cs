using SQLite;
namespace Macetas.Models.Bases;

public class MedidaBase
{
    [PrimaryKey, AutoIncrement]
    public int Id_MedidaBase { get; set; }

    [MaxLength(100)]
    public string Nombre { get; set; }
}
