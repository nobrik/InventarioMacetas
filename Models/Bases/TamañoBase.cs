using SQLite;

namespace Macetas.Models.Bases;

public class TamañoBase
{
    [PrimaryKey, AutoIncrement]
    public int Id_TamañoBase { get; set; }

    [MaxLength(100)]
    public string Nombre { get; set; }
}
