using SQLite;

namespace Macetas.Models.Figuritas; 

public class FiguritasMaterial
{
    [PrimaryKey, AutoIncrement]
    public int Id_Material { get; set; }

    [MaxLength(100)]
    public string Nombre { get; set; }
}
