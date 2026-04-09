using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Globalization;

namespace OpticaPro.Models
{
    public class CartItem : INotifyPropertyChanged
    {
        public string ProductId { get; set; }
        public string Code { get; set; }
        public string Name { get; set; }

        public decimal UnitPrice { get; set; } // Precio de Venta
        public decimal PurchasePrice { get; set; } // NUEVO: Precio de Costo (Inventario)

        private int _quantity;
        public int Quantity
        {
            get => _quantity;
            set
            {
                _quantity = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(SubTotal));
                OnPropertyChanged(nameof(FormattedSubTotal));
            }
        }

        public decimal SubTotal => UnitPrice * Quantity;

        public string FormattedUnitPrice => UnitPrice.ToString("C2", CultureInfo.GetCultureInfo("en-US"));
        public string FormattedSubTotal => SubTotal.ToString("C2", CultureInfo.GetCultureInfo("en-US"));

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}