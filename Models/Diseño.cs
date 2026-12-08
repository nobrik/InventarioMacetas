using SQLite; 

namespace Macetas.Models
{
    internal class Diseño
    {
        [PrimaryKey, AutoIncrement]
        public int Id_Diseño { get; set; }

        [MaxLength(100)]
        public string Nombre { get; set; }
    }
}
