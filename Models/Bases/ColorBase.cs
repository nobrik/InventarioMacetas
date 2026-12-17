
using SQLite;

namespace Macetas.Models.Bases;

public class ColorBase
{
    [PrimaryKey, AutoIncrement]
    public int Id_ColorBase { get; set; }

    [MaxLength(100)]
    public string Nombre { get; set; }
}
