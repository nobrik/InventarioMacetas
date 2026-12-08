using SQLite;

namespace Macetas.Models
{
    internal class Modelos
    {
        [PrimaryKey, AutoIncrement]
        public int Id_Modelos { get; set; }

        [MaxLength(100)]
        public string Nombre { get; set; }
    }
}
