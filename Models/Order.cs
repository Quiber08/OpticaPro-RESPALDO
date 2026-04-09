using SQLite;
using System;

namespace OpticaPro.Models
{
    [Table("Order")]
    public class Order
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        [Indexed]
        public string PatientId { get; set; }

        public string Date { get; set; }
        public string DeliveryDate { get; set; }

        public string FrameModel { get; set; }
        public string LensType { get; set; }
        public string Laboratory { get; set; }

        public string Status { get; set; }

        public decimal TotalAmount { get; set; }
        public decimal Deposit { get; set; }
        public decimal Balance { get; set; }
        public decimal LabCost { get; set; }

        public decimal FrameCost { get; set; }
        public decimal LensCost { get; set; }

        public string LensDesign { get; set; }

        // NUEVO: Forma de Pago (Efectivo, Tarjeta, Transferencia)
        public string PaymentMethod { get; set; }

        public decimal Profit { get; set; }

        public string ClientName { get; set; }
        public string LinkedExamSummary { get; set; }
        public string Notes { get; set; }
    }
}