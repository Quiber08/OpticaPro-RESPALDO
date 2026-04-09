using SQLite;

namespace OpticaPro.Models
{
    [Table("Laboratory")]
    public class Laboratory
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        public string Name { get; set; }
        public string Phone { get; set; }

        // NUEVOS CAMPOS:
        public string Type { get; set; } // "Distribuidor" o "Laboratorio"
        public string Address { get; set; }
        public string Email { get; set; }
    }
}