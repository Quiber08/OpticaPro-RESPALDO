using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI;
using System.Collections.ObjectModel;
using System;
using System.Threading.Tasks;
using System.Linq;
using OpticaPro.Services;
using OpticaPro.Models;
using Supabase.Realtime;
using Supabase.Postgrest;

namespace OpticaPro.Views
{
    public class ChatMessage
    {
        public string Message { get; set; }
        public string Time { get; set; }
        public bool IsMe { get; set; }

        public HorizontalAlignment HorizontalAlign => IsMe ? HorizontalAlignment.Right : HorizontalAlignment.Left;

        public SolidColorBrush BubbleColor => IsMe
            ? new SolidColorBrush(Windows.UI.Color.FromArgb(255, 0, 120, 215))
            : new SolidColorBrush(Windows.UI.Color.FromArgb(255, 45, 45, 45));

        public SolidColorBrush TextColor => new SolidColorBrush(Colors.White);
        public SolidColorBrush TimeColor => new SolidColorBrush(Colors.LightGray);
    }

    // ====================================================================
    // CLASE NUEVA: Para controlar el diseño de la lista de dispositivos
    // ====================================================================
    public class DeviceItemWrapper
    {
        public ActivationModel Model { get; set; }
        public string DeviceNickname => Model.DeviceNickname;
        public string BranchName => Model.BranchName;
        public string HardwareId => Model.HardwareId;
        public string ActivatedAt => Model.ActivatedAt.ToString("dd/MM/yyyy HH:mm");

        public bool IsCurrentDevice { get; set; }

        // Controles de visibilidad para mostrar colores y etiquetas diferentes
        public Visibility CurrentDeviceBadge => IsCurrentDevice ? Visibility.Visible : Visibility.Collapsed;
        public Visibility NormalBorderVisibility => IsCurrentDevice ? Visibility.Collapsed : Visibility.Visible;
    }

    public sealed partial class SupportPage : Page
    {
        public static ObservableCollection<ChatMessage> GlobalMessages { get; set; } = new ObservableCollection<ChatMessage>();
        private string _myLicenseKey;

        private RealtimeChannel _licenseChannel;
        private RealtimeChannel _chatChannel;

        public SupportPage()
        {
            this.InitializeComponent();
            ChatList.ItemsSource = GlobalMessages;
            _myLicenseKey = SecurityService.GetLicenseKey();

            Loaded += SupportPage_Loaded;
            Unloaded += SupportPage_Unloaded;
        }

        private async void SupportPage_Loaded(object sender, RoutedEventArgs e)
        {
            if (MainWindow.Current != null)
            {
                MainWindow.Current.UpdateSupportNotification(0);
            }

            await CheckLicenseDetails();

            if (string.IsNullOrEmpty(_myLicenseKey))
            {
                if (GlobalMessages.Count == 0)
                {
                    GlobalMessages.Add(new ChatMessage
                    {
                        Message = "Inicia sesión con una licencia válida para chatear.",
                        Time = DateTime.Now.ToShortTimeString(),
                        IsMe = false
                    });
                }
                return;
            }

            try
            {
                var history = await SupabaseService.Client.From<MessageModel>()
                    .Where(x => x.LicenseKey == _myLicenseKey)
                    .Order("created_at", Supabase.Postgrest.Constants.Ordering.Ascending)
                    .Get();

                var unreadMessages = history.Models.Where(m => m.IsAdmin && !m.IsRead).ToList();
                if (unreadMessages.Count > 0)
                {
                    foreach (var msg in unreadMessages)
                    {
                        await SupabaseService.Client.From<MessageModel>()
                            .Where(x => x.Id == msg.Id)
                            .Set(x => x.IsRead, true)
                            .Update();
                    }
                }

                GlobalMessages.Clear();
                foreach (var msg in history.Models)
                {
                    if (msg.Content == "CMD_CLEAR_CHAT") continue;

                    GlobalMessages.Add(new ChatMessage
                    {
                        Message = msg.Content,
                        IsMe = !msg.IsAdmin,
                        Time = msg.CreatedAt.ToLocalTime().ToString("HH:mm")
                    });
                }
                ScrollToBottom();

                _chatChannel = await SupabaseService.Client.From<MessageModel>()
                    .On(Supabase.Realtime.PostgresChanges.PostgresChangesOptions.ListenType.Inserts, (sender, change) =>
                    {
                        var newMsg = change.Model<MessageModel>();
                        if (newMsg != null && newMsg.LicenseKey == _myLicenseKey)
                        {
                            if (newMsg.Content == "CMD_CLEAR_CHAT")
                            {
                                this.DispatcherQueue.TryEnqueue(() => { GlobalMessages.Clear(); });
                                return;
                            }

                            if (newMsg.IsAdmin)
                            {
                                this.DispatcherQueue.TryEnqueue(() =>
                                {
                                    GlobalMessages.Add(new ChatMessage
                                    {
                                        Message = newMsg.Content,
                                        IsMe = false,
                                        Time = newMsg.CreatedAt.ToLocalTime().ToString("HH:mm")
                                    });
                                    ScrollToBottom();
                                });

                                Task.Run(async () =>
                                {
                                    await SupabaseService.Client.From<MessageModel>()
                                        .Where(x => x.Id == newMsg.Id)
                                        .Set(x => x.IsRead, true)
                                        .Update();
                                });
                            }
                        }
                    });

                await _chatChannel.Subscribe();

                _licenseChannel = await SupabaseService.Client.From<LicenseModel>()
                    .On(Supabase.Realtime.PostgresChanges.PostgresChangesOptions.ListenType.Updates, (sender, change) =>
                    {
                        var updatedLicense = change.Model<LicenseModel>();
                        if (updatedLicense != null && updatedLicense.LicenseKey == _myLicenseKey)
                        {
                            this.DispatcherQueue.TryEnqueue(() =>
                            {
                                UpdateLicenseUI(updatedLicense);
                            });
                        }
                    });

                await _licenseChannel.Subscribe();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error Realtime: {ex.Message}");
            }
        }

        private void SupportPage_Unloaded(object sender, RoutedEventArgs e)
        {
            if (_licenseChannel != null) _licenseChannel.Unsubscribe();
            if (_chatChannel != null) _chatChannel.Unsubscribe();
        }

        private async Task CheckLicenseDetails()
        {
            if (string.IsNullOrEmpty(_myLicenseKey))
            {
                UpdateLicenseUI(null);
                return;
            }

            try
            {
                var result = await SupabaseService.Client.From<LicenseModel>()
                    .Where(x => x.LicenseKey == _myLicenseKey)
                    .Get();

                var license = result.Models.FirstOrDefault();

                this.DispatcherQueue.TryEnqueue(() => UpdateLicenseUI(license));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error fetching license: {ex.Message}");
            }
        }

        private void UpdateLicenseUI(LicenseModel license)
        {
            if (license == null)
            {
                TxtLicenseType.Text = "Licencia No Encontrada";
                TxtLicenseExpiry.Text = "---";
                IconLicenseStatus.Foreground = new SolidColorBrush(Colors.Red);
                return;
            }

            string typeCode = license.Type?.ToUpper() ?? "";
            string typeText;
            switch (typeCode)
            {
                case "MEN": typeText = "Licencia Mensual"; break;
                case "ANU": typeText = "Licencia Anual"; break;
                case "PER": typeText = "Licencia Permanente"; break;
                default: typeText = $"Licencia {typeCode}"; break;
            }

            string expiryText;
            bool isExpired = false;

            if (typeCode == "PER")
            {
                expiryText = "Vencimiento: De por vida";
            }
            else
            {
                var localExpiry = license.ExpiryDate.ToLocalTime();
                expiryText = $"Vence: {localExpiry:dd/MM/yyyy}";

                if (DateTime.Now > localExpiry)
                {
                    isExpired = true;
                    expiryText += " (VENCIDA)";
                }
            }

            TxtLicenseType.Text = typeText;
            TxtLicenseExpiry.Text = expiryText;

            if (!license.IsActive || isExpired)
            {
                IconLicenseStatus.Foreground = new SolidColorBrush(Colors.Red);
                if (!license.IsActive) TxtLicenseType.Text += " (Desactivada)";
            }
            else
            {
                IconLicenseStatus.Foreground = new SolidColorBrush(Colors.LimeGreen);
            }
        }

        private void SendMessage_Click(object sender, RoutedEventArgs e) => SendUserMessage();

        private void TxtMessage_KeyDown(object sender, KeyRoutedEventArgs e)
        {
            if (e.Key == Windows.System.VirtualKey.Enter) SendUserMessage();
        }

        private async void SendUserMessage()
        {
            if (string.IsNullOrWhiteSpace(TxtMessage.Text)) return;
            if (string.IsNullOrEmpty(_myLicenseKey)) return;

            string text = TxtMessage.Text;
            TxtMessage.Text = "";

            GlobalMessages.Add(new ChatMessage { Message = text, Time = DateTime.Now.ToShortTimeString(), IsMe = true });
            ScrollToBottom();

            await SupabaseService.SendMessage(_myLicenseKey, text);
        }

        private void ScrollToBottom()
        {
            if (GlobalMessages.Count > 0)
                ChatList.ScrollIntoView(GlobalMessages[GlobalMessages.Count - 1]);
        }

        private async void RefreshLicense_Click(object sender, RoutedEventArgs e)
        {
            TxtLicenseType.Text = "Verificando...";
            await CheckLicenseDetails();

            await Task.Delay(500);
            await ShowDialog("Info", "Estado sincronizado con el servidor.");
        }

        private async void EnterNewLicense_Click(object sender, RoutedEventArgs e)
        {
            var inputTextBox = new TextBox
            {
                PlaceholderText = "Ejemplo: ABCD-1234-EFGH-5678",
                Margin = new Thickness(0, 10, 0, 0)
            };

            var dialog = new ContentDialog
            {
                Title = "Activar Nueva Licencia",
                Content = new StackPanel
                {
                    Spacing = 10,
                    Children =
                    {
                        new TextBlock { Text = "Por favor, ingresa tu nueva clave de producto para activar el sistema y el soporte técnico:", TextWrapping = TextWrapping.Wrap },
                        inputTextBox
                    }
                },
                PrimaryButtonText = "Validar y Activar",
                CloseButtonText = "Cancelar",
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = this.XamlRoot
            };

            var result = await dialog.ShowAsync();

            if (result == ContentDialogResult.Primary)
            {
                string newKey = inputTextBox.Text.Trim();
                if (string.IsNullOrEmpty(newKey)) return;

                TxtLicenseType.Text = "Validando en el servidor...";

                try
                {
                    // 1. Verificamos la validez de la clave en Supabase
                    var verifyResult = await SupabaseService.Client.From<LicenseModel>()
                        .Where(x => x.LicenseKey == newKey)
                        .Get();

                    var license = verifyResult.Models.FirstOrDefault();

                    if (license != null && license.IsActive)
                    {
                        if (license.Type != "PER" && DateTime.Now.Date > license.ExpiryDate.Date)
                        {
                            await ShowDialog("Error de Activación", "La licencia ingresada ya se encuentra vencida.");
                            await CheckLicenseDetails();
                            return;
                        }

                        // 2. Aquí guardamos y activamos la licencia a nivel local usando el método correcto (UpdateLicenseKey)
                        SecurityService.UpdateLicenseKey(newKey);
                        _myLicenseKey = newKey;

                        if (_chatChannel != null) _chatChannel.Unsubscribe();
                        if (_licenseChannel != null) _licenseChannel.Unsubscribe();
                        GlobalMessages.Clear();

                        await ShowDialog("¡Éxito!", "Licencia activada correctamente. Ahora tienes acceso a las funciones premium y soporte.");

                        // 3. Recargamos la página para aplicar el chat y los datos
                        SupportPage_Loaded(null, null);
                    }
                    else
                    {
                        await ShowDialog("Error de Activación", "La licencia ingresada no existe o está desactivada en el servidor.");
                        await CheckLicenseDetails();
                    }
                }
                catch (Exception ex)
                {
                    await ShowDialog("Error de Conexión", $"No se pudo validar con el servidor: {ex.Message}");
                    await CheckLicenseDetails();
                }
            }
        }

        private async Task ShowDialog(string title, string content)
        {
            await new ContentDialog
            {
                Title = title,
                Content = content,
                CloseButtonText = "Ok",
                XamlRoot = this.XamlRoot
            }.ShowAsync();
        }

        // ====================================================================
        // GESTIÓN DE DISPOSITIVOS (MOSTRAR, RENOMBRAR, ELIMINAR)
        // ====================================================================

        private async void ManageDevices_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_myLicenseKey)) return;

            DevicesDialog.XamlRoot = this.XamlRoot;
            await LoadDevicesAsync();
            await DevicesDialog.ShowAsync();
        }

        private async Task LoadDevicesAsync()
        {
            DevicesLoading.IsActive = true;
            DevicesList.Visibility = Visibility.Collapsed;

            try
            {
                var result = await SupabaseService.Client.From<ActivationModel>()
                    .Where(x => x.LicenseKey == _myLicenseKey)
                    .Get();

                string myHardwareId = SecurityService.GetMachineId();

                var displayList = result.Models.Select(m => new DeviceItemWrapper
                {
                    Model = m,
                    IsCurrentDevice = m.HardwareId == myHardwareId
                }).OrderByDescending(x => x.IsCurrentDevice).ToList();

                DevicesList.ItemsSource = displayList;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error cargando dispositivos: {ex.Message}");
            }

            DevicesLoading.IsActive = false;
            DevicesList.Visibility = Visibility.Visible;
        }

        private async void EditDevice_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is DeviceItemWrapper wrapper)
            {
                var device = wrapper.Model;

                DevicesDialog.Hide();

                string currentName = string.IsNullOrWhiteSpace(device.DeviceNickname) || device.DeviceNickname == "Equipo sin apodo"
                                     ? ""
                                     : device.DeviceNickname;

                var inputTextBox = new TextBox
                {
                    Text = currentName,
                    PlaceholderText = "Ej: Recepción, Consultorio 1, Laptop...",
                    Margin = new Thickness(0, 10, 0, 0)
                };

                var editDialog = new ContentDialog
                {
                    Title = "Editar Apodo del Equipo",
                    Content = new StackPanel { Children = { new TextBlock { Text = "Escribe un nombre para identificar esta computadora:" }, inputTextBox } },
                    PrimaryButtonText = "Guardar",
                    CloseButtonText = "Cancelar",
                    XamlRoot = this.XamlRoot
                };

                var result = await editDialog.ShowAsync();

                if (result == ContentDialogResult.Primary)
                {
                    string newName = inputTextBox.Text.Trim();
                    if (!string.IsNullOrEmpty(newName))
                    {
                        try
                        {
                            var updateResponse = await SupabaseService.Client.From<ActivationModel>()
                                .Where(x => x.HardwareId == device.HardwareId && x.LicenseKey == _myLicenseKey)
                                .Set(x => x.DeviceNickname, newName)
                                .Update();

                            if (updateResponse.Models.Count == 0)
                            {
                                throw new Exception("Supabase bloqueó el cambio por seguridad. Asegúrate de ejecutar el código SQL para darle permisos de UPDATE a la tabla 'license_activations'.");
                            }
                        }
                        catch (Exception ex)
                        {
                            var errorDialog = new ContentDialog
                            {
                                Title = "Error de Permisos",
                                Content = $"No se pudo actualizar. {ex.Message}",
                                CloseButtonText = "Ok",
                                XamlRoot = this.XamlRoot
                            };
                            await errorDialog.ShowAsync();
                        }
                    }
                }

                await LoadDevicesAsync();
                await DevicesDialog.ShowAsync();
            }
        }

        private async void DeleteDevice_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is DeviceItemWrapper wrapper)
            {
                var device = wrapper.Model;

                DevicesDialog.Hide();

                var confirmDialog = new ContentDialog
                {
                    Title = "Desvincular Equipo",
                    Content = $"¿Estás seguro que deseas eliminar '{device.DeviceNickname}'?\n\nEsa computadora perderá el acceso al sistema inmediatamente.",
                    PrimaryButtonText = "Sí, Eliminar",
                    CloseButtonText = "Cancelar",
                    DefaultButton = ContentDialogButton.Close,
                    XamlRoot = this.XamlRoot
                };

                var result = await confirmDialog.ShowAsync();

                if (result == ContentDialogResult.Primary)
                {
                    try
                    {
                        await SupabaseService.Client.From<ActivationModel>()
                            .Where(x => x.HardwareId == device.HardwareId && x.LicenseKey == _myLicenseKey)
                            .Delete();

                        if (device.HardwareId == SecurityService.GetMachineId())
                        {
                            SecurityService.DeactivateLicense();
                            SupportPage_Loaded(null, null);
                            return;
                        }
                    }
                    catch (Exception ex)
                    {
                        var errorDialog = new ContentDialog
                        {
                            Title = "Error al Eliminar",
                            Content = $"No se pudo eliminar de Supabase. Error: {ex.Message}",
                            CloseButtonText = "Ok",
                            XamlRoot = this.XamlRoot
                        };
                        await errorDialog.ShowAsync();
                    }
                }

                await LoadDevicesAsync();
                await DevicesDialog.ShowAsync();
            }
        }
    }
}