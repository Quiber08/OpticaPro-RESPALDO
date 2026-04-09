using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Markup;
using OpticaPro.Models;
using OpticaPro.Services;
using System.Globalization;

namespace OpticaPro.Views
{
    public sealed partial class DirectSalePage : Page
    {
        public ObservableCollection<CartItem> CartItems { get; set; } = new ObservableCollection<CartItem>();
        private decimal _totalSale = 0;
        private List<Product> _allProductsCache;

        public DirectSalePage()
        {
            this.InitializeComponent();
        }

        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            AddProductToCart();
        }

        private void txtSearchProduct_KeyDown(object sender, KeyRoutedEventArgs e)
        {
            if (e.Key == Windows.System.VirtualKey.Enter)
            {
                AddProductToCart();
            }
        }

        private void AddProductToCart()
        {
            string searchQ = txtSearchProduct.Text.Trim();
            if (string.IsNullOrEmpty(searchQ)) return;

            var product = InventoryRepository.GetProductByCodeOrName(searchQ);

            if (product != null)
            {
                int qty = (int)double.Parse(nbQuantity.Value.ToString());
                ProcessProductToCart(product, qty);
            }
            else
            {
                ShowMessage("Producto no encontrado", "Verifique el código o nombre del producto.");
            }
        }

        private void ProcessProductToCart(Product product, int qty)
        {
            if (product.Stock < qty)
            {
                ShowMessage("Stock insuficiente", $"Solo hay {product.Stock} unidades disponibles de {product.Name}.");
                return;
            }

            var existingItem = CartItems.FirstOrDefault(i => i.ProductId == product.Id);
            if (existingItem != null)
            {
                if (product.Stock < existingItem.Quantity + qty)
                {
                    ShowMessage("Stock insuficiente", $"No puedes agregar más, supera el stock disponible ({product.Stock}).");
                    return;
                }
                existingItem.Quantity += qty;
            }
            else
            {
                var item = new CartItem
                {
                    ProductId = product.Id,
                    Code = product.Code,
                    Name = product.Name,
                    UnitPrice = product.Price,
                    PurchasePrice = product.PurchasePrice,
                    Quantity = qty
                };
                CartItems.Add(item);
            }

            UpdateTotal();
            txtSearchProduct.Text = "";
            nbQuantity.Value = 1;
            txtSearchProduct.Focus(FocusState.Programmatic);
        }

        // ==============================================================
        // BUSCADOR AVANZADO CON LUPA (CORREGIDO Y GARANTIZADO)
        // ==============================================================
        private async void BtnSearchInventory_Click(object sender, RoutedEventArgs e)
        {
            if (_allProductsCache == null)
            {
                _allProductsCache = InventoryRepository.GetAllProducts();
            }

            // Filtramos solo los que tienen stock
            var availableProducts = _allProductsCache.Where(p => p.Stock > 0).ToList();

            ContentDialog dialog = new ContentDialog
            {
                Title = "Buscador de Inventario (Solo con Stock)",
                PrimaryButtonText = "Agregar al Carrito",
                CloseButtonText = "Cancelar",
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = this.XamlRoot
            };

            StackPanel panel = new StackPanel { Spacing = 15, MinWidth = 450 };

            TextBox searchBox = new TextBox
            {
                PlaceholderText = "Escribe código, categoría o nombre...",
                Header = "Buscar Producto",
                InputScope = new Microsoft.UI.Xaml.Input.InputScope { Names = { new Microsoft.UI.Xaml.Input.InputScopeName(Microsoft.UI.Xaml.Input.InputScopeNameValue.Search) } }
            };

            ListView resultsList = new ListView
            {
                Height = 300,
                SelectionMode = ListViewSelectionMode.Single,
                BorderThickness = new Thickness(1),
                BorderBrush = new SolidColorBrush(Microsoft.UI.Colors.LightGray),
                CornerRadius = new CornerRadius(4),
                ItemsSource = availableProducts
            };

            // NUEVA PLANTILLA 100% SEGURA
            string prodTemplate = @"
                <DataTemplate xmlns=""http://schemas.microsoft.com/winfx/2006/xaml/presentation"">
                    <Grid Padding=""10"">
                        <Grid.ColumnDefinitions>
                            <ColumnDefinition Width=""*""/>
                            <ColumnDefinition Width=""Auto""/>
                        </Grid.ColumnDefinitions>
                        
                        <StackPanel Grid.Column=""0"">
                            <TextBlock Text=""{Binding Name}"" FontWeight=""Bold""/>
                            <StackPanel Orientation=""Horizontal"" Spacing=""10"">
                                <TextBlock Text=""{Binding Code}"" Foreground=""Gray"" FontSize=""12""/>
                                <TextBlock Text=""-"" Foreground=""Gray"" FontSize=""12""/>
                                <TextBlock Text=""{Binding Category}"" Foreground=""DodgerBlue"" FontSize=""12""/>
                            </StackPanel>
                        </StackPanel>
                        
                        <StackPanel Grid.Column=""1"" HorizontalAlignment=""Right"">
                            <StackPanel Orientation=""Horizontal"" HorizontalAlignment=""Right"">
                                <TextBlock Text=""$ "" FontWeight=""Bold"" Foreground=""DarkOliveGreen""/>
                                <TextBlock Text=""{Binding Price}"" FontWeight=""Bold"" Foreground=""DarkOliveGreen""/>
                            </StackPanel>
                            <StackPanel Orientation=""Horizontal"" Spacing=""4"" HorizontalAlignment=""Right"">
                                <TextBlock Text=""Stock:"" FontSize=""11"" Foreground=""Gray""/>
                                <TextBlock Text=""{Binding Stock}"" FontSize=""11"" Foreground=""Gray""/>
                            </StackPanel>
                        </StackPanel>
                    </Grid>
                </DataTemplate>";

            try
            {
                resultsList.ItemTemplate = (DataTemplate)XamlReader.Load(prodTemplate);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error al cargar plantilla XAML: {ex.Message}");
            }

            searchBox.TextChanged += (s, args) =>
            {
                var query = searchBox.Text.ToLower().Trim();
                if (string.IsNullOrEmpty(query))
                    resultsList.ItemsSource = availableProducts;
                else
                    resultsList.ItemsSource = availableProducts.Where(p =>
                        (p.Name != null && p.Name.ToLower().Contains(query)) ||
                        (p.Category != null && p.Category.ToLower().Contains(query)) ||
                        (p.Code != null && p.Code.ToLower().Contains(query))).ToList();
            };

            panel.Children.Add(searchBox);
            panel.Children.Add(resultsList);
            dialog.Content = panel;

            var result = await dialog.ShowAsync();

            if (result == ContentDialogResult.Primary && resultsList.SelectedItem is Product selectedProduct)
            {
                int qty = (int)double.Parse(nbQuantity.Value.ToString());
                ProcessProductToCart(selectedProduct, qty);
            }
        }

        private void BtnRemoveItem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string productId)
            {
                var item = CartItems.FirstOrDefault(i => i.ProductId == productId);
                if (item != null)
                {
                    CartItems.Remove(item);
                    UpdateTotal();
                }
            }
        }

        private void UpdateTotal()
        {
            _totalSale = CartItems.Sum(i => i.SubTotal);
            txtTotal.Text = _totalSale.ToString("C2", CultureInfo.GetCultureInfo("en-US"));
        }

        private void SaveSaleToDatabase(string clientName)
        {
            if (_totalSale <= 0) return;

            string formaDePago = (CmbPaymentMethod.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Efectivo";
            string descripcionProductos = string.Join(" | ", CartItems.Select(i => $"{i.Quantity}x {i.Name}"));
            decimal totalCosto = CartItems.Sum(i => i.PurchasePrice * i.Quantity);

            Order directSaleOrder = new Order
            {
                Date = DateTime.Now.ToString("dd/MM/yyyy"),
                DeliveryDate = DateTime.Now.ToString("dd/MM/yyyy"),
                ClientName = string.IsNullOrWhiteSpace(clientName) ? "Consumidor Final" : clientName,
                PatientId = "0",
                FrameModel = descripcionProductos,
                LensType = "Venta de Mostrador",
                Laboratory = "N/A",
                Status = "Entregado",
                TotalAmount = _totalSale,
                Deposit = _totalSale,
                Balance = 0,
                PaymentMethod = formaDePago,
                LabCost = 0,
                FrameCost = totalCosto,
                LensCost = 0
            };

            try
            {
                DatabaseService.GetConnection().Insert(directSaleOrder);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error guardando venta directa en BD: {ex.Message}");
            }
        }

        private async void BtnCheckout_Click(object sender, RoutedEventArgs e)
        {
            if (!CartItems.Any())
            {
                ShowMessage("Carrito vacío", "Agregue productos al carrito antes de procesar.");
                return;
            }

            try
            {
                foreach (var item in CartItems)
                {
                    InventoryRepository.UpdateProductStock(item.ProductId, item.Quantity);
                }

                SaveSaleToDatabase("Consumidor Final");

                ShowMessage("Venta Exitosa", "La venta directa se ha procesado correctamente y el stock se ha actualizado.");

                CartItems.Clear();
                UpdateTotal();
                txtSearchProduct.Focus(FocusState.Programmatic);
            }
            catch (Exception ex)
            {
                ShowMessage("Error", $"Ocurrió un error al procesar la venta: {ex.Message}");
            }
        }

        private async void BtnCheckoutAndPdf_Click(object sender, RoutedEventArgs e)
        {
            if (!CartItems.Any())
            {
                ShowMessage("Carrito vacío", "Agregue productos al carrito antes de procesar.");
                return;
            }

            TextBox txtName = new TextBox { Header = "Nombre del Cliente", PlaceholderText = "Ej: Juan Pérez", Margin = new Thickness(0, 0, 0, 10) };
            TextBox txtId = new TextBox { Header = "Cédula / RUC", PlaceholderText = "Ej: 0999999999", Margin = new Thickness(0, 0, 0, 10) };
            TextBox txtAddress = new TextBox { Header = "Dirección", PlaceholderText = "Ej: Av. Principal y Secundaria", Margin = new Thickness(0, 0, 0, 10) };
            TextBox txtPhone = new TextBox { Header = "Teléfono (Para WhatsApp)", PlaceholderText = "Ej: 0999999999", Margin = new Thickness(0, 0, 0, 10) };

            // 1. CARGAR PLANTILLA DESDE SQLITE
            string msgTemplate = SettingsService.Current.DirectSaleMsgTemplate;
            if (string.IsNullOrEmpty(msgTemplate))
            {
                msgTemplate = "Hola {Nombre}, ¡gracias por tu compra en ÓpticaPro! Adjunto te enviaremos tu nota de venta por un total de {Total}.";
            }

            // 2. MOSTRAR LA PLANTILLA
            TextBox txtMessage = new TextBox
            {
                Header = "Plantilla WhatsApp (Usa {Nombre} y {Total} como comodines)",
                Text = msgTemplate,
                TextWrapping = TextWrapping.Wrap,
                AcceptsReturn = true,
                Height = 80
            };

            StackPanel panel = new StackPanel();
            panel.Children.Add(txtName);
            panel.Children.Add(txtId);
            panel.Children.Add(txtAddress);
            panel.Children.Add(txtPhone);
            panel.Children.Add(txtMessage);

            var dialog = new ContentDialog
            {
                Title = "Datos para la Nota de Venta",
                Content = panel,
                PrimaryButtonText = "Generar y Enviar",
                CloseButtonText = "Cancelar",
                XamlRoot = this.XamlRoot
            };

            if (await dialog.ShowAsync() == ContentDialogResult.Primary)
            {
                try
                {
                    // 3. GUARDAR LA NUEVA PLANTILLA EN LA BASE DE DATOS
                    SettingsService.Current.DirectSaleMsgTemplate = txtMessage.Text;
                    SettingsService.Save();

                    foreach (var item in CartItems)
                    {
                        InventoryRepository.UpdateProductStock(item.ProductId, item.Quantity);
                    }

                    string nombreCliente = string.IsNullOrWhiteSpace(txtName.Text) ? "Consumidor Final" : txtName.Text;
                    SaveSaleToDatabase(nombreCliente);

                    string docsFolder = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                    string notasFolder = Path.Combine(docsFolder, "Notas de Venta");
                    if (!Directory.Exists(notasFolder)) Directory.CreateDirectory(notasFolder);

                    string safeName = nombreCliente.Replace(" ", "_");
                    string safeId = string.IsNullOrWhiteSpace(txtId.Text) ? "9999999999" : txtId.Text.Trim();
                    string fileName = $"{safeName}_{safeId}_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";
                    string filePath = Path.Combine(notasFolder, fileName);

                    var printService = new PrintService();
                    var itemList = CartItems.Select(i => (i.Name, i.Quantity, i.UnitPrice, i.SubTotal)).ToList();

                    string idImpresion = string.IsNullOrWhiteSpace(txtId.Text) ? "N/A" : txtId.Text;
                    string addressImpresion = string.IsNullOrWhiteSpace(txtAddress.Text) ? "N/A" : txtAddress.Text;
                    string phoneImpresion = string.IsNullOrWhiteSpace(txtPhone.Text) ? "N/A" : txtPhone.Text;

                    printService.GenerateSalesReceipt(filePath, nombreCliente, idImpresion, addressImpresion, phoneImpresion, DateTime.Now.ToString("dd/MM/yyyy"), itemList, _totalSale);

                    if (!string.IsNullOrWhiteSpace(txtPhone.Text))
                    {
                        string totalTexto = _totalSale.ToString("C2", CultureInfo.GetCultureInfo("en-US"));
                        string mensajeFinal = txtMessage.Text
                            .Replace("{Nombre}", nombreCliente)
                            .Replace("{Total}", totalTexto);

                        await WhatsAppService.SendMessageAsync(txtPhone.Text, mensajeFinal, filePath);
                    }

                    System.Diagnostics.Process.Start("explorer.exe", $"/select,\"{filePath}\"");

                    CartItems.Clear();
                    UpdateTotal();
                }
                catch (Exception ex)
                {
                    ShowMessage("Error", "Ocurrió un error: " + ex.Message);
                }
            }
        }

        private async void ShowMessage(string title, string content)
        {
            var dialog = new ContentDialog
            {
                Title = title,
                Content = content,
                CloseButtonText = "Aceptar",
                XamlRoot = this.XamlRoot
            };
            await dialog.ShowAsync();
        }
    }
}