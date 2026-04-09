using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using OpticaPro.Models;
using OpticaPro.Services;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace OpticaPro.Views
{
    // === NUEVO MODELO COMPARTIDO PARA ABONOS ===
    public class AbonoModel
    {
        public string OrderId { get; set; }
        public DateTime Date { get; set; }
        public string PatientName { get; set; }
        public string ProductInfo { get; set; }
        public decimal Amount { get; set; }
    }

    public class ExpenseModel
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public DateTime Date { get; set; }
        public string Description { get; set; }
        public decimal Amount { get; set; }
    }

    public class ReportRow
    {
        public string Fecha { get; set; }
        public string Detalle { get; set; }
        public string Tipo { get; set; }
        public decimal Ingreso { get; set; }
        public decimal Gasto { get; set; }
        public decimal Neto => Ingreso - Gasto;

        public string IngresoDisplay => Ingreso > 0 ? Ingreso.ToString("C2", CultureInfo.GetCultureInfo("en-US")) : "-";
        public string GastoDisplay => Gasto > 0 ? Gasto.ToString("C2", CultureInfo.GetCultureInfo("en-US")) : "-";
        public string NetoDisplay => Neto.ToString("C2", CultureInfo.GetCultureInfo("en-US"));

        public string ExpenseId { get; set; }
        public bool IsCustomExpense { get; set; }
        public Visibility ActionVisibility => IsCustomExpense ? Visibility.Visible : Visibility.Collapsed;
    }

    public sealed partial class FinancialReportPage : Page
    {
        private List<ReportRow> _currentReportData = new List<ReportRow>();
        private decimal _currentIngresos = 0;
        private decimal _currentGastos = 0;
        private decimal _currentUtilidad = 0;
        private bool _isUpdatingDates = false;

        public FinancialReportPage()
        {
            this.InitializeComponent();
            this.Loaded += FinancialReportPage_Loaded;
        }

        private void FinancialReportPage_Loaded(object sender, RoutedEventArgs e)
        {
            _isUpdatingDates = true;
            PickerFecha.Date = DateTimeOffset.Now;
            PickerFechaFin.Date = DateTimeOffset.Now;
            CmbPeriodo.SelectedIndex = 0; // Forzar "Diario"
            _isUpdatingDates = false;

            CalcularReporte();
        }

        protected override void OnNavigatedTo(Microsoft.UI.Xaml.Navigation.NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            if (PickerFecha.Date != null) CalcularReporte();
        }

        private string GetExpensesFilePath()
        {
            string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OpticaProData");
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
            return Path.Combine(folder, "custom_expenses.json");
        }

        private List<ExpenseModel> LoadCustomExpenses()
        {
            string path = GetExpensesFilePath();
            if (!File.Exists(path)) return new List<ExpenseModel>();

            try
            {
                string json = File.ReadAllText(path);
                return JsonSerializer.Deserialize<List<ExpenseModel>>(json) ?? new List<ExpenseModel>();
            }
            catch { return new List<ExpenseModel>(); }
        }

        // --- NUEVO MÉTODO PARA LEER EL REGISTRO DE ABONOS ---
        private List<AbonoModel> LoadAbonos()
        {
            string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OpticaProData", "abonos_pacientes.json");
            if (!File.Exists(path)) return new List<AbonoModel>();

            try
            {
                string json = File.ReadAllText(path);
                return JsonSerializer.Deserialize<List<AbonoModel>>(json) ?? new List<AbonoModel>();
            }
            catch { return new List<AbonoModel>(); }
        }

        private void SaveCustomExpense(ExpenseModel expense)
        {
            var list = LoadCustomExpenses();
            list.Add(expense);
            string json = JsonSerializer.Serialize(list, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(GetExpensesFilePath(), json);
        }

        private void CmbPeriodo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (CmbPeriodo == null || PickerFecha == null || PickerFechaFin == null) return;

            string tipoPeriodo = (CmbPeriodo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Personalizado";
            DateTime hoy = DateTime.Now.Date;

            _isUpdatingDates = true;

            switch (tipoPeriodo)
            {
                case "Diario":
                    PickerFecha.Date = hoy;
                    PickerFechaFin.Date = hoy;
                    break;
                case "Semanal":
                    int diff = hoy.DayOfWeek - DayOfWeek.Monday;
                    if (diff < 0) diff += 7;
                    PickerFecha.Date = hoy.AddDays(-diff);
                    PickerFechaFin.Date = PickerFecha.Date.Value.AddDays(6);
                    break;
                case "Mensual":
                    PickerFecha.Date = new DateTime(hoy.Year, hoy.Month, 1);
                    PickerFechaFin.Date = new DateTime(hoy.Year, hoy.Month, DateTime.DaysInMonth(hoy.Year, hoy.Month));
                    break;
                case "Anual":
                    PickerFecha.Date = new DateTime(hoy.Year, 1, 1);
                    PickerFechaFin.Date = new DateTime(hoy.Year, 12, 31);
                    break;
            }

            _isUpdatingDates = false;
            CalcularReporte();
        }

        private void PickerFecha_DateChanged(CalendarDatePicker sender, CalendarDatePickerDateChangedEventArgs args)
        {
            if (!_isUpdatingDates && CmbPeriodo != null)
            {
                _isUpdatingDates = true;
                CmbPeriodo.SelectedIndex = 4; // Índice de "Personalizado"
                _isUpdatingDates = false;
                CalcularReporte();
            }
        }

        private void Generate_Click(object sender, RoutedEventArgs e) => CalcularReporte();

        private async void AddExpense_Click(object sender, RoutedEventArgs e)
        {
            TextBox txtDescription = new TextBox { PlaceholderText = "Ej. Pago de luz, papeleria, internet...", Margin = new Thickness(0, 0, 0, 10) };
            TextBox txtAmount = new TextBox { PlaceholderText = "Ej. 25.50" };

            CalendarDatePicker datePicker = new CalendarDatePicker
            {
                Date = DateTimeOffset.Now,
                HorizontalAlignment = HorizontalAlignment.Stretch
            };

            StackPanel panel = new StackPanel();
            panel.Children.Add(new TextBlock { Text = "Fecha del gasto:", Margin = new Thickness(0, 0, 0, 5) });
            panel.Children.Add(datePicker);
            panel.Children.Add(new TextBlock { Text = "Descripcion del gasto:", Margin = new Thickness(0, 10, 0, 5) });
            panel.Children.Add(txtDescription);
            panel.Children.Add(new TextBlock { Text = "Monto ($):", Margin = new Thickness(0, 10, 0, 5) });
            panel.Children.Add(txtAmount);

            ContentDialog dialog = new ContentDialog
            {
                Title = "Registrar Gasto Vario",
                Content = panel,
                PrimaryButtonText = "Guardar Gasto",
                CloseButtonText = "Cancelar",
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = this.XamlRoot
            };

            var result = await dialog.ShowAsync();

            if (result == ContentDialogResult.Primary)
            {
                string amtText = txtAmount.Text.Replace(",", ".");

                if (string.IsNullOrWhiteSpace(txtDescription.Text) ||
                   !decimal.TryParse(amtText, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal amount) ||
                   datePicker.Date == null)
                {
                    ShowErrorDialog("Por favor ingresa una descripcion y un monto numerico valido.");
                    return;
                }

                var newExpense = new ExpenseModel
                {
                    Date = datePicker.Date.Value.DateTime.Date,
                    Description = txtDescription.Text.Trim(),
                    Amount = amount
                };

                SaveCustomExpense(newExpense);
                CalcularReporte();
            }
        }

        private async void EditExpense_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is ReportRow row)
            {
                var list = LoadCustomExpenses();
                var expense = list.FirstOrDefault(x => x.Id == row.ExpenseId);

                if (expense == null) return;

                TextBox txtDescription = new TextBox { Text = expense.Description, Margin = new Thickness(0, 0, 0, 10) };
                TextBox txtAmount = new TextBox { Text = expense.Amount.ToString(CultureInfo.InvariantCulture) };

                CalendarDatePicker datePicker = new CalendarDatePicker
                {
                    Date = expense.Date,
                    HorizontalAlignment = HorizontalAlignment.Stretch
                };

                StackPanel panel = new StackPanel();
                panel.Children.Add(new TextBlock { Text = "Fecha del gasto:", Margin = new Thickness(0, 0, 0, 5) });
                panel.Children.Add(datePicker);
                panel.Children.Add(new TextBlock { Text = "Descripción del gasto:", Margin = new Thickness(0, 10, 0, 5) });
                panel.Children.Add(txtDescription);
                panel.Children.Add(new TextBlock { Text = "Monto ($):", Margin = new Thickness(0, 10, 0, 5) });
                panel.Children.Add(txtAmount);

                ContentDialog dialog = new ContentDialog
                {
                    Title = "Editar Gasto Vario",
                    Content = panel,
                    PrimaryButtonText = "Actualizar Gasto",
                    CloseButtonText = "Cancelar",
                    DefaultButton = ContentDialogButton.Primary,
                    XamlRoot = this.XamlRoot
                };

                var result = await dialog.ShowAsync();

                if (result == ContentDialogResult.Primary)
                {
                    string amtText = txtAmount.Text.Replace(",", ".");
                    if (string.IsNullOrWhiteSpace(txtDescription.Text) ||
                       !decimal.TryParse(amtText, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal amount) ||
                       datePicker.Date == null)
                    {
                        ShowErrorDialog("Datos inválidos.");
                        return;
                    }

                    expense.Date = datePicker.Date.Value.DateTime.Date;
                    expense.Description = txtDescription.Text.Trim();
                    expense.Amount = amount;

                    string json = JsonSerializer.Serialize(list, new JsonSerializerOptions { WriteIndented = true });
                    File.WriteAllText(GetExpensesFilePath(), json);
                    CalcularReporte();
                }
            }
        }

        private async void DeleteExpense_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is ReportRow row)
            {
                ContentDialog deleteDialog = new ContentDialog
                {
                    Title = "Eliminar Gasto",
                    Content = $"¿Estás seguro de que deseas eliminar el gasto '{row.Detalle}' por {row.GastoDisplay}?\nEsta acción actualizará tu reporte.",
                    PrimaryButtonText = "Sí, eliminar",
                    CloseButtonText = "Cancelar",
                    DefaultButton = ContentDialogButton.Close,
                    XamlRoot = this.XamlRoot
                };

                var result = await deleteDialog.ShowAsync();

                if (result == ContentDialogResult.Primary)
                {
                    var list = LoadCustomExpenses();
                    var itemToRemove = list.FirstOrDefault(x => x.Id == row.ExpenseId);

                    if (itemToRemove != null)
                    {
                        list.Remove(itemToRemove);
                        string json = JsonSerializer.Serialize(list, new JsonSerializerOptions { WriteIndented = true });
                        File.WriteAllText(GetExpensesFilePath(), json);
                        CalcularReporte();
                    }
                }
            }
        }

        private async void PrintPdf_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                CalcularReporte();

                if (!_currentReportData.Any())
                {
                    ShowErrorDialog("No hay datos para generar el reporte.");
                    return;
                }

                if (App.m_window == null)
                {
                    ShowErrorDialog("Error Interno: No se detecto la ventana principal. Reinicia la aplicacion.");
                    return;
                }

                var savePicker = new FileSavePicker();
                savePicker.SuggestedStartLocation = PickerLocationId.DocumentsLibrary;
                savePicker.FileTypeChoices.Add("Documento PDF", new List<string>() { ".pdf" });
                savePicker.SuggestedFileName = $"Reporte_Financiero_{DateTime.Now:yyyyMMdd_HHmm}";

                IntPtr hwnd = WindowNative.GetWindowHandle(App.m_window);
                InitializeWithWindow.Initialize(savePicker, hwnd);

                var file = await savePicker.PickSaveFileAsync();

                if (file != null)
                {
                    var printService = new PrintService();
                    string periodoNombre = (CmbPeriodo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Reporte";
                    DateTime fechaReporte = PickerFecha.Date.Value.DateTime;

                    printService.GenerateFinancialReport(
                        file.Path,
                        periodoNombre,
                        fechaReporte,
                        _currentReportData,
                        _currentIngresos,
                        _currentGastos,
                        _currentUtilidad
                    );

                    ShowErrorDialog("Reporte guardado exitosamente.", "Exito");
                }
            }
            catch (Exception ex)
            {
                ShowErrorDialog($"Ocurrio un error al generar el PDF:\n{ex.Message}");
            }
        }

        private async void ShowErrorDialog(string message, string title = "Atencion")
        {
            if (this.XamlRoot != null)
            {
                ContentDialog dialog = new ContentDialog
                {
                    Title = title,
                    Content = message,
                    CloseButtonText = "Entendido",
                    XamlRoot = this.XamlRoot
                };
                await dialog.ShowAsync();
            }
        }

        private void CalcularReporte()
        {
            try
            {
                if (PickerFecha == null || PickerFechaFin == null) return;
                if (PickerFecha.Date == null || PickerFechaFin.Date == null) return;

                DateTime fechaInicio = PickerFecha.Date.Value.DateTime.Date;
                DateTime fechaFin = PickerFechaFin.Date.Value.DateTime.Date;

                if (fechaInicio > fechaFin)
                {
                    DateTime temp = fechaInicio;
                    fechaInicio = fechaFin;
                    fechaFin = temp;
                }

                var todosLosPedidos = PatientRepository.GetAllOrders() ?? new List<Order>();
                var todosLosAbonos = LoadAbonos(); // Carga de Abonos
                List<ReportRow> movimientos = new List<ReportRow>();

                // 1. CARGAMOS LOS MOVIMIENTOS POR PEDIDOS (ANTICIPOS ORIGINALES Y COSTOS)
                foreach (var orden in todosLosPedidos)
                {
                    if (DateTime.TryParseExact(orden.Date, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime fechaOrden))
                    {
                        bool incluirOrden = (fechaOrden.Date >= fechaInicio && fechaOrden.Date <= fechaFin);

                        string nombreCliente = !string.IsNullOrEmpty(orden.ClientName) ? orden.ClientName : "Cliente General";
                        string frameInfo = !string.IsNullOrEmpty(orden.FrameModel) && orden.FrameModel != "Armazón Propio del Cliente" ? orden.FrameModel : "Montura Propia";
                        string lensInfo = !string.IsNullOrEmpty(orden.LensType) ? orden.LensType : "Servicio Optico";
                        string labInfo = !string.IsNullOrEmpty(orden.Laboratory) ? orden.Laboratory : "Taller/Externo";
                        string metodoPago = !string.IsNullOrEmpty(orden.PaymentMethod) ? orden.PaymentMethod : "Efectivo";

                        // ==== MAGIA AQUI ====
                        // ===== CORRECCIÓN DE ERROR APLICADA AQUÍ (.ToString()) =====
                        decimal totalAbonosDeEstaOrden = todosLosAbonos.Where(a => a.OrderId == orden.Id.ToString()).Sum(a => a.Amount);
                        decimal depositoInicialReal = orden.Deposit - totalAbonosDeEstaOrden;

                        if (incluirOrden)
                        {
                            if (depositoInicialReal > 0)
                            {
                                string detalleIngreso = orden.PatientId == "0" ? $"{nombreCliente} (Compro: {frameInfo})" : $"{nombreCliente}";

                                movimientos.Add(new ReportRow
                                {
                                    Fecha = orden.Date,
                                    Detalle = detalleIngreso,
                                    Tipo = $"Anticipo / Ingreso ({metodoPago})",
                                    Ingreso = depositoInicialReal,
                                    Gasto = 0,
                                    IsCustomExpense = false
                                });
                            }

                            if (orden.LabCost > 0)
                            {
                                movimientos.Add(new ReportRow
                                {
                                    Fecha = orden.Date,
                                    Detalle = $"Lab: {labInfo} (Para: {nombreCliente})",
                                    Tipo = $"Trabajo: {lensInfo}",
                                    Ingreso = 0,
                                    Gasto = orden.LabCost,
                                    IsCustomExpense = false
                                });
                            }

                            if (orden.FrameCost > 0)
                            {
                                string tipoGastoFrame = orden.PatientId == "0" ? "Costo (Venta Rapida)" : $"Stock (Para: {nombreCliente})";
                                string detalleGastoFrame = orden.PatientId == "0" ? $"Costo de: {frameInfo}" : $"Armazon: {frameInfo}";

                                movimientos.Add(new ReportRow
                                {
                                    Fecha = orden.Date,
                                    Detalle = detalleGastoFrame,
                                    Tipo = tipoGastoFrame,
                                    Ingreso = 0,
                                    Gasto = orden.FrameCost,
                                    IsCustomExpense = false
                                });
                            }

                            if (orden.LensCost > 0)
                            {
                                movimientos.Add(new ReportRow
                                {
                                    Fecha = orden.Date,
                                    Detalle = $"Cristales: {lensInfo}",
                                    Tipo = $"Costo Base (Para: {nombreCliente})",
                                    Ingreso = 0,
                                    Gasto = orden.LensCost,
                                    IsCustomExpense = false
                                });
                            }
                        }
                    }
                }

                // 2. CARGAMOS LOS ABONOS (Mostrándolos exactamente en la fecha que se hicieron)
                foreach (var abono in todosLosAbonos)
                {
                    bool incluirAbono = (abono.Date.Date >= fechaInicio && abono.Date.Date <= fechaFin);

                    if (incluirAbono)
                    {
                        movimientos.Add(new ReportRow
                        {
                            Fecha = abono.Date.ToString("dd/MM/yyyy"),
                            Detalle = $"Abono {abono.PatientName} ({abono.ProductInfo})",
                            Tipo = "Ingreso (Abono a deuda)",
                            Ingreso = abono.Amount,
                            Gasto = 0,
                            IsCustomExpense = false
                        });
                    }
                }

                // 3. CARGAMOS LOS GASTOS MANUALES
                var gastosManuales = LoadCustomExpenses();
                foreach (var gasto in gastosManuales)
                {
                    bool incluirGasto = (gasto.Date.Date >= fechaInicio && gasto.Date.Date <= fechaFin);

                    if (incluirGasto)
                    {
                        movimientos.Add(new ReportRow
                        {
                            Fecha = gasto.Date.ToString("dd/MM/yyyy"),
                            Detalle = gasto.Description,
                            Tipo = "Gastos Varios",
                            Ingreso = 0,
                            Gasto = gasto.Amount,
                            ExpenseId = gasto.Id,
                            IsCustomExpense = true
                        });
                    }
                }

                // ORDENAR Y CALCULAR TOTALES
                _currentReportData = movimientos.OrderByDescending(x => DateTime.ParseExact(x.Fecha, "dd/MM/yyyy", CultureInfo.InvariantCulture)).ToList();

                _currentIngresos = _currentReportData.Sum(x => x.Ingreso);
                _currentGastos = _currentReportData.Sum(x => x.Gasto);
                _currentUtilidad = _currentIngresos - _currentGastos;

                ReportList.ItemsSource = _currentReportData;

                var usCulture = CultureInfo.GetCultureInfo("en-US");
                TxtIngresos.Text = _currentIngresos.ToString("C2", usCulture);
                TxtGastos.Text = _currentGastos.ToString("C2", usCulture);
                TxtUtilidad.Text = _currentUtilidad.ToString("C2", usCulture);

                if (_currentUtilidad >= 0)
                    TxtUtilidad.Foreground = new SolidColorBrush(Microsoft.UI.Colors.DodgerBlue);
                else
                    TxtUtilidad.Foreground = new SolidColorBrush(Microsoft.UI.Colors.OrangeRed);

                EmptyReportState.Visibility = _currentReportData.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error al calcular reporte: {ex.Message}");
            }
        }
    }
}