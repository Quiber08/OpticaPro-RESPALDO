using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using OpticaPro.Models;
using OpticaPro.Services;

namespace OpticaPro.Views
{
    public sealed partial class DashboardPage : Page
    {
        private DispatcherTimer _liveTimer;

        public DashboardPage()
        {
            this.InitializeComponent();

            // --- SEGURIDAD DE INTERFAZ ---
            // Si el usuario es Optometrista, puedes ocultar secciones aquí si lo necesitas en el futuro
            // if (SecurityService.CurrentUserRole == "Optometrista") { ... }

            InitializeDashboard();
        }

        private async void InitializeDashboard()
        {
            SetupLiveClock();
            SetGreeting();

            // Cargar datos reales de SQLite
            await LoadDashboardDataAsync();
        }

        #region Reloj en Vivo WinUI 3
        private void SetupLiveClock()
        {
            UpdateDateTime();

            _liveTimer = new DispatcherTimer();
            _liveTimer.Interval = TimeSpan.FromSeconds(1);
            _liveTimer.Tick += (s, e) => UpdateDateTime();
            _liveTimer.Start();
        }

        private void UpdateDateTime()
        {
            txtLiveTime.Text = DateTime.Now.ToString("hh:mm tt");
            txtLiveDate.Text = DateTime.Now.ToString("dddd, dd 'de' MMMM yyyy", new CultureInfo("es-ES"));
        }

        private void SetGreeting()
        {
            int hour = DateTime.Now.Hour;
            string greeting = "Buenas noches";

            if (hour >= 5 && hour < 12) greeting = "Buenos d\u00EDas";
            else if (hour >= 12 && hour < 19) greeting = "Buenas tardes";

            txtGreeting.Text = $"\u00A1{greeting}, Especialista!";
        }
        #endregion

        #region Carga de Datos REAL desde SQLite
        private async Task LoadDashboardDataAsync()
        {
            try
            {
                // Pequeña pausa asíncrona para permitir que la animación de la página cargue fluida
                await Task.Delay(100);

                // =======================================================
                // 1. OBTENER DATOS REALES DE TUS REPOSITORIOS
                // =======================================================
                var allPatients = PatientRepository.GetAllPatients() ?? new List<Patient>();
                var allOrders = PatientRepository.GetAllOrders() ?? new List<Order>();
                var allAppointments = AppointmentRepository.GetAllAppointments() ?? new List<Appointment>();
                var allProducts = InventoryRepository.GetAllProducts() ?? new List<Product>();

                // Textos de respaldo y Fecha real de hoy
                string todayStr = DateTime.Now.ToString("dd/MM/yyyy");
                string todayAlt = DateTime.Now.ToString("yyyy-MM-dd");
                DateTime todayDate = DateTime.Today;

                // =======================================================
                // 2. ACTUALIZAR TARJETAS SUPERIORES (KPIs)
                // =======================================================

                // Pacientes Totales
                lblTotalPatients.Text = allPatients.Count.ToString();

                if (lblNewPatientsWeek != null)
                {
                    lblNewPatientsWeek.Text = "Registrados en el sistema";
                }

                // Citas de Hoy (CORRECCIÓN DE LECTURA DE FECHAS)
                var citasHoy = allAppointments.Where(a =>
                {
                    if (string.IsNullOrWhiteSpace(a.Date)) return false;

                    // 1. Intentamos convertir el texto de la base de datos a una fecha real
                    if (DateTime.TryParse(a.Date, out DateTime parsedDate))
                    {
                        // Comparamos únicamente el día, mes y año (ignorando horas)
                        return parsedDate.Date == todayDate;
                    }

                    // 2. Respaldo: si por alguna razón falla la conversión, buscamos si el texto contiene la fecha de hoy
                    return a.Date.Contains(todayStr) || a.Date.Contains(todayAlt);

                }).ToList();

                lblTodayAppointments.Text = citasHoy.Count.ToString();

                if (lblPendingAppointments != null)
                {
                    lblPendingAppointments.Text = $"{citasHoy.Count} pendientes de atenci\u00F3n";
                }

                // Órdenes Pendientes (Las que no están 'Entregado' según tu lógica original)
                int pendingOrders = allOrders.Count(o => o.Status != "Entregado");
                lblPendingOrders.Text = pendingOrders.ToString();

                // Alerta de Inventario (Productos con stock menor o igual a 5)
                int lowStock = allProducts.Count(p => p.Stock <= 5);
                lblLowStock.Text = lowStock.ToString();

                // =======================================================
                // 3. CARGAR LISTA DE AGENDA (CITAS DE HOY)
                // =======================================================
                if (citasHoy.Any())
                {
                    var displayAppointments = citasHoy.Select(a => new
                    {
                        Id = a.Id,
                        TimeFormated = string.IsNullOrEmpty(a.Time) ? "Sin hora" : a.Time,
                        PatientName = string.IsNullOrEmpty(a.PatientName) ? "Paciente Cita" : a.PatientName,

                        // Usamos a.Reason en lugar de a.Notes
                        Reason = string.IsNullOrEmpty(a.Reason) ? "Control general" : a.Reason
                    }).ToList();

                    lvUpcomingAppointments.ItemsSource = displayAppointments;
                    lvUpcomingAppointments.Visibility = Visibility.Visible;
                    pnlNoAppointments.Visibility = Visibility.Collapsed;
                }
                else
                {
                    lvUpcomingAppointments.Visibility = Visibility.Collapsed;
                    pnlNoAppointments.Visibility = Visibility.Visible;
                }

                // =======================================================
                // 4. CARGAR ÓRDENES RECIENTES (Últimas 5)
                // =======================================================
                var recentOrders = allOrders.OrderByDescending(o => o.Id).Take(5).ToList();

                var displayOrders = recentOrders.Select(o =>
                {
                    // Buscamos el nombre del paciente cruzando el ID con la lista de pacientes
                    var pacienteRelacionado = allPatients.FirstOrDefault(p => p.Id == o.PatientId);
                    string nombrePaciente = pacienteRelacionado != null ? pacienteRelacionado.FullName : "Paciente Desconocido";

                    return new
                    {
                        OrderId = $"ORD-{o.Id:D3}", // Formatea el ID como ORD-001
                        PatientName = nombrePaciente,
                        Status = string.IsNullOrEmpty(o.Status) ? "Pendiente" : o.Status,
                        // Formato de moneda usando la configuración de US
                        TotalAmount = o.Deposit.ToString("C2", CultureInfo.GetCultureInfo("en-US"))
                    };
                }).ToList();

                lvRecentOrders.ItemsSource = displayOrders;
            }
            catch (Exception ex)
            {
                ShowErrorDialog($"Ocurri\u00F3 un error al cargar la base de datos: {ex.Message}");
            }
        }

        private async void ShowErrorDialog(string message)
        {
            var dialog = new ContentDialog
            {
                Title = "Aviso del Sistema",
                Content = message,
                CloseButtonText = "Entendido",
                XamlRoot = this.XamlRoot
            };
            await dialog.ShowAsync();
        }
        #endregion

        #region Eventos de Botones de Navegación

        private void BtnNewPatient_Click(object sender, RoutedEventArgs e)
        {
            this.Frame.Navigate(typeof(AddPatientPage));
        }

        private void BtnNewAppointment_Click(object sender, RoutedEventArgs e)
        {
            this.Frame.Navigate(typeof(AppointmentsPage));
        }

        private void BtnNewOrder_Click(object sender, RoutedEventArgs e)
        {
            this.Frame.Navigate(typeof(OrdersPage));
        }

        private void BtnOpenInventory_Click(object sender, RoutedEventArgs e)
        {
            this.Frame.Navigate(typeof(InventoryPage));
        }

        private void BtnViewAllOrders_Click(object sender, RoutedEventArgs e)
        {
            this.Frame.Navigate(typeof(OrdersPage));
        }

        private void BtnAttendPatient_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag != null)
            {
                // Obtenemos el ID de la cita
                string appointmentId = btn.Tag.ToString();

                // Si deseas navegar al examen clínico al hacer clic en "Atender", descomenta esta línea:
                // this.Frame.Navigate(typeof(ClinicalExamPage), appointmentId);
            }
        }
        #endregion
    }
}