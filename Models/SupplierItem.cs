using SQLite;

namespace OpticaPro.Models
{
    [Table("SupplierItem")]
    public class SupplierItem
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        [Indexed]
        public int SupplierId { get; set; } // Esto lo vincula con el Laboratorio/Distribuidor

        public string Name { get; set; }    // Ej: "Biselado Ranurado" o "Cristal Progresivo"
        public decimal Cost { get; set; }   // El costo que te cobran a ti
    }
}