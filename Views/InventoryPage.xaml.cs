using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using OpticaPro.Models;
using OpticaPro.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace OpticaPro.Views
{
    public sealed partial class InventoryPage : Page
    {
        private List<Product> _allProducts;

        public InventoryPage()
        {
            this.InitializeComponent();
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            LoadData();
        }

        private void LoadData()
        {
            _allProducts = InventoryRepository.GetAllProducts() ?? new List<Product>();
            ApplyFilters();
            UpdateKPIs();
        }

        private void UpdateKPIs()
        {
            if (_allProducts == null) return;
            if (TxtTotalItems != null) TxtTotalItems.Text = _allProducts.Count.ToString();
            if (TxtLowStock != null) TxtLowStock.Text = _allProducts.Count(p => p.Stock <= 5).ToString();

            // NUEVO: Calcular la Inversión Total (Costo de Compra * Stock disponible)
            decimal totalInvestment = _allProducts.Sum(p => p.PurchasePrice * p.Stock);

            // Si agregas un TextBlock en tu XAML llamado TxtTotalInvestment, descomenta esta línea:
            // if (TxtTotalInvestment != null) TxtTotalInvestment.Text = totalInvestment.ToString("C2", new System.Globalization.CultureInfo("en-US"));
        }

        private void ApplyFilters()
        {
            if (_allProducts == null) return;

            var query = SearchBox.Text?.ToLower() ?? "";
            var category = (CmbCategoryFilter.SelectedItem as ComboBoxItem)?.Content?.ToString();

            var filtered = _allProducts.Where(p =>
            {
                var pName = p.Name?.ToLower() ?? "";
                var pCode = p.Code?.ToLower() ?? "";
                var pBrand = p.Brand?.ToLower() ?? "";
                bool matchesSearch = pName.Contains(query) || pCode.Contains(query) || pBrand.Contains(query);
                bool matchesCategory = category == null || category == "Todos" || category == "Categoría" || p.Category == category;
                return matchesSearch && matchesCategory;
            }).ToList();

            if (InventoryList != null) InventoryList.ItemsSource = filtered;
            if (EmptyState != null) EmptyState.Visibility = filtered.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void SearchBox_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args) => ApplyFilters();
        private void CmbCategoryFilter_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyFilters();

        // --- VENTANA DE PRODUCTO ---
        private void AddProduct_Click(object sender, RoutedEventArgs e)
        {
            var window = new ProductWindow(null); // Pasamos null para crear nuevo
            window.Activate();
            window.Closed += (s, args) => LoadData(); // Recargar lista al cerrar ventana
        }

        private void EditProduct_Click(object sender, RoutedEventArgs e)
        {
            var btn = sender as Button;
            var product = btn?.Tag as Product;
            if (product != null)
            {
                var window = new ProductWindow(product); // Pasamos el producto a editar
                window.Activate();
                window.Closed += (s, args) => LoadData(); // Recargar lista al cerrar ventana
            }
        }

        // =========================================================
        // MÉTODO DE ELIMINACIÓN MODIFICADO CON SEGURIDAD
        // =========================================================
        private async void DeleteProduct_Click(object sender, RoutedEventArgs e)
        {
            var btn = sender as Button;
            var product = btn?.Tag as Product;
            if (product != null)
            {
                // 1. SEGURIDAD: VERIFICAR ROL
                if (SecurityService.CurrentUserRole != "Admin")
                {
                    // Si no es admin, pedir contraseña
                    bool authorized = await RequestAdminAuth();
                    if (!authorized) return; // Si falla la autorización, salir
                }

                // 2. CONFIRMACIÓN ESTÁNDAR
                ContentDialog deleteDialog = new ContentDialog
                {
                    Title = "Eliminar Producto",
                    Content = $"¿Eliminar '{product.Name}' del inventario?",
                    PrimaryButtonText = "Eliminar",
                    CloseButtonText = "Cancelar",
                    DefaultButton = ContentDialogButton.Close,
                    XamlRoot = this.XamlRoot
                };

                if (await deleteDialog.ShowAsync() == ContentDialogResult.Primary)
                {
                    InventoryRepository.DeleteProduct(product);
                    LoadData();
                }
            }
        }

        // --- MÉTODO AUXILIAR PARA PEDIR CLAVE DE ADMIN ---
        private async Task<bool> RequestAdminAuth()
        {
            PasswordBox inputPass = new PasswordBox { PlaceholderText = "Contraseña de Administrador" };
            StackPanel panel = new StackPanel { Spacing = 10 };
            panel.Children.Add(new TextBlock { Text = "Esta acción requiere autorización de administrador." });
            panel.Children.Add(inputPass);

            ContentDialog authDialog = new ContentDialog
            {
                Title = "Autorización Requerida",
                Content = panel,
                PrimaryButtonText = "Autorizar",
                CloseButtonText = "Cancelar",
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = this.XamlRoot
            };

            var result = await authDialog.ShowAsync();

            if (result == ContentDialogResult.Primary)
            {
                if (SecurityService.VerifyAdminPassword(inputPass.Password))
                {
                    return true;
                }
                else
                {
                    ContentDialog errorDialog = new ContentDialog
                    {
                        Title = "Error",
                        Content = "Contraseña incorrecta.",
                        CloseButtonText = "Ok",
                        XamlRoot = this.XamlRoot
                    };
                    await errorDialog.ShowAsync();
                    return false;
                }
            }
            return false;
        }

        private void BulkAdd_Click(object sender, RoutedEventArgs e)
        {
            var bulkWindow = new BulkInventoryWindow();
            bulkWindow.Activate();
            bulkWindow.Closed += (s, args) => { LoadData(); };
        }
    }
}