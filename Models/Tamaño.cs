using SQLite;

namespace Macetas.Models
{
    internal class Tamaño
    {
        [PrimaryKey, AutoIncrement]
        public int Id_Tamaño { get; set; }

        [MaxLength (100)]
        public string Nombre { get; set; }
    }
}
