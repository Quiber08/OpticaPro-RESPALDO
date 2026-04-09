using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Microsoft.UI.Text;
using OpticaPro.Models;
using OpticaPro.Services;
using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.UI.Xaml.Media;

namespace OpticaPro.Views
{
    public sealed partial class SuppliersPage : Page
    {
        public SuppliersPage()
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
            try
            {
                var suppliers = DatabaseService.GetConnection().Table<Laboratory>().ToList();
                SuppliersList.ItemsSource = suppliers;
                EmptyState.Visibility = suppliers.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex.Message);
            }
        }

        private async void AddSupplier_Click(object sender, RoutedEventArgs e)
        {
            await ShowSupplierDialog(null);
        }

        private async void EditSupplier_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is int id)
            {
                var supplier = DatabaseService.GetConnection().Table<Laboratory>().FirstOrDefault(s => s.Id == id);
                if (supplier != null)
                {
                    await ShowSupplierDialog(supplier);
                }
            }
        }

        private async void DeleteSupplier_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is int id)
            {
                ContentDialog deleteDialog = new ContentDialog
                {
                    Title = "Eliminar Registro",
                    Content = "¿Estás seguro de que deseas eliminar este proveedor/laboratorio? (Asegúrate de no haberlo usado en órdenes activas)",
                    PrimaryButtonText = "Eliminar",
                    CloseButtonText = "Cancelar",
                    DefaultButton = ContentDialogButton.Close,
                    XamlRoot = this.XamlRoot
                };

                var result = await deleteDialog.ShowAsync();

                if (result == ContentDialogResult.Primary)
                {
                    DatabaseService.GetConnection().Delete<Laboratory>(id);
                    LoadData();
                }
            }
        }

        private async Task ShowSupplierDialog(Laboratory existingSupplier)
        {
            bool isEdit = existingSupplier != null;

            ContentDialog dialog = new ContentDialog
            {
                Title = isEdit ? "Editar Registro" : "Nuevo Distribuidor / Laboratorio",
                PrimaryButtonText = "Guardar",
                CloseButtonText = "Cancelar",
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = this.XamlRoot
            };

            StackPanel panel = new StackPanel { Spacing = 15, MinWidth = 400 };

            ComboBox cmbType = new ComboBox { Header = "Tipo de Proveedor", Width = 400 };
            cmbType.Items.Add("Distribuidor (Venta de Lunas/Monturas)");
            cmbType.Items.Add("Laboratorio (Tallado, Biselado, etc.)");
            cmbType.SelectedIndex = 0;

            TextBox txtName = new TextBox { Header = "Nombre de la Empresa", PlaceholderText = "Ej: Zeiss, Essilor, Lab Central..." };
            TextBox txtPhone = new TextBox { Header = "Teléfono", PlaceholderText = "Ej: 0987654321" };
            TextBox txtEmail = new TextBox { Header = "Correo Electrónico", PlaceholderText = "Ej: contacto@empresa.com" };
            TextBox txtAddress = new TextBox { Header = "Dirección", PlaceholderText = "Ej: Av. Principal 123" };

            if (isEdit)
            {
                txtName.Text = existingSupplier.Name;
                txtPhone.Text = existingSupplier.Phone;
                txtEmail.Text = existingSupplier.Email;
                txtAddress.Text = existingSupplier.Address;
                if (existingSupplier.Type == "Laboratorio") cmbType.SelectedIndex = 1;
            }

            panel.Children.Add(cmbType);
            panel.Children.Add(txtName);
            panel.Children.Add(txtPhone);
            panel.Children.Add(txtEmail);
            panel.Children.Add(txtAddress);

            dialog.Content = panel;

            var result = await dialog.ShowAsync();

            if (result == ContentDialogResult.Primary)
            {
                if (string.IsNullOrWhiteSpace(txtName.Text)) return;

                Laboratory lab = isEdit ? existingSupplier : new Laboratory();
                lab.Name = txtName.Text;
                lab.Phone = txtPhone.Text;
                lab.Email = txtEmail.Text;
                lab.Address = txtAddress.Text;
                lab.Type = cmbType.SelectedIndex == 0 ? "Distribuidor" : "Laboratorio";

                if (isEdit)
                    DatabaseService.GetConnection().Update(lab);
                else
                    DatabaseService.GetConnection().Insert(lab);

                LoadData();
            }
        }

        // =========================================================
        // NUEVO: SISTEMA DE CATÁLOGO Y PRECIOS
        // =========================================================
        private async void ManageCatalog_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is int id)
            {
                var supplier = DatabaseService.GetConnection().Table<Laboratory>().FirstOrDefault(s => s.Id == id);
                if (supplier != null)
                {
                    await ShowCatalogDialog(supplier);
                }
            }
        }

        private async Task ShowCatalogDialog(Laboratory supplier)
        {
            ContentDialog dialog = new ContentDialog
            {
                Title = $"Catálogo de Costos: {supplier.Name}",
                CloseButtonText = "Cerrar",
                XamlRoot = this.XamlRoot
            };

            StackPanel mainPanel = new StackPanel { Spacing = 15, MinWidth = 500 };

            TextBlock infoTxt = new TextBlock
            {
                Text = "Agrega los servicios (ej. Biselado) o productos (ej. Cristal AR) que adquieres con este proveedor, y el costo de compra.",
                Foreground = new SolidColorBrush(Microsoft.UI.Colors.Gray),
                TextWrapping = TextWrapping.Wrap
            };

            // Formulario para añadir ítem
            Grid addGrid = new Grid { ColumnSpacing = 10 };
            addGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            addGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(120) });
            addGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            TextBox txtName = new TextBox { Header = "Descripción / Servicio", PlaceholderText = "Ej: Progresivo AR" };
            Grid.SetColumn(txtName, 0);

            TextBox txtCost = new TextBox { Header = "Costo ($)", PlaceholderText = "0.00" };
            txtCost.InputScope = new Microsoft.UI.Xaml.Input.InputScope();
            txtCost.InputScope.Names.Add(new Microsoft.UI.Xaml.Input.InputScopeName(Microsoft.UI.Xaml.Input.InputScopeNameValue.Number));
            Grid.SetColumn(txtCost, 1);

            Button btnAdd = new Button { Content = "Agregar", VerticalAlignment = VerticalAlignment.Bottom, Style = (Style)Application.Current.Resources["AccentButtonStyle"] };
            Grid.SetColumn(btnAdd, 2);

            addGrid.Children.Add(txtName);
            addGrid.Children.Add(txtCost);
            addGrid.Children.Add(btnAdd);

            // Lista visual
            ListView itemsList = new ListView
            {
                Height = 250,
                BorderBrush = new SolidColorBrush(Microsoft.UI.Colors.LightGray),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                SelectionMode = ListViewSelectionMode.None
            };

            // Función para recargar la lista en tiempo real
            void RefreshList()
            {
                var items = DatabaseService.GetConnection().Table<SupplierItem>().Where(i => i.SupplierId == supplier.Id).ToList();

                itemsList.Items.Clear();
                if (items.Count == 0)
                {
                    itemsList.Items.Add(new TextBlock { Text = "No hay productos registrados.", Foreground = new SolidColorBrush(Microsoft.UI.Colors.Gray), Margin = new Thickness(10) });
                    return;
                }

                foreach (var item in items)
                {
                    Grid g = new Grid { Padding = new Thickness(10), BorderBrush = new SolidColorBrush(Microsoft.UI.Colors.WhiteSmoke), BorderThickness = new Thickness(0, 0, 0, 1) };
                    g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                    g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                    TextBlock tbName = new TextBlock { Text = item.Name, VerticalAlignment = VerticalAlignment.Center };
                    Grid.SetColumn(tbName, 0);

                    TextBlock tbCost = new TextBlock { Text = $"$ {item.Cost:0.00}", FontWeight = FontWeights.Bold, Foreground = new SolidColorBrush(Microsoft.UI.Colors.DarkOliveGreen), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 15, 0) };
                    Grid.SetColumn(tbCost, 1);

                    Button btnDel = new Button { Content = "X", Foreground = new SolidColorBrush(Microsoft.UI.Colors.IndianRed), Tag = item.Id, Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent) };
                    btnDel.Click += (s, ev) =>
                    {
                        DatabaseService.GetConnection().Delete<SupplierItem>((int)((Button)s).Tag);
                        RefreshList();
                    };
                    Grid.SetColumn(btnDel, 2);

                    g.Children.Add(tbName);
                    g.Children.Add(tbCost);
                    g.Children.Add(btnDel);

                    itemsList.Items.Add(g);
                }
            }

            // Evento al dar clic en Agregar
            btnAdd.Click += (s, ev) =>
            {
                if (string.IsNullOrWhiteSpace(txtName.Text)) return;
                decimal.TryParse(txtCost.Text, out decimal cost);

                DatabaseService.GetConnection().Insert(new SupplierItem
                {
                    SupplierId = supplier.Id,
                    Name = txtName.Text,
                    Cost = cost
                });

                txtName.Text = "";
                txtCost.Text = "";
                txtName.Focus(FocusState.Programmatic);
                RefreshList();
            };

            RefreshList(); // Cargar la primera vez

            mainPanel.Children.Add(infoTxt);
            mainPanel.Children.Add(addGrid);
            mainPanel.Children.Add(itemsList);
            dialog.Content = mainPanel;

            await dialog.ShowAsync();
        }
    }
}