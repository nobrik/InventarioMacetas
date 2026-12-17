using SQLite;

namespace Macetas.Models.Bases; 

public class MaterialBase
{
    [PrimaryKey, AutoIncrement]
    public int Id_MaterialBase { get; set; }

    [MaxLength(100)]
    public string Nombre { get; set; }
}
