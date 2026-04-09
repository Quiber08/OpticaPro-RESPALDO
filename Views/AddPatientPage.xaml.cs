using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using OpticaPro.Models;
using OpticaPro.Services;
using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace OpticaPro.Views
{
    public sealed partial class AddPatientPage : Page
    {
        private Patient _existingPatient;
        private bool _isEditingMode = false;

        public AddPatientPage()
        {
            this.InitializeComponent();
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);

            if (e.Parameter is Patient patientToEdit)
            {
                // MODO EDICIÓN
                _existingPatient = patientToEdit;
                _isEditingMode = true;

                LoadPatientData();

                PageTitle.Text = "Editar Paciente";
                PageSubtitle.Text = $"Modificando expediente de {_existingPatient.FullName}";
                BtnSave.Content = "Guardar Cambios";
            }
            else
            {
                // MODO CREACIÓN
                _isEditingMode = false;
                _existingPatient = null;

                PageTitle.Text = "Registrar Nuevo Paciente";
                PageSubtitle.Text = "Complete la información clínica y personal requerida.";
                BtnSave.Content = "Guardar Paciente";

                // Limpiamos el formulario y cerramos el InfoBar para evitar 
                // que salgan datos o mensajes del paciente anterior.
                ClearForm();
            }
        }

        // --- MÉTODO NUEVO PARA LIMPIAR EL FORMULARIO ---
        private void ClearForm()
        {
            TxtFullName.Text = string.Empty;
            TxtDni.Text = string.Empty;
            TxtPhone.Text = string.Empty;
            TxtEmail.Text = string.Empty;
            TxtAddress.Text = string.Empty;
            TxtOccupation.Text = string.Empty;
            TxtCity.Text = string.Empty;

            // double.NaN limpia el NumberBox en WinUI 3 para que muestre el PlaceholderText
            NumAge.Value = double.NaN;

            DpDateOfBirth.Date = null;

            // Cerramos el InfoBar para que no muestre el mensaje de éxito del registro anterior
            FormInfoBar.IsOpen = false;
        }

        private void LoadPatientData()
        {
            if (_existingPatient == null) return;

            TxtFullName.Text = _existingPatient.FullName ?? "";
            TxtDni.Text = _existingPatient.Dni ?? "";
            TxtPhone.Text = _existingPatient.Phone ?? "";
            TxtEmail.Text = _existingPatient.Email ?? "";
            TxtAddress.Text = _existingPatient.Address ?? "";
            TxtOccupation.Text = _existingPatient.Occupation ?? "";
            TxtCity.Text = _existingPatient.City ?? "";
            NumAge.Value = _existingPatient.Age;

            // Cargar la Fecha de Nacimiento
            if (!string.IsNullOrEmpty(_existingPatient.DateOfBirth) && DateTime.TryParse(_existingPatient.DateOfBirth, out DateTime dob))
            {
                DpDateOfBirth.Date = new DateTimeOffset(dob);
            }
        }

        // --- EVENTO PARA CALCULAR LA EDAD AUTOMÁTICAMENTE ---
        private void DpDateOfBirth_DateChanged(CalendarDatePicker sender, CalendarDatePickerDateChangedEventArgs args)
        {
            if (args.NewDate.HasValue)
            {
                var birthDate = args.NewDate.Value.Date;
                var today = DateTime.Today;

                // Calcula la diferencia de años
                var age = today.Year - birthDate.Year;

                // Resta 1 si el cumpleaños de este año aún no ha ocurrido
                if (birthDate.Date > today.AddYears(-age))
                {
                    age--;
                }

                // Asegura que no ponga edades negativas si eligen una fecha futura
                NumAge.Value = age >= 0 ? age : 0;
            }
        }

        // --- LÓGICA DE RESTRICCIÓN (SOLO NÚMEROS) ---
        private void TxtNumeric_BeforeTextChanging(TextBox sender, TextBoxBeforeTextChangingEventArgs args)
        {
            if (!string.IsNullOrEmpty(args.NewText) && !args.NewText.All(char.IsDigit))
            {
                args.Cancel = true;
            }
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            FormInfoBar.IsOpen = false;

            if (!ValidateForm())
            {
                return;
            }

            try
            {
                SavePatientToDatabase();
            }
            catch (Exception ex)
            {
                ShowError($"Error crítico al guardar: {ex.Message}");
            }
        }

        private bool ValidateForm()
        {
            if (string.IsNullOrWhiteSpace(TxtFullName.Text))
            {
                ShowError("El nombre del paciente es obligatorio.");
                TxtFullName.Focus(FocusState.Programmatic);
                return false;
            }

            if (TxtFullName.Text.Trim().Length < 3)
            {
                ShowError("El nombre es demasiado corto. Ingrese nombre y apellido.");
                TxtFullName.Focus(FocusState.Programmatic);
                return false;
            }

            // Validamos contra nulos/vacíos
            if (string.IsNullOrWhiteSpace(TxtDni.Text))
            {
                ShowError("La Cédula o DNI es obligatoria.");
                TxtDni.Focus(FocusState.Programmatic);
                return false;
            }

            if (TxtDni.Text.Trim().Length != 10)
            {
                ShowError("La Cédula debe tener exactamente 10 dígitos.");
                TxtDni.Focus(FocusState.Programmatic);
                return false;
            }

            if (string.IsNullOrWhiteSpace(TxtPhone.Text))
            {
                ShowError("El teléfono es obligatorio.");
                TxtPhone.Focus(FocusState.Programmatic);
                return false;
            }

            if (TxtPhone.Text.Trim().Length != 10)
            {
                ShowError("El teléfono debe tener 10 dígitos.");
                TxtPhone.Focus(FocusState.Programmatic);
                return false;
            }

            if (!string.IsNullOrWhiteSpace(TxtEmail.Text))
            {
                string emailPattern = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";
                if (!Regex.IsMatch(TxtEmail.Text, emailPattern))
                {
                    ShowError("El formato del correo electrónico no es válido.");
                    TxtEmail.Focus(FocusState.Programmatic);
                    return false;
                }
            }

            return true;
        }

        private void SavePatientToDatabase()
        {
            string fullName = TxtFullName.Text.Trim();
            string dni = TxtDni.Text.Trim();
            string phone = TxtPhone.Text.Trim();
            string email = TxtEmail.Text.Trim();
            string address = TxtAddress.Text.Trim();
            string occupation = TxtOccupation.Text.Trim();
            string city = TxtCity.Text.Trim();

            // === PREVENCIÓN DEL CRASH DE EDAD ===
            int ageInt = double.IsNaN(NumAge.Value) ? 0 : (int)NumAge.Value;

            // === GUARDAR FECHA DE NACIMIENTO ===
            string dob = DpDateOfBirth.Date.HasValue ? DpDateOfBirth.Date.Value.ToString("dd/MM/yyyy") : "";

            if (_isEditingMode && _existingPatient != null)
            {
                // --- ACTUALIZAR EXISTENTE ---
                _existingPatient.FullName = fullName;
                _existingPatient.Dni = dni;
                _existingPatient.Phone = phone;
                _existingPatient.Email = email;
                _existingPatient.Address = address;
                _existingPatient.Occupation = occupation;
                _existingPatient.City = city;
                _existingPatient.Age = ageInt;
                _existingPatient.DateOfBirth = dob;

                PatientRepository.UpdatePatient(_existingPatient);

                ShowSuccess("Paciente actualizado correctamente.", _existingPatient);
            }
            else
            {
                // --- CREAR NUEVO ---
                var newPatient = new Patient
                {
                    Id = Guid.NewGuid().ToString(),
                    FullName = fullName,
                    Dni = dni,
                    Phone = phone,
                    Email = email,
                    Address = address,
                    Occupation = occupation,
                    City = city,
                    Age = ageInt,
                    DateOfBirth = dob
                };

                PatientRepository.AddPatient(newPatient);

                ShowSuccess("Paciente registrado exitosamente.", newPatient);
            }
        }

        private void ShowError(string message)
        {
            FormInfoBar.Title = "Atención";
            FormInfoBar.Message = message;
            FormInfoBar.Severity = InfoBarSeverity.Error;
            FormInfoBar.IsOpen = true;
        }

        private async void ShowSuccess(string message, Patient savedPatient)
        {
            FormInfoBar.Title = "Éxito";
            FormInfoBar.Message = message;
            FormInfoBar.Severity = InfoBarSeverity.Success;
            FormInfoBar.IsOpen = true;

            await Task.Delay(1500);

            // 1. Navegamos DIRECTAMENTE a la ficha del paciente
            Frame.Navigate(typeof(PatientHistoryPage), savedPatient);

            // 2. Truco de UX: Borramos esta página (el formulario de registro) del historial de navegación.
            var backStack = Frame.BackStack;
            if (backStack.Count > 0)
            {
                backStack.RemoveAt(backStack.Count - 1);
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            GoBack();
        }

        private void GoBack()
        {
            if (Frame.CanGoBack)
            {
                Frame.GoBack();
            }
        }
    }
}