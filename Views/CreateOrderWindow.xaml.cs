using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using OpticaPro.Models;
using OpticaPro.Services;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Windows.UI;

namespace OpticaPro.Views
{
    public sealed partial class CreateOrderWindow : Window
    {
        private Patient _currentPatient;
        private OrderDisplayItem _orderToEdit;
        private List<Product> _allProducts;
        private ClinicalExam _selectedExam;

        private Product _selectedFrame;
        private Product _selectedLens;
        private decimal _customLensCost = 0;

        public CreateOrderWindow(Patient patient)
        {
            this.InitializeComponent();
            _currentPatient = patient;
            SetupWindow("Nueva Orden de Trabajo");

            DateTxt.Text = DateTime.Now.AddDays(3).ToString("dd/MM/yyyy");
            LoadPatientExams();
            this.Closed += Window_Closed;
        }

        public CreateOrderWindow(OrderDisplayItem item)
        {
            this.InitializeComponent();
            _orderToEdit = item;
            _currentPatient = item.PatientOwner;
            SetupWindow("Editar Orden de Trabajo");

            LoadPatientExams();
            LoadOrderData();
            this.Closed += Window_Closed;
        }

        private void Window_Closed(object sender, WindowEventArgs args)
        {
            this.Content = null;
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        private void SetupWindow(string title)
        {
            this.Title = title;
            if (_currentPatient != null)
                PatientNameTitle.Text = $"Cliente: {_currentPatient.FullName}";

            try { this.AppWindow.Resize(new Windows.Graphics.SizeInt32(950, 780)); } catch { }
        }

        // =========================================================
        //  1. EXÁMENES
        // =========================================================
        private async void SearchExamBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_currentPatient.ExamHistory == null || !_currentPatient.ExamHistory.Any())
            {
                var examenesBD = PatientRepository.GetExamsByPatientId(_currentPatient.Id);
                if (examenesBD != null && examenesBD.Count > 0)
                {
                    _currentPatient.ExamHistory = examenesBD;
                }
                else
                {
                    var noDataDialog = new ContentDialog
                    {
                        Title = "Sin Historial",
                        Content = "Este paciente no tiene exámenes registrados.",
                        CloseButtonText = "Aceptar",
                        XamlRoot = this.Content.XamlRoot
                    };
                    await noDataDialog.ShowAsync();
                    return;
                }
            }

            ContentDialog dialog = new ContentDialog
            {
                Title = "Seleccionar Examen",
                PrimaryButtonText = "Confirmar Selección",
                CloseButtonText = "Cancelar",
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = this.Content.XamlRoot
            };

            StackPanel panel = new StackPanel { Spacing = 15, MinWidth = 400 };

            TextBox searchBox = new TextBox
            {
                PlaceholderText = "Filtrar por fecha...",
                Header = "Buscar en Historial",
                InputScope = new Microsoft.UI.Xaml.Input.InputScope { Names = { new Microsoft.UI.Xaml.Input.InputScopeName(Microsoft.UI.Xaml.Input.InputScopeNameValue.Search) } }
            };

            ListView examList = new ListView
            {
                Height = 250,
                SelectionMode = ListViewSelectionMode.Single,
                BorderThickness = new Thickness(1),
                BorderBrush = new SolidColorBrush(Microsoft.UI.Colors.LightGray),
                CornerRadius = new CornerRadius(4),
                ItemsSource = _currentPatient.ExamHistory.OrderByDescending(x => x.Date).ToList()
            };

            string examTemplate = @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <Grid Padding='10'>
                        <Grid.ColumnDefinitions>
                            <ColumnDefinition Width='Auto'/>
                            <ColumnDefinition Width='*'/>
                        </Grid.ColumnDefinitions>
                        <Border Grid.Column='0' Background='#F0F3F9' Width='40' Height='40' CornerRadius='20' Margin='0,0,15,0'>
                            <FontIcon Glyph='&#xE787;' FontFamily='Segoe MDL2 Assets' Foreground='#0078D7' FontSize='16' HorizontalAlignment='Center' VerticalAlignment='Center'/>
                        </Border>
                        <StackPanel Grid.Column='1' VerticalAlignment='Center'>
                            <TextBlock Text='{Binding Date}' FontWeight='SemiBold' FontSize='15'/>
                            <TextBlock Text='Examen Clínico' Foreground='Gray' FontSize='12'/>
                        </StackPanel>
                    </Grid>
                </DataTemplate>";

            try { examList.ItemTemplate = (DataTemplate)XamlReader.Load(examTemplate); } catch { }

            searchBox.TextChanged += (s, args) =>
            {
                var query = searchBox.Text.ToLower().Trim();
                if (string.IsNullOrEmpty(query)) examList.ItemsSource = _currentPatient.ExamHistory.OrderByDescending(x => x.Date).ToList();
                else examList.ItemsSource = _currentPatient.ExamHistory
                        .Where(x => x.Date != null && x.Date.Contains(query))
                        .OrderByDescending(x => x.Date).ToList();
            };

            panel.Children.Add(searchBox);
            panel.Children.Add(examList);
            dialog.Content = panel;

            var result = await dialog.ShowAsync();

            if (result == ContentDialogResult.Primary && examList.SelectedItem is ClinicalExam selected)
            {
                SetSelectedExam(selected);
            }
        }

        private void SetSelectedExam(ClinicalExam exam)
        {
            _selectedExam = exam;

            if (_selectedExam != null)
            {
                ExamTxt.Text = $"Examen del {_selectedExam.Date}";
                ExamPreviewGrid.Visibility = Visibility.Visible;
                NoExamMessage.Visibility = Visibility.Collapsed;

                TxtSphOD.Text = string.IsNullOrEmpty(exam.SphereOD) ? "N/A" : exam.SphereOD;
                TxtCylOD.Text = string.IsNullOrEmpty(exam.CylOD) ? "-" : exam.CylOD;
                TxtAxisOD.Text = string.IsNullOrEmpty(exam.AxisOD) ? "-" : exam.AxisOD;
                TxtAddOD.Text = string.IsNullOrEmpty(exam.AddOD) ? "" : "ADD: " + exam.AddOD;

                TxtSphOI.Text = string.IsNullOrEmpty(exam.SphereOI) ? "N/A" : exam.SphereOI;
                TxtCylOI.Text = string.IsNullOrEmpty(exam.CylOI) ? "-" : exam.CylOI;
                TxtAxisOI.Text = string.IsNullOrEmpty(exam.AxisOI) ? "-" : exam.AxisOI;
                TxtAddOI.Text = string.IsNullOrEmpty(exam.AddOI) ? "" : "ADD: " + exam.AddOI;
            }
            else
            {
                ExamTxt.Text = "";
                ExamPreviewGrid.Visibility = Visibility.Collapsed;
                NoExamMessage.Visibility = Visibility.Visible;
            }
        }

        private void LoadPatientExams()
        {
            if (_currentPatient.ExamHistory != null && _currentPatient.ExamHistory.Any())
            {
                var latestExam = _currentPatient.ExamHistory.OrderByDescending(x => x.Date).FirstOrDefault();
                SetSelectedExam(latestExam);
                SearchExamBtn.IsEnabled = true;
            }
            else
            {
                var examenesBD = PatientRepository.GetExamsByPatientId(_currentPatient.Id);
                if (examenesBD != null && examenesBD.Any())
                {
                    _currentPatient.ExamHistory = examenesBD;
                    SetSelectedExam(examenesBD.First());
                    SearchExamBtn.IsEnabled = true;
                }
                else
                {
                    ExamTxt.Text = "No hay exámenes registrados";
                    ExamPreviewGrid.Visibility = Visibility.Collapsed;
                    NoExamMessage.Text = "Este paciente no tiene historial clínico.";
                    SearchExamBtn.IsEnabled = false;
                }
            }
        }

        // =========================================================
        //  2. ARMAZONES
        // =========================================================

        private void OwnFrameBtn_Click(object sender, RoutedEventArgs e)
        {
            _selectedFrame = null;
            FrameTxt.Text = "Armazón Propio del Cliente";
        }

        private async void SearchFrameBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_allProducts == null) _allProducts = InventoryRepository.GetAllProducts();

            var frameProducts = _allProducts.Where(p => p.Stock > 0 && p.Category != null &&
                (p.Category.ToLower().Contains("armaz") || p.Category.ToLower().Contains("montura"))).ToList();

            ContentDialog dialog = new ContentDialog
            {
                Title = "Buscador de Inventario (Armazones)",
                PrimaryButtonText = "Seleccionar",
                CloseButtonText = "Cancelar",
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = this.Content.XamlRoot
            };

            StackPanel panel = new StackPanel { Spacing = 15, MinWidth = 450 };

            TextBox searchBox = new TextBox
            {
                PlaceholderText = "Escribe código, marca o nombre...",
                Header = "Buscar Armazón",
                InputScope = new Microsoft.UI.Xaml.Input.InputScope { Names = { new Microsoft.UI.Xaml.Input.InputScopeName(Microsoft.UI.Xaml.Input.InputScopeNameValue.Search) } }
            };

            ListView resultsList = new ListView
            {
                Height = 300,
                SelectionMode = ListViewSelectionMode.Single,
                BorderThickness = new Thickness(1),
                BorderBrush = new SolidColorBrush(Microsoft.UI.Colors.LightGray),
                CornerRadius = new CornerRadius(4),
                ItemsSource = frameProducts
            };

            if (this.Content is FrameworkElement root && root.Resources.TryGetValue("ProductSearchTemplate", out object template))
                resultsList.ItemTemplate = (DataTemplate)template;
            else
            {
                string prodTemplate = @"<DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'><StackPanel Padding='10'><TextBlock Text='{Binding Brand}' FontWeight='Bold'/><TextBlock Text='{Binding Name}'/><TextBlock Text='{Binding Code}' Foreground='Gray' FontSize='12'/></StackPanel></DataTemplate>";
                try { resultsList.ItemTemplate = (DataTemplate)XamlReader.Load(prodTemplate); } catch { }
            }

            searchBox.TextChanged += (s, args) =>
            {
                var query = searchBox.Text.ToLower().Trim();
                if (string.IsNullOrEmpty(query)) resultsList.ItemsSource = frameProducts;
                else resultsList.ItemsSource = frameProducts.Where(p => (p.Name != null && p.Name.ToLower().Contains(query)) || (p.Brand != null && p.Brand.ToLower().Contains(query)) || (p.Code != null && p.Code.ToLower().Contains(query))).ToList();
            };

            panel.Children.Add(searchBox);
            panel.Children.Add(resultsList);
            dialog.Content = panel;

            var result = await dialog.ShowAsync();

            if (result == ContentDialogResult.Primary && resultsList.SelectedItem is Product selectedProduct)
            {
                _selectedFrame = selectedProduct;
                FrameTxt.Text = $"{selectedProduct.Brand} {selectedProduct.Name} (Cód: {selectedProduct.Code})";
            }
        }

        // =========================================================
        //  3. ORIGEN DE LUNAS
        // =========================================================

        private async void SearchLensBtn_Click(object sender, RoutedEventArgs e)
        {
            ContentDialog dialog = new ContentDialog
            {
                Title = "Origen del Cristal",
                Content = "¿De dónde provienen los cristales / lunas para esta orden?",
                PrimaryButtonText = "Mi Inventario (Stock)",
                SecondaryButtonText = "De un Proveedor",
                CloseButtonText = "Cancelar",
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = this.Content.XamlRoot
            };

            var result = await dialog.ShowAsync();

            if (result == ContentDialogResult.Primary)
            {
                OpenInventoryLensSearch();
            }
            else if (result == ContentDialogResult.Secondary)
            {
                OpenSupplierLensSearch();
            }
        }

        private async void OpenInventoryLensSearch()
        {
            if (_allProducts == null) _allProducts = InventoryRepository.GetAllProducts();

            var lensProducts = _allProducts.Where(p => p.Stock > 0 && p.Category != null &&
                (p.Category.ToLower().Contains("luna") || p.Category.ToLower().Contains("cristal") || p.Category.ToLower().Contains("lente"))).ToList();

            ContentDialog dialog = new ContentDialog
            {
                Title = "Lunas en Stock (Inventario Físico)",
                PrimaryButtonText = "Seleccionar",
                CloseButtonText = "Cancelar",
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = this.Content.XamlRoot
            };

            StackPanel panel = new StackPanel { Spacing = 15, MinWidth = 450 };

            TextBox searchBox = new TextBox
            {
                PlaceholderText = "Escribe código, tipo o material...",
                Header = "Buscar"
            };

            ListView resultsList = new ListView
            {
                Height = 300,
                SelectionMode = ListViewSelectionMode.Single,
                BorderThickness = new Thickness(1),
                BorderBrush = new SolidColorBrush(Microsoft.UI.Colors.LightGray),
                CornerRadius = new CornerRadius(4),
                ItemsSource = lensProducts
            };

            string prodTemplate = @"<DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'><StackPanel Padding='10'><TextBlock Text='{Binding Brand}' FontWeight='Bold'/><TextBlock Text='{Binding Name}'/><TextBlock Text='{Binding Code}' Foreground='Gray' FontSize='12'/></StackPanel></DataTemplate>";
            try { resultsList.ItemTemplate = (DataTemplate)XamlReader.Load(prodTemplate); } catch { }

            searchBox.TextChanged += (s, args) =>
            {
                var query = searchBox.Text.ToLower().Trim();
                if (string.IsNullOrEmpty(query)) resultsList.ItemsSource = lensProducts;
                else resultsList.ItemsSource = lensProducts.Where(p => (p.Name != null && p.Name.ToLower().Contains(query)) || (p.Brand != null && p.Brand.ToLower().Contains(query)) || (p.Code != null && p.Code.ToLower().Contains(query))).ToList();
            };

            panel.Children.Add(searchBox);
            panel.Children.Add(resultsList);
            dialog.Content = panel;

            if (await dialog.ShowAsync() == ContentDialogResult.Primary && resultsList.SelectedItem is Product selectedProduct)
            {
                _selectedLens = selectedProduct;
                _customLensCost = 0;
                LensTxt.Text = $"{selectedProduct.Brand} {selectedProduct.Name} (Cód: {selectedProduct.Code})";
            }
        }

        private async void OpenSupplierLensSearch()
        {
            var distribuidores = DatabaseService.GetConnection().Table<Laboratory>()
                .Where(l => l.Type == "Distribuidor").ToList();

            if (distribuidores.Count == 0)
            {
                ShowError("No tienes Distribuidores registrados. Regístralos en la sección 'Comercial -> Proveedores / Labs'.");
                return;
            }

            ContentDialog supplierDialog = new ContentDialog
            {
                Title = "Seleccionar Distribuidor",
                PrimaryButtonText = "Ver Catálogo",
                CloseButtonText = "Cancelar",
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = this.Content.XamlRoot
            };

            ListView supplierList = new ListView
            {
                ItemsSource = distribuidores,
                DisplayMemberPath = "Name",
                SelectionMode = ListViewSelectionMode.Single,
                Height = 200,
                BorderThickness = new Thickness(1),
                BorderBrush = new SolidColorBrush(Microsoft.UI.Colors.LightGray),
                CornerRadius = new CornerRadius(4)
            };

            supplierDialog.Content = supplierList;

            var suppResult = await supplierDialog.ShowAsync();

            if (suppResult == ContentDialogResult.Primary && supplierList.SelectedItem is Laboratory selectedSupplier)
            {
                var catalog = DatabaseService.GetConnection().Table<SupplierItem>()
                    .Where(i => i.SupplierId == selectedSupplier.Id).ToList();

                if (catalog.Count == 0)
                {
                    ShowError($"El distribuidor '{selectedSupplier.Name}' aún no tiene productos. Agrégalos en 'Comercial -> Proveedores'.");
                    return;
                }

                ContentDialog catalogDialog = new ContentDialog
                {
                    Title = $"Catálogo de {selectedSupplier.Name}",
                    PrimaryButtonText = "Seleccionar Cristal",
                    CloseButtonText = "Cancelar",
                    DefaultButton = ContentDialogButton.Primary,
                    XamlRoot = this.Content.XamlRoot
                };

                ListView catalogList = new ListView
                {
                    ItemsSource = catalog,
                    SelectionMode = ListViewSelectionMode.Single,
                    Height = 250,
                    BorderThickness = new Thickness(1),
                    BorderBrush = new SolidColorBrush(Microsoft.UI.Colors.LightGray),
                    CornerRadius = new CornerRadius(4)
                };

                string catTemplate = @"
                    <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                        <Grid Padding='10'>
                            <Grid.ColumnDefinitions>
                                <ColumnDefinition Width='*'/>
                                <ColumnDefinition Width='Auto'/>
                            </Grid.ColumnDefinitions>
                            <TextBlock Text='{Binding Name}' Grid.Column='0' FontWeight='SemiBold' VerticalAlignment='Center'/>
                            <StackPanel Grid.Column='1' Orientation='Horizontal' Spacing='4'>
                                <TextBlock Text='$' Foreground='DarkOliveGreen' FontWeight='Bold'/>
                                <TextBlock Text='{Binding Cost}' Foreground='DarkOliveGreen' FontWeight='Bold'/>
                            </StackPanel>
                        </Grid>
                    </DataTemplate>";
                try { catalogList.ItemTemplate = (DataTemplate)XamlReader.Load(catTemplate); } catch { }

                catalogDialog.Content = catalogList;

                if (await catalogDialog.ShowAsync() == ContentDialogResult.Primary && catalogList.SelectedItem is SupplierItem selectedItem)
                {
                    _selectedLens = null;
                    _customLensCost = selectedItem.Cost;
                    LensTxt.Text = $"{selectedItem.Name} ({selectedSupplier.Name})";
                }
            }
        }

        // =========================================================
        //  4. LABORATORIOS 
        // =========================================================
        private async void SearchLabBtn_Click(object sender, RoutedEventArgs e)
        {
            List<Laboratory> laboratorios = new List<Laboratory>();
            try
            {
                laboratorios = DatabaseService.GetConnection().Table<Laboratory>()
                                .Where(l => l.Type == "Laboratorio").ToList();

                if (laboratorios.Count == 0)
                {
                    laboratorios = DatabaseService.GetConnection().Table<Laboratory>().ToList();
                }
            }
            catch { }

            ContentDialog dialog = new ContentDialog
            {
                Title = "Seleccionar Laboratorio",
                PrimaryButtonText = "Seleccionar",
                SecondaryButtonText = "Registro Rápido",
                CloseButtonText = "Cancelar",
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = this.Content.XamlRoot
            };

            StackPanel panel = new StackPanel { Spacing = 15, MinWidth = 400 };

            TextBox searchBox = new TextBox
            {
                PlaceholderText = "Escribe el nombre del laboratorio...",
                Header = "Buscar Laboratorio",
                InputScope = new Microsoft.UI.Xaml.Input.InputScope { Names = { new Microsoft.UI.Xaml.Input.InputScopeName(Microsoft.UI.Xaml.Input.InputScopeNameValue.Search) } }
            };

            ListView resultsList = new ListView
            {
                Height = 250,
                SelectionMode = ListViewSelectionMode.Single,
                BorderThickness = new Thickness(1),
                BorderBrush = new SolidColorBrush(Microsoft.UI.Colors.LightGray),
                CornerRadius = new CornerRadius(4),
                ItemsSource = laboratorios
            };

            string labTemplate = @"
                <DataTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'>
                    <StackPanel Padding='10'>
                        <TextBlock Text='{Binding Name}' FontWeight='Bold'/>
                        <StackPanel Orientation='Horizontal' Spacing='5'>
                            <TextBlock Text='{Binding Type}' Foreground='DodgerBlue' FontSize='12'/>
                            <TextBlock Text='-' Foreground='Gray' FontSize='12'/>
                            <TextBlock Text='{Binding Phone}' Foreground='Gray' FontSize='12'/>
                        </StackPanel>
                    </StackPanel>
                </DataTemplate>";
            try { resultsList.ItemTemplate = (DataTemplate)XamlReader.Load(labTemplate); } catch { }

            searchBox.TextChanged += (s, args) =>
            {
                var query = searchBox.Text.ToLower().Trim();
                if (string.IsNullOrEmpty(query))
                    resultsList.ItemsSource = laboratorios;
                else
                    resultsList.ItemsSource = laboratorios.Where(l => l.Name != null && l.Name.ToLower().Contains(query)).ToList();
            };

            panel.Children.Add(searchBox);
            panel.Children.Add(resultsList);
            dialog.Content = panel;

            var result = await dialog.ShowAsync();

            if (result == ContentDialogResult.Primary && resultsList.SelectedItem is Laboratory selectedLab)
            {
                LabTxt.Text = selectedLab.Name;
            }
            else if (result == ContentDialogResult.Secondary)
            {
                CreateNewLabDialog();
            }
        }

        private async void CreateNewLabDialog()
        {
            ContentDialog dialog = new ContentDialog
            {
                Title = "Registro Rápido de Laboratorio",
                PrimaryButtonText = "Guardar",
                CloseButtonText = "Cancelar",
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = this.Content.XamlRoot
            };

            StackPanel panel = new StackPanel { Spacing = 15, MinWidth = 400 };

            TextBox txtName = new TextBox { Header = "Nombre del Laboratorio", PlaceholderText = "Ej: Lab. Sur" };
            TextBox txtPhone = new TextBox { Header = "Teléfono / Contacto", PlaceholderText = "Opcional" };

            panel.Children.Add(txtName);
            panel.Children.Add(txtPhone);
            dialog.Content = panel;

            var result = await dialog.ShowAsync();

            if (result == ContentDialogResult.Primary)
            {
                if (string.IsNullOrWhiteSpace(txtName.Text))
                {
                    ShowError("El nombre del laboratorio es obligatorio.");
                    return;
                }

                Laboratory newLab = new Laboratory
                {
                    Name = txtName.Text,
                    Phone = txtPhone.Text,
                    Type = "Laboratorio"
                };

                try
                {
                    DatabaseService.GetConnection().Insert(newLab);
                    LabTxt.Text = newLab.Name;
                    ShowError("Laboratorio guardado y seleccionado correctamente.", "¡Éxito!");
                }
                catch (Exception ex)
                {
                    ShowError("Error al guardar laboratorio: " + ex.Message);
                }
            }
        }

        // =========================================================
        //  5. CARGA Y GUARDADO FINAL
        // =========================================================

        private void LoadOrderData()
        {
            if (_orderToEdit == null) return;

            var data = _orderToEdit.OrderData;

            FrameTxt.Text = data.FrameModel;
            LensTxt.Text = data.LensType;
            DateTxt.Text = data.DeliveryDate;
            LabTxt.Text = data.Laboratory;
            LabCostTxt.Text = data.LabCost.ToString();
            TotalTxt.Text = data.TotalAmount.ToString();
            DepositTxt.Text = data.Deposit.ToString();

            if (!string.IsNullOrEmpty(data.LensDesign) && CmbLensDesign != null)
            {
                foreach (ComboBoxItem item in CmbLensDesign.Items)
                {
                    if (item.Content?.ToString() == data.LensDesign)
                    {
                        CmbLensDesign.SelectedItem = item;
                        break;
                    }
                }
            }

            if (!string.IsNullOrEmpty(data.PaymentMethod) && CmbPaymentMethod != null)
            {
                foreach (ComboBoxItem item in CmbPaymentMethod.Items)
                {
                    if (item.Content?.ToString() == data.PaymentMethod)
                    {
                        CmbPaymentMethod.SelectedItem = item;
                        break;
                    }
                }
            }

            if (data.Status == "Plan Acumulativo") AccumulativePlanSwitch.IsOn = true;

            CalculateBalance();
        }

        private void AccumulativePlanSwitch_Toggled(object sender, RoutedEventArgs e)
        {
            if (AccumulativePlanSwitch.IsOn) DepositTxt.Header = "Primer Pago / Abono";
            else DepositTxt.Header = "Abono Inicial ($)";
        }

        private void CalculateBalance_TextChanged(object sender, TextChangedEventArgs e) => CalculateBalance();

        private void CalculateBalance()
        {
            decimal.TryParse(TotalTxt.Text, out decimal total);
            decimal.TryParse(DepositTxt.Text, out decimal deposit);

            decimal balance = total - deposit;
            BalanceLabel.Text = balance.ToString("C2");

            if (balance < 0) BalanceLabel.Foreground = new SolidColorBrush(Microsoft.UI.Colors.Red);
            else if (balance == 0) BalanceLabel.Foreground = new SolidColorBrush(Microsoft.UI.Colors.Green);
            else BalanceLabel.Foreground = new SolidColorBrush(Microsoft.UI.Colors.OrangeRed);
        }

        // =========================================================
        // BOTÓN: GUARDAR Y ENVIAR POR WHATSAPP AUTOMÁTICAMENTE
        // =========================================================
        private async void SaveAndWhatsApp_Click(object sender, RoutedEventArgs e)
        {
            decimal.TryParse(TotalTxt.Text, out decimal total);
            decimal.TryParse(DepositTxt.Text, out decimal abono);
            decimal saldo = total - abono;

            // 1. CARGAR PLANTILLA DESDE SQLITE
            string msgTemplate = SettingsService.Current.OrderMsgTemplate;
            if (string.IsNullOrEmpty(msgTemplate))
            {
                msgTemplate = "Hola {Nombre}, adjunto le enviaremos el detalle de su orden de trabajo en ÓpticaPro. Saldo pendiente: {Saldo}.";
            }

            // 2. MOSTRAR LA PLANTILLA EDITABLE
            TextBox txtMessage = new TextBox
            {
                Header = "Plantilla WhatsApp (Usa {Nombre} y {Saldo} como comodines)",
                Text = msgTemplate,
                TextWrapping = TextWrapping.Wrap,
                AcceptsReturn = true,
                Height = 80
            };

            var dialogConfirm = new ContentDialog
            {
                Title = "Confirmar Envío de WhatsApp",
                Content = txtMessage,
                PrimaryButtonText = "Generar PDF y Enviar",
                CloseButtonText = "Cancelar",
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = this.Content.XamlRoot
            };

            if (await dialogConfirm.ShowAsync() != ContentDialogResult.Primary)
            {
                return; // Si cancela, no enviamos
            }

            try
            {
                // 3. GUARDAR LA NUEVA PLANTILLA EN SQLITE PARA EL FUTURO
                SettingsService.Current.OrderMsgTemplate = txtMessage.Text;
                SettingsService.Save();

                var itemList = new List<(string Description, int Qty, decimal UnitPrice, decimal SubTotal)>();

                string frameName = string.IsNullOrWhiteSpace(FrameTxt.Text) ? "Armazón Propio del Cliente" : FrameTxt.Text;
                if (frameName != "Armazón Propio del Cliente")
                {
                    decimal framePrice = _selectedFrame?.Price ?? 0;
                    itemList.Add((frameName, 1, framePrice, framePrice));
                }

                string lensName = string.IsNullOrWhiteSpace(LensTxt.Text) ? "Sin Lunas" : LensTxt.Text;
                if (lensName != "Sin Lunas")
                {
                    decimal lensPrice = _selectedLens?.Price ?? total;
                    if (frameName != "Armazón Propio del Cliente") lensPrice = total - (_selectedFrame?.Price ?? 0);
                    itemList.Add((lensName, 1, lensPrice, lensPrice));
                }

                if (!itemList.Any()) itemList.Add(("Servicio Óptico / Otros", 1, total, total));

                string docsFolder = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                string notasFolder = Path.Combine(docsFolder, "Notas de Venta");
                if (!Directory.Exists(notasFolder)) Directory.CreateDirectory(notasFolder);

                string safeName = string.IsNullOrWhiteSpace(_currentPatient.FullName) ? "Paciente" : _currentPatient.FullName.Replace(" ", "_");
                string fileName = $"OrdenTrabajo_{safeName}_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";
                string filePath = Path.Combine(notasFolder, fileName);

                var printService = new PrintService();

                string idCliente = string.IsNullOrWhiteSpace(_currentPatient.Dni) ? "N/A" : _currentPatient.Dni;
                string telCliente = string.IsNullOrWhiteSpace(_currentPatient.Phone) ? "N/A" : _currentPatient.Phone;
                string dirCliente = string.IsNullOrWhiteSpace(_currentPatient.Address) ? "N/A" : _currentPatient.Address;

                printService.GenerateSalesReceipt(filePath, _currentPatient.FullName, idCliente, dirCliente, telCliente, DateTime.Now.ToString("dd/MM/yyyy"), itemList, total, abono, saldo);

                if (!string.IsNullOrWhiteSpace(telCliente) && telCliente != "N/A")
                {
                    // 4. REEMPLAZAR COMODINES POR LOS DATOS DE ESTA ÓRDEN
                    string saldoTexto = saldo.ToString("C2", CultureInfo.GetCultureInfo("en-US"));
                    string mensajeFinal = txtMessage.Text
                        .Replace("{Nombre}", _currentPatient.FullName)
                        .Replace("{Saldo}", saldoTexto);

                    await WhatsAppService.SendMessageAsync(telCliente, mensajeFinal, filePath);
                }

                System.Diagnostics.Process.Start("explorer.exe", $"/select,\"{filePath}\"");

                SaveOrder_Click(sender, e);
            }
            catch (Exception ex)
            {
                ShowError($"Hubo un error generando el PDF o WhatsApp: {ex.Message}");
            }
        }

        // --- BOTÓN: SOLO GUARDAR ---
        private void SaveOrder_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(FrameTxt.Text)) FrameTxt.Text = "Armazón Propio del Cliente";
            if (string.IsNullOrWhiteSpace(LensTxt.Text)) LensTxt.Text = "Sin Lunas / No especificado";

            if (CmbLensDesign.SelectedItem == null)
            {
                ShowError("Por favor, selecciona el Diseño del Lente (Monofocal, Bifocal, Progresivo, etc.).");
                return;
            }

            string disenoLente = (CmbLensDesign.SelectedItem as ComboBoxItem)?.Content?.ToString();

            decimal.TryParse(TotalTxt.Text, out decimal total);
            decimal.TryParse(DepositTxt.Text, out decimal abono);
            decimal.TryParse(LabCostTxt.Text, out decimal costo);

            string estado = "En Taller";
            if (AccumulativePlanSwitch.IsOn) estado = "Plan Acumulativo";
            else if (total > 0 && total <= abono) estado = "Pagado / En Taller";

            string examInfo = "";
            if (_selectedExam != null) examInfo = $" [Medida: {_selectedExam.Date}]";

            Order orderToSave;
            if (_orderToEdit != null) orderToSave = _orderToEdit.OrderData;
            else
            {
                orderToSave = new Order();
                orderToSave.Date = DateTime.Now.ToString("dd/MM/yyyy");
                orderToSave.Status = "Pendiente";
                orderToSave.ClientName = _currentPatient.FullName;
                orderToSave.PatientId = _currentPatient.Id.ToString();
            }

            orderToSave.FrameModel = FrameTxt.Text;
            orderToSave.LensDesign = disenoLente;

            string formaDePago = (CmbPaymentMethod.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Efectivo";
            orderToSave.PaymentMethod = formaDePago;

            if (_selectedFrame != null)
            {
                orderToSave.FrameCost = _selectedFrame.PurchasePrice;
                if (_orderToEdit == null && _selectedFrame.Stock > 0)
                    DatabaseService.GetConnection().Execute("UPDATE Product SET Stock = Stock - 1 WHERE Id = ?", _selectedFrame.Id);
            }
            else if (_orderToEdit == null) orderToSave.FrameCost = 0;

            if (_selectedLens != null)
            {
                orderToSave.LensCost = _selectedLens.PurchasePrice;
                if (_orderToEdit == null && _selectedLens.Stock > 0)
                    DatabaseService.GetConnection().Execute("UPDATE Product SET Stock = Stock - 1 WHERE Id = ?", _selectedLens.Id);
            }
            else if (_customLensCost > 0)
            {
                orderToSave.LensCost = _customLensCost;
            }
            else if (_orderToEdit == null)
            {
                orderToSave.LensCost = 0;
            }

            string fullLensDescription = LensTxt.Text;
            if (!fullLensDescription.Contains(disenoLente) && disenoLente != "Solo Montura / No aplica")
                fullLensDescription = $"{disenoLente} - {fullLensDescription}";

            if (_orderToEdit != null && (orderToSave.LensType?.Contains("[Medida:") == true))
                orderToSave.LensType = fullLensDescription;
            else
                orderToSave.LensType = fullLensDescription + examInfo;

            orderToSave.DeliveryDate = DateTxt.Text;
            orderToSave.Laboratory = LabTxt.Text;
            orderToSave.LabCost = costo;
            orderToSave.TotalAmount = total;
            orderToSave.Deposit = abono;

            orderToSave.Balance = total - abono;
            orderToSave.Status = estado;

            try
            {
                PatientRepository.SaveOrder(orderToSave);
                this.Close();
            }
            catch (Exception ex)
            {
                ShowError($"Error al guardar en base de datos: {ex.Message}");
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) => this.Close();

        private async void ShowError(string msg, string title = "Atención")
        {
            var dialog = new ContentDialog
            {
                Title = title,
                Content = msg,
                CloseButtonText = "Entendido",
                XamlRoot = this.Content.XamlRoot
            };
            await dialog.ShowAsync();
        }
    }
}