using SQLite; 

namespace Macetas.Models
{
    internal class Colores
    {
        [PrimaryKey, AutoIncrement] 
        public int Id_Colores { get; set; }

        [MaxLength(100)]
        public string Nombre { get; set; }
    }
}
