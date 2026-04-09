using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System.Collections.ObjectModel;
using OpticaPro.Models;
using OpticaPro.Services;
using System;

namespace OpticaPro.Views
{
    public class BulkProduct
    {
        public string Code { get; set; } = "";
        public string Name { get; set; } = "";

        // --- CAMPO NUEVO: MARCA ---
        public string Brand { get; set; } = "";

        // --- CAMPO NUEVO: DISTRIBUIDOR ---
        public string Supplier { get; set; } = "";

        public int CategoryIndex { get; set; } = 0;
        public string Cost { get; set; } = "";
        public string Price { get; set; } = "";
        public string Stock { get; set; } = "";
    }

    public sealed partial class BulkInventoryWindow : Window
    {
        public ObservableCollection<BulkProduct> ProductsList { get; set; } = new ObservableCollection<BulkProduct>();

        public BulkInventoryWindow()
        {
            this.InitializeComponent();
            this.SystemBackdrop = new Microsoft.UI.Xaml.Media.MicaBackdrop();
            for (int i = 0; i < 5; i++) ProductsList.Add(new BulkProduct());
            BulkList.ItemsSource = ProductsList;
        }

        private void AddRow_Click(object sender, RoutedEventArgs e) => ProductsList.Add(new BulkProduct());

        private void RemoveRow_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is BulkProduct item) ProductsList.Remove(item);
        }

        private async void SaveAll_Click(object sender, RoutedEventArgs e)
        {
            // === PASO 1: REVISIÓN DE PRECIOS Y COSTOS ===
            // Antes de guardar nada, verificamos si hay errores en las filas llenas
            foreach (var item in ProductsList)
            {
                // Si la fila tiene nombre o código, asumimos que el usuario quiere guardarla
                if (!string.IsNullOrWhiteSpace(item.Name) || !string.IsNullOrWhiteSpace(item.Code))
                {
                    if (string.IsNullOrWhiteSpace(item.Cost) || string.IsNullOrWhiteSpace(item.Price))
                    {
                        ContentDialog errorDialog = new ContentDialog
                        {
                            Title = "Datos incompletos",
                            Content = $"Falta ingresar el precio de costo y/o venta para el producto: {item.Name ?? "Sin nombre"}.\n\nPor favor, complete estos campos en la tabla antes de continuar.",
                            CloseButtonText = "Entendido",
                            XamlRoot = this.Content.XamlRoot
                        };
                        await errorDialog.ShowAsync();
                        return; // Detenemos el proceso de guardado inmediatamente
                    }
                }
            }

            // === PASO 2: GUARDAR (Si pasamos la revisión) ===
            int guardados = 0;

            foreach (var item in ProductsList)
            {
                if (!string.IsNullOrWhiteSpace(item.Name) && !string.IsNullOrWhiteSpace(item.Code))
                {
                    // Si dejaron el stock en blanco, por seguridad ponemos 0 (pero ya sabemos que costo y precio sí están)
                    string safeStock = string.IsNullOrWhiteSpace(item.Stock) ? "0" : item.Stock;

                    decimal.TryParse(item.Price, out decimal price);
                    decimal.TryParse(item.Cost, out decimal cost);
                    int.TryParse(safeStock, out int stock);

                    // Sincronizado con la nueva lista del ComboBox
                    string categoria = "Armazones";
                    switch (item.CategoryIndex)
                    {
                        case 1: categoria = "Lunas"; break;
                        case 2: categoria = "Lentes de Contacto"; break;
                        case 3: categoria = "Gafas"; break;
                        case 4: categoria = "Estuches"; break;
                        case 5: categoria = "Pañuelos"; break;
                        case 6: categoria = "Líquidos limpieza armazón"; break;
                        case 7: categoria = "Líquidos lente contacto"; break;
                        case 8: categoria = "Accesorios"; break;
                    }

                    // Si no escriben marca o proveedor, guardamos valores por defecto
                    string marcaFinal = string.IsNullOrWhiteSpace(item.Brand) ? "Genérico" : item.Brand.Trim();
                    string proveedorFinal = string.IsNullOrWhiteSpace(item.Supplier) ? "No especificado" : item.Supplier.Trim();

                    var newProduct = new Product
                    {
                        Code = item.Code,
                        Name = item.Name,
                        Category = categoria,
                        Brand = marcaFinal,
                        Supplier = proveedorFinal, // <-- DISTRIBUIDOR GUARDADO
                        Price = price,
                        PurchasePrice = cost,
                        Stock = stock
                    };

                    InventoryRepository.AddProduct(newProduct);
                    guardados++;
                }
            }

            ContentDialog dialog = new ContentDialog
            {
                Title = "Proceso Completado",
                Content = $"Se han ingresado {guardados} productos al inventario.",
                CloseButtonText = "Cerrar Ventana",
                XamlRoot = this.Content.XamlRoot
            };

            await dialog.ShowAsync();
            this.Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) => this.Close();
    }
}