using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using OpticaPro.Models;
using OpticaPro.Services;
using System;

namespace OpticaPro.Views
{
    public sealed partial class ProductWindow : Window
    {
        private Product _productToEdit;

        public ProductWindow(Product product = null)
        {
            this.InitializeComponent();

            // Activa el efecto visual moderno (Mica) de Windows 11
            this.SystemBackdrop = new Microsoft.UI.Xaml.Media.MicaBackdrop();

            _productToEdit = product;

            // Ajustar tamaño de ventana
            this.AppWindow.Resize(new Windows.Graphics.SizeInt32(1050, 600));

            LoadData();
        }

        private void LoadData()
        {
            if (_productToEdit != null)
            {
                TitleText.Text = $"Editar: {_productToEdit.Name}";
                TxtCode.Text = _productToEdit.Code;
                TxtName.Text = _productToEdit.Name;
                TxtBrand.Text = _productToEdit.Brand;
                TxtSupplier.Text = _productToEdit.Supplier; // <-- DISTRIBUIDOR CARGADO

                // Seleccionar categoría
                foreach (ComboBoxItem item in CmbCategory.Items)
                {
                    if (item.Content.ToString() == _productToEdit.Category)
                    {
                        CmbCategory.SelectedItem = item;
                        break;
                    }
                }

                NbCost.Value = (double)_productToEdit.PurchasePrice;
                NbPrice.Value = (double)_productToEdit.Price;
                NbStock.Value = _productToEdit.Stock;
            }
        }

        private async void Save_Click(object sender, RoutedEventArgs e)
        {
            // Validaciones de Texto
            if (string.IsNullOrWhiteSpace(TxtCode.Text) || string.IsNullOrWhiteSpace(TxtName.Text))
            {
                ShowErrorDialog("El Código y el Nombre son obligatorios.");
                return;
            }

            // === NUEVO AVISO ESPECÍFICO: PRECIO Y COSTO ===
            if (double.IsNaN(NbCost.Value) || double.IsNaN(NbPrice.Value))
            {
                ShowErrorDialog("Falta ingresar el precio de costo y/o el precio de venta.");
                return;
            }

            // Validación para el Stock por separado
            if (double.IsNaN(NbStock.Value))
            {
                ShowErrorDialog("Falta ingresar la cantidad en stock.");
                return;
            }

            string category = (CmbCategory.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Armazones";
            string supplierStr = string.IsNullOrWhiteSpace(TxtSupplier.Text) ? "No especificado" : TxtSupplier.Text.Trim(); // <-- VALIDACIÓN PROVEEDOR

            if (_productToEdit == null)
            {
                // MODO NUEVO
                var newP = new Product
                {
                    Code = TxtCode.Text,
                    Name = TxtName.Text,
                    Brand = TxtBrand.Text,
                    Supplier = supplierStr, // <-- DISTRIBUIDOR GUARDADO
                    Category = category,
                    PurchasePrice = (decimal)NbCost.Value,
                    Price = (decimal)NbPrice.Value,
                    Stock = (int)NbStock.Value
                };
                InventoryRepository.AddProduct(newP);
            }
            else
            {
                // MODO EDITAR
                _productToEdit.Code = TxtCode.Text;
                _productToEdit.Name = TxtName.Text;
                _productToEdit.Brand = TxtBrand.Text;
                _productToEdit.Supplier = supplierStr; // <-- DISTRIBUIDOR GUARDADO
                _productToEdit.Category = category;
                _productToEdit.PurchasePrice = (decimal)NbCost.Value;
                _productToEdit.Price = (decimal)NbPrice.Value;
                _productToEdit.Stock = (int)NbStock.Value;
                InventoryRepository.UpdateProduct(_productToEdit);
            }

            this.Close(); // Cierra la ventana al terminar
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private async void ShowErrorDialog(string message)
        {
            ContentDialog dialog = new ContentDialog
            {
                Title = "Atención",
                Content = message,
                CloseButtonText = "Ok",
                XamlRoot = this.Content.XamlRoot
            };
            await dialog.ShowAsync();
        }
    }
}