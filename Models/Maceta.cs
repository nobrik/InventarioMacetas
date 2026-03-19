using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using SQLite;

namespace Macetas.Models
{
    public class Maceta
    {
        [PrimaryKey, AutoIncrement]
        public int Id_Maceta { get; set; }

        [MaxLength(100)]
        public string Nombre { get; set; }

        public int Stock { get; set; }

        [Indexed]
        public int Colores { get; set; }

        [Indexed]
        public int Diseño { get; set; }

        [Indexed]
        public int Modelos { get; set; }

        [Indexed]
        public int Tamaños { get; set; }

        [Indexed]
        public decimal Precio { get; set; }
    }
}
