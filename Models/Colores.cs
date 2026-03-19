using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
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
