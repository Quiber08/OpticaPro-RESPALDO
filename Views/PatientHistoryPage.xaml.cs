using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;
using OpticaPro.Models;
using OpticaPro.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;

namespace OpticaPro.Views
{
    public sealed partial class PatientHistoryPage : Page, INotifyPropertyChanged
    {
        private Patient _currentPatient;

        // Listas originales sin filtrar
        private List<Appointment> _allAppointments;
        private List<ClinicalExam> _allExams;
        private List<Order> _allOrders;

        // Listas filtradas para mostrar en la UI
        private ObservableCollection<Appointment> _filteredAppointments = new ObservableCollection<Appointment>();
        private ObservableCollection<ClinicalExam> _filteredExams = new ObservableCollection<ClinicalExam>();
        private ObservableCollection<Order> _filteredOrders = new ObservableCollection<Order>();

        public event PropertyChangedEventHandler PropertyChanged;

        public Patient CurrentPatient
        {
            get => _currentPatient;
            set { _currentPatient = value; OnPropertyChanged(); }
        }

        public ObservableCollection<Appointment> FilteredAppointments
        {
            get => _filteredAppointments;
            set { _filteredAppointments = value; OnPropertyChanged(); }
        }

        public ObservableCollection<ClinicalExam> FilteredExams
        {
            get => _filteredExams;
            set { _filteredExams = value; OnPropertyChanged(); }
        }

        public ObservableCollection<Order> FilteredOrders
        {
            get => _filteredOrders;
            set { _filteredOrders = value; OnPropertyChanged(); }
        }

        public PatientHistoryPage()
        {
            this.InitializeComponent();
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);

            if (e.Parameter is Patient patient)
            {
                CurrentPatient = patient;

                RefreshAppointmentsList();
                RefreshExamsList();
                RefreshOrdersList();
            }
        }

        // --- MÉTODOS DE ACTUALIZACIÓN DE DATOS CORREGIDOS ---

        private void RefreshAppointmentsList()
        {
            try
            {
                if (CurrentPatient != null)
                {
                    _allAppointments = AppointmentRepository.GetByPatient(CurrentPatient.Id) ?? new List<Appointment>();
                    FilterAppointments();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error citas: {ex.Message}");
            }
        }

        private void RefreshExamsList()
        {
            if (CurrentPatient != null)
            {
                _allExams = PatientRepository.GetExamsByPatientId(CurrentPatient.Id);

                // Si la BD no trae nada, rescatamos lo que el paciente ya traía en memoria
                if ((_allExams == null || _allExams.Count == 0) && CurrentPatient.ExamHistory != null)
                {
                    _allExams = new List<ClinicalExam>(CurrentPatient.ExamHistory);
                }
                else if (_allExams == null)
                {
                    _allExams = new List<ClinicalExam>();
                }

                CurrentPatient.ExamHistory = _allExams;
                FilterExams();
            }
        }

        private void RefreshOrdersList()
        {
            if (CurrentPatient != null)
            {
                _allOrders = PatientRepository.GetOrdersByPatientId(CurrentPatient.Id);

                // CORRECCIÓN: Si la BD no trae pedidos, rescatamos las ventas que el paciente ya tenía cargadas
                if ((_allOrders == null || _allOrders.Count == 0) && CurrentPatient.OrderHistory != null)
                {
                    _allOrders = new List<Order>(CurrentPatient.OrderHistory);
                }
                else if (_allOrders == null)
                {
                    _allOrders = new List<Order>();
                }

                CurrentPatient.OrderHistory = _allOrders;
                FilterOrders();
            }
        }

        // --- LÓGICA DE FILTRADO ---

        private void SearchAppointmentsBox_TextChanged(object sender, TextChangedEventArgs e) => FilterAppointments();

        private void FilterAppointments()
        {
            if (_allAppointments == null) return;
            string query = SearchAppointmentsBox.Text?.ToLower() ?? "";
            var filtered = string.IsNullOrWhiteSpace(query)
                ? _allAppointments
                : _allAppointments.Where(a =>
                    (a.Date?.ToLower().Contains(query) ?? false) ||
                    (a.Reason?.ToLower().Contains(query) ?? false) ||
                    (a.Status?.ToLower().Contains(query) ?? false));

            FilteredAppointments = new ObservableCollection<Appointment>(filtered);
        }

        private void SearchExamsBox_TextChanged(object sender, TextChangedEventArgs e) => FilterExams();

        private void FilterExams()
        {
            if (_allExams == null) return;
            string query = SearchExamsBox.Text?.ToLower() ?? "";
            var filtered = string.IsNullOrWhiteSpace(query)
                ? _allExams
                : _allExams.Where(e =>
                    (e.Date?.ToLower().Contains(query) ?? false) ||
                    (e.DiagnosticoResumen?.ToLower().Contains(query) ?? false));

            FilteredExams = new ObservableCollection<ClinicalExam>(filtered);
        }

        private void SearchOrdersBox_TextChanged(object sender, TextChangedEventArgs e) => FilterOrders();

        private void FilterOrders()
        {
            if (_allOrders == null) return;
            string query = SearchOrdersBox.Text?.ToLower() ?? "";
            var filtered = string.IsNullOrWhiteSpace(query)
                ? _allOrders
                : _allOrders.Where(o =>
                    (o.FrameModel?.ToLower().Contains(query) ?? false) ||
                    (o.LensType?.ToLower().Contains(query) ?? false) ||
                    (o.Date?.ToLower().Contains(query) ?? false) ||
                    (o.Status?.ToLower().Contains(query) ?? false));

            FilteredOrders = new ObservableCollection<Order>(filtered);
        }

        // --- EVENTOS DE ELIMINACIÓN ---

        private async void DeleteAppointment_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.Tag is Appointment appointment)
            {
                ContentDialog dialog = new ContentDialog
                {
                    Title = "Confirmar Eliminación",
                    Content = $"¿Está seguro que desea eliminar la cita del {appointment.Date}?",
                    PrimaryButtonText = "Eliminar",
                    CloseButtonText = "Cancelar",
                    XamlRoot = this.XamlRoot,
                    DefaultButton = ContentDialogButton.Close
                };

                if (await dialog.ShowAsync() == ContentDialogResult.Primary)
                {
                    AppointmentRepository.DeleteAppointment(appointment);
                    RefreshAppointmentsList();
                }
            }
        }

        private async void DeleteExam_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.Tag is ClinicalExam exam)
            {
                ContentDialog dialog = new ContentDialog
                {
                    Title = "Confirmar Eliminación",
                    Content = $"¿Está seguro que desea eliminar el examen clínico del {exam.Date}?",
                    PrimaryButtonText = "Eliminar",
                    CloseButtonText = "Cancelar",
                    XamlRoot = this.XamlRoot,
                    DefaultButton = ContentDialogButton.Close
                };

                if (await dialog.ShowAsync() == ContentDialogResult.Primary)
                {
                    PatientRepository.DeleteClinicalExam(exam);
                    RefreshExamsList();
                }
            }
        }

        private async void DeleteOrder_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.Tag is Order order)
            {
                ContentDialog dialog = new ContentDialog
                {
                    Title = "Confirmar Eliminación",
                    Content = $"¿Está seguro que desea eliminar el pedido del modelo {order.FrameModel}?",
                    PrimaryButtonText = "Eliminar",
                    CloseButtonText = "Cancelar",
                    XamlRoot = this.XamlRoot,
                    DefaultButton = ContentDialogButton.Close
                };

                if (await dialog.ShowAsync() == ContentDialogResult.Primary)
                {
                    PatientRepository.DeleteOrder(order);
                    RefreshOrdersList();
                }
            }
        }

        // --- EVENTOS DE INTERFAZ ---

        private void NewAppointment_Click(object sender, RoutedEventArgs e)
        {
            var win = new AddAppointmentWindow(CurrentPatient);
            win.Activate();
            win.Closed += (s, args) => this.DispatcherQueue.TryEnqueue(RefreshAppointmentsList);
        }

        private void NewExam_Click(object sender, RoutedEventArgs e)
        {
            var win = new ClinicalExamPage(CurrentPatient);
            win.Activate();
            win.Closed += (s, args) => this.DispatcherQueue.TryEnqueue(RefreshExamsList);
        }

        private void EditExam_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.Tag is ClinicalExam exam)
            {
                var win = new ClinicalExamPage(CurrentPatient, exam);
                win.Activate();
                win.Closed += (s, args) => this.DispatcherQueue.TryEnqueue(RefreshExamsList);
            }
        }

        private void NewOrder_Click(object sender, RoutedEventArgs e)
        {
            var win = new CreateOrderWindow(CurrentPatient);
            win.Activate();
            win.Closed += (s, args) => this.DispatcherQueue.TryEnqueue(RefreshOrdersList);
        }

        private async void ViewPayments_Click(object sender, RoutedEventArgs e)
        {
            decimal deuda = 0;
            if (_allOrders != null)
            {
                foreach (var o in _allOrders)
                    if (o.Balance > 0) deuda += o.Balance;
            }

            ContentDialog d = new ContentDialog
            {
                Title = "Estado de Cuenta",
                Content = $"Total a Pagar: {deuda:C2}",
                CloseButtonText = "OK",
                XamlRoot = this.XamlRoot
            };
            await d.ShowAsync();
        }

        private void Edit_Click(object sender, RoutedEventArgs e) => Frame.Navigate(typeof(AddPatientPage), CurrentPatient);

        private void Back_Click(object sender, RoutedEventArgs e) { if (Frame.CanGoBack) Frame.GoBack(); }

        private void OnEscapeInvoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
        {
            Back_Click(null, null);
            args.Handled = true;
        }

        public Visibility ShowIfEmpty(int count) => count == 0 ? Visibility.Visible : Visibility.Collapsed;

        private void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}