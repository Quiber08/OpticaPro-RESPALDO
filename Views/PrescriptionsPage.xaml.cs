using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.IO;
using OpticaPro.Models;
using OpticaPro.Services;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;

namespace OpticaPro.Views
{
    public sealed partial class PrescriptionsPage : Page
    {
        private List<Patient> _allPatients = new List<Patient>();
        private ContentDialog _activeDialog;
        private static bool _isTransferWatchdogStarted = false;

        public PrescriptionsPage()
        {
            this.InitializeComponent();
        }

        // ====================================================================
        // INICIO DE LA PÁGINA Y AUTO-SINCRONIZACIÓN
        // ====================================================================
        protected async override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);

            try
            {
                string currentBranch = GetSetting("MyBranch");
                string currentLicense = GetSetting("MyLicense");

                if (!string.IsNullOrEmpty(currentBranch))
                {
                    TxtCurrentBranch.Text = $"Sucursal Actual: {currentBranch}";

                    if (!_isTransferWatchdogStarted && !string.IsNullOrEmpty(currentLicense))
                    {
                        _ = TransferService.StartTransferWatchdog(currentLicense, currentBranch, OnNewPrescriptionReceived);
                        _isTransferWatchdogStarted = true;
                    }
                }

                LoadPatients();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error al abrir la página: {ex.Message}");
            }
        }

        // ====================================================================
        // LÓGICA DE LA VENTANA DE 3 BOTONES (REUTILIZABLE)
        // ====================================================================
        private async Task ProcessTransferDialogAsync(PrescriptionTransferModel newTransfer)
        {
            string rxInfo = $"Paciente: {newTransfer.PatientName}\n" +
                            $"DNI: {newTransfer.PatientDni}\n" +
                            $"Teléfono: {newTransfer.PatPhone}\n\n" +
                            $"📍 OD: Esf {newTransfer.ExamSphereOd} | Cil {newTransfer.ExamCylOd} | Eje {newTransfer.ExamAxisOd}\n" +
                            $"📍 OI: Esf {newTransfer.ExamSphereOi} | Cil {newTransfer.ExamCylOi} | Eje {newTransfer.ExamAxisOi}\n\n" +
                            $"Motivo: {newTransfer.ExamMotivoConsulta}\n" +
                            $"Obs: {newTransfer.ExamObservaciones}\n\n" +
                            $"¿Qué deseas hacer con esta receta?";

            var dialog = new ContentDialog
            {
                Title = $"📩 Receta Entrante de '{newTransfer.FromBranch}'",
                Content = rxInfo,
                PrimaryButtonText = "Ver PDF",
                SecondaryButtonText = "Guardar",
                CloseButtonText = "Cerrar",
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = this.Content.XamlRoot
            };

            var result = await dialog.ShowAsync();

            if (result == ContentDialogResult.Primary)
            {
                // OPCIÓN 1: VER PDF (Se guarda y abre el Preview)
                ShowLoadingDialog("Generando vista previa...");
                var processResult = await TransferService.ProcessSingleTransferAsync(newTransfer);
                HideLoadingDialog();

                if (processResult.IsSuccess && !string.IsNullOrEmpty(processResult.PatientId))
                {
                    LoadPatients();
                    var patientToShow = _allPatients.FirstOrDefault(p => p.Id == processResult.PatientId);

                    if (patientToShow != null)
                    {
                        var historyWindow = new HistoryPreviewWindow(patientToShow);
                        historyWindow.Activate();
                    }
                }
            }
            else if (result == ContentDialogResult.Secondary)
            {
                // OPCIÓN 2: GUARDAR (Se guarda silenciosamente)
                ShowLoadingDialog("Guardando receta...");
                var processResult = await TransferService.ProcessSingleTransferAsync(newTransfer);
                HideLoadingDialog();

                if (processResult.IsSuccess)
                {
                    LoadPatients();
                    ShowMessageDialog("Éxito", $"La receta de {newTransfer.PatientName} ha sido guardada independientemente.");
                }
                else
                {
                    ShowMessageDialog("Error", "Hubo un problema interno al intentar guardar la receta.");
                }
            }
            // OPCIÓN 3: CERRAR (No hace nada)
        }

        private void OnNewPrescriptionReceived(PrescriptionTransferModel newTransfer)
        {
            DispatcherQueue.TryEnqueue(async () =>
            {
                await ProcessTransferDialogAsync(newTransfer);
            });
        }

        // ====================================================================
        // CARGA DE LISTAS Y BÚSQUEDA
        // ====================================================================
        private void LoadPatients()
        {
            try
            {
                _allPatients.Clear();
                var patients = PatientRepository.GetAllPatients();

                if (patients != null)
                {
                    _allPatients = patients.OrderByDescending(p => p.Id).ToList();
                }

                UpdateList(_allPatients);
            }
            catch (Exception ex)
            {
                ShowMessageDialog("Error", $"No se pudieron cargar los pacientes: {ex.Message}");
            }
        }

        private void UpdateList(List<Patient> list)
        {
            if (PrescriptionsList == null)
            {
                return;
            }

            PrescriptionsList.ItemsSource = list;

            if (EmptyState != null)
            {
                EmptyState.Visibility = (list == null || list.Count == 0) ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private void SearchBox_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
        {
            if (_allPatients == null)
            {
                return;
            }

            var query = sender.Text.ToLower().Trim();

            if (string.IsNullOrEmpty(query))
            {
                UpdateList(_allPatients);
            }
            else
            {
                var filtered = _allPatients.Where(p =>
                    (p.FullName != null && p.FullName.ToLower().Contains(query)) ||
                    (p.Dni != null && p.Dni.ToLower().Contains(query))
                ).ToList();

                UpdateList(filtered);
            }
        }

        private void OpenReport_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is Patient selectedPatient)
            {
                var historyWindow = new HistoryPreviewWindow(selectedPatient);
                historyWindow.Activate();
            }
        }

        // ====================================================================
        // SISTEMA SEGURO DE GUARDADO LOCAL
        // ====================================================================
        private string GetSetting(string key)
        {
            try
            {
                string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), $"OpticaPro_{key}.txt");

                if (File.Exists(path))
                {
                    return File.ReadAllText(path);
                }

                return "";
            }
            catch
            {
                return "";
            }
        }

        private void SaveSetting(string key, string value)
        {
            try
            {
                string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), $"OpticaPro_{key}.txt");
                File.WriteAllText(path, value);
            }
            catch
            {
            }
        }

        // ====================================================================
        // CONFIGURACIÓN DE SUCURSAL LOCAL Y EN LA NUBE
        // ====================================================================
        private async void BtnConfigureBranch_Click(object sender, RoutedEventArgs e)
        {
            string currentLicense = GetSetting("MyLicense");
            string currentBranch = GetSetting("MyBranch");

            var tbLicense = new TextBox
            {
                Header = "Clave de Licencia",
                Text = currentLicense,
                Margin = new Thickness(0, 0, 0, 15),
                PlaceholderText = "Ej: LIC-OPTICA-2026"
            };

            var tbBranch = new TextBox
            {
                Header = "Nombre de ESTA Sucursal",
                Text = currentBranch,
                PlaceholderText = "Ej: Matriz, Sucursal Sur, etc."
            };

            var stackPanel = new StackPanel();
            stackPanel.Children.Add(tbLicense);
            stackPanel.Children.Add(tbBranch);

            if (this.Content?.XamlRoot == null)
            {
                return;
            }

            var dialog = new ContentDialog
            {
                Title = "Configurar Sucursal",
                Content = stackPanel,
                PrimaryButtonText = "Guardar",
                CloseButtonText = "Cancelar",
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = this.Content.XamlRoot
            };

            ContentDialogResult result = ContentDialogResult.None;

            try
            {
                result = await dialog.ShowAsync();
            }
            catch
            {
                return;
            }

            if (result == ContentDialogResult.Primary)
            {
                string newLicense = tbLicense.Text.Trim();
                string newBranch = tbBranch.Text.Trim();

                if (string.IsNullOrEmpty(newLicense) || string.IsNullOrEmpty(newBranch))
                {
                    ShowMessageDialog("Error", "Debes llenar ambos campos.");
                    return;
                }

                SaveSetting("MyLicense", newLicense);
                SaveSetting("MyBranch", newBranch);

                TxtCurrentBranch.Text = $"Sucursal Actual: {newBranch}";

                ShowLoadingDialog("Verificando y guardando en la nube...");

                try
                {
                    var client = SupabaseService.Client;
                    string hwId = SecurityService.GetMachineId();
                    string pcName = Environment.MachineName;

                    var parameters = new Dictionary<string, object>
                    {
                        { "p_license_key", newLicense },
                        { "p_hw_id", hwId },
                        { "p_new_branch", newBranch }
                    };

                    await client.Rpc("update_branch_name", parameters);

                    HideLoadingDialog();
                    ShowMessageDialog("Configuración Guardada", $"Tu sucursal '{newBranch}' ha sido registrada.");

                    LoadPatients();
                }
                catch (Exception ex)
                {
                    HideLoadingDialog();
                    ShowMessageDialog("Error de Conexión", $"Se guardó en la PC, pero falló la conexión con la nube: {ex.Message}");
                }
            }
        }

        // ====================================================================
        // TRANSFERENCIA DE RECETAS (ENVIAR Y RECIBIR MANUAL)
        // ====================================================================
        private async void BtnSendToBranch_Click(object sender, RoutedEventArgs e)
        {
            string myLicense = GetSetting("MyLicense");
            string myBranch = GetSetting("MyBranch");

            if (string.IsNullOrEmpty(myLicense) || string.IsNullOrEmpty(myBranch))
            {
                ShowMessageDialog("Atención", "Primero debes configurar tu sucursal. Haz clic en el botón 'Configurar Mi Sucursal'.");
                return;
            }

            if (sender is Button btn && btn.Tag is Patient selectedPatient)
            {
                var examList = PatientRepository.GetExamsByPatientId(selectedPatient.Id);
                var latestExam = examList?.LastOrDefault();

                if (latestExam == null)
                {
                    ShowMessageDialog("Error", "Este paciente no tiene una receta registrada para enviar.");
                    return;
                }

                string targetBranch = await PromptForBranchAsync(myBranch);

                if (string.IsNullOrEmpty(targetBranch))
                {
                    return;
                }

                ShowLoadingDialog("Enviando a la nube...");

                var result = await TransferService.SendPrescriptionAsync(selectedPatient, latestExam, myLicense, myBranch, targetBranch);

                HideLoadingDialog();

                if (result.IsSuccess)
                {
                    ShowMessageDialog("Éxito", $"La receta se envió correctamente a {targetBranch}.");
                }
                else
                {
                    ShowMessageDialog("Error", $"No se pudo enviar. Detalle: {result.ErrorMessage}");
                }
            }
        }

        private async void BtnSyncTransfers_Click(object sender, RoutedEventArgs e)
        {
            string myLicense = GetSetting("MyLicense");
            string myBranch = GetSetting("MyBranch");

            if (string.IsNullOrEmpty(myLicense) || string.IsNullOrEmpty(myBranch))
            {
                ShowMessageDialog("Atención", "Primero debes configurar tu sucursal.");
                return;
            }

            if (sender is Button btn)
            {
                btn.IsEnabled = false;
            }

            ShowLoadingDialog($"Buscando nuevas recetas pendientes...");

            // Obtenemos la lista sin guardarlas a la fuerza
            var pendingTransfers = await TransferService.GetPendingTransfersAsync(myLicense, myBranch);

            HideLoadingDialog();

            if (pendingTransfers != null && pendingTransfers.Count > 0)
            {
                // Mostramos LA VENTANA CON LOS 3 BOTONES por CADA receta que esté pendiente
                foreach (var transfer in pendingTransfers)
                {
                    await ProcessTransferDialogAsync(transfer);
                }

                ShowMessageDialog("Sincronización Terminada", "Has revisado todas las recetas pendientes.");
            }
            else
            {
                ShowMessageDialog("Sincronización", "No hay recetas nuevas pendientes en la nube.");
            }

            if (sender is Button button)
            {
                button.IsEnabled = true;
            }
        }

        // ====================================================================
        // MÉTODOS AUXILIARES Y CUADROS DE DIÁLOGO ORDENADOS
        // ====================================================================
        private async Task<string> PromptForBranchAsync(string currentBranch)
        {
            if (this.Content?.XamlRoot == null)
            {
                return null;
            }

            List<string> sucursalesDisponibles = new List<string>();

            try
            {
                string myLicense = GetSetting("MyLicense");
                var client = SupabaseService.Client;

                var response = await client.From<ActivationModel>().Where(x => x.LicenseKey == myLicense).Get();

                sucursalesDisponibles = response.Models
                    .Where(m => !string.IsNullOrWhiteSpace(m.BranchName) && m.BranchName.Trim() != currentBranch)
                    .Select(m => m.BranchName.Trim())
                    .Distinct()
                    .ToList();
            }
            catch
            {
            }

            var branchComboBox = new ComboBox
            {
                ItemsSource = sucursalesDisponibles,
                PlaceholderText = "Escriba el nombre del destino",
                Width = 300,
                Margin = new Thickness(0, 10, 0, 0),
                IsEditable = true
            };

            var stackPanel = new StackPanel();
            stackPanel.Children.Add(new TextBlock { Text = "¿A qué sucursal deseas enviar esta receta?" });
            stackPanel.Children.Add(branchComboBox);

            var dialog = new ContentDialog
            {
                Title = "Enviar Receta",
                Content = stackPanel,
                PrimaryButtonText = "Enviar",
                CloseButtonText = "Cancelar",
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = this.Content.XamlRoot
            };

            try
            {
                var result = await dialog.ShowAsync();

                if (result == ContentDialogResult.Primary && !string.IsNullOrWhiteSpace(branchComboBox.Text))
                {
                    return branchComboBox.Text.Trim();
                }
            }
            catch
            {
            }

            return null;
        }

        private void ShowMiniNotification(string title, string message)
        {
            if (this.Content?.XamlRoot == null)
            {
                return;
            }

            var stack = new StackPanel
            {
                Background = new SolidColorBrush(Microsoft.UI.Colors.Teal),
                Padding = new Thickness(20),
                CornerRadius = new CornerRadius(8),
                Spacing = 5
            };

            stack.Children.Add(new TextBlock { Text = title, FontWeight = Microsoft.UI.Text.FontWeights.Bold, Foreground = new SolidColorBrush(Microsoft.UI.Colors.White) });
            stack.Children.Add(new TextBlock { Text = message, Foreground = new SolidColorBrush(Microsoft.UI.Colors.White) });

            var popup = new Popup
            {
                XamlRoot = this.Content.XamlRoot,
                Child = stack,
                HorizontalOffset = 30,
                VerticalOffset = 30,
                IsOpen = true
            };

            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(6) };

            timer.Tick += (s, ev) =>
            {
                popup.IsOpen = false;
                timer.Stop();
            };

            timer.Start();
        }

        private async void ShowLoadingDialog(string message)
        {
            if (_activeDialog != null || this.Content?.XamlRoot == null)
            {
                return;
            }

            var stackPanel = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 15 };
            stackPanel.Children.Add(new ProgressRing { IsActive = true, Width = 30, Height = 30 });
            stackPanel.Children.Add(new TextBlock { Text = message, VerticalAlignment = VerticalAlignment.Center });

            _activeDialog = new ContentDialog
            {
                Content = stackPanel,
                XamlRoot = this.Content.XamlRoot
            };

            try
            {
                await _activeDialog.ShowAsync();
            }
            catch
            {
                _activeDialog = null;
            }
        }

        private void HideLoadingDialog()
        {
            if (_activeDialog != null)
            {
                _activeDialog.Hide();
                _activeDialog = null;
            }
        }

        private async void ShowMessageDialog(string title, string content)
        {
            if (this.Content?.XamlRoot == null)
            {
                return;
            }

            var dialog = new ContentDialog
            {
                Title = title,
                Content = content,
                CloseButtonText = "Aceptar",
                XamlRoot = this.Content.XamlRoot
            };

            try
            {
                await dialog.ShowAsync();
            }
            catch
            {
            }
        }
    }
}