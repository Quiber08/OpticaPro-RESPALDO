using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using OpticaPro.Services;
using OpticaPro.Models;
using System;
using System.Collections.Generic;
using Windows.UI;
using System.IO;
using Windows.Storage;
using Windows.Storage.Pickers;
using System.Threading.Tasks;

namespace OpticaPro.Views
{
    public class UserDisplayModel
    {
        public string Username { get; set; }
        public string FullName { get; set; }
        public string Role { get; set; }
        public bool IsAdmin { get; set; }

        // --- NUEVO: Propiedades para manejar la foto ---
        public string ProfileImagePath { get; set; }
        public BitmapImage ProfileImage { get; set; }
    }

    public sealed partial class LoginWindow : Window
    {
        private UserDisplayModel _selectedUser;

        public LoginWindow()
        {
            this.InitializeComponent();

            IntPtr hWnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
            Microsoft.UI.WindowId windowId = Microsoft.UI.Win32Interop.GetWindowIdFromWindow(hWnd);
            Microsoft.UI.Windowing.AppWindow appWindow = Microsoft.UI.Windowing.AppWindow.GetFromWindowId(windowId);

            if (appWindow.Presenter is Microsoft.UI.Windowing.OverlappedPresenter presenter)
            {
                presenter.Maximize();
            }

            CheckSystemStatus();

            // Cargar el fondo y sus ajustes de forma segura
            LoadCustomBackground();
        }

        // =========================================================================
        // CARPETA DE PERFILES SEGURA
        // =========================================================================
        private string GetProfilesFolder()
        {
            string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OpticaProData", "Profiles");
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
            return folder;
        }

        // =======================================================
        // METODOS INFALIBLES PARA CARGAR IMAGEN Y SUS AJUSTES
        // =======================================================

        private async void LoadCustomBackground()
        {
            try
            {
                // 1. Cargar el modo de Ajuste (Stretch) guardado
                LoadStretchSetting();

                // 2. Cargar la imagen
                string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OpticaPro");
                string settingsFile = Path.Combine(folder, "bg_setting.txt");

                if (File.Exists(settingsFile))
                {
                    string imageFileName = File.ReadAllText(settingsFile);
                    string imagePath = Path.Combine(folder, imageFileName);

                    if (File.Exists(imagePath))
                    {
                        StorageFile file = await StorageFile.GetFileFromPathAsync(imagePath);
                        using (var stream = await file.OpenReadAsync())
                        {
                            var bitmapImage = new BitmapImage();
                            await bitmapImage.SetSourceAsync(stream);
                            BackgroundImage.Source = bitmapImage;
                        }
                        return;
                    }
                }

                // 3. Si no hay personalizado, cargar el de fábrica de manera segura
                string defaultBgPath = Path.Combine(AppContext.BaseDirectory, "Assets", "login_bg_default.jpg");

                if (File.Exists(defaultBgPath))
                {
                    StorageFile defaultFile = await StorageFile.GetFileFromPathAsync(defaultBgPath);
                    using (var stream = await defaultFile.OpenReadAsync())
                    {
                        var bitmapDefault = new BitmapImage();
                        await bitmapDefault.SetSourceAsync(stream);
                        BackgroundImage.Source = bitmapDefault;
                    }
                }
            }
            catch { }
        }

        private async void ChangeBackground_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var picker = new FileOpenPicker();
                picker.ViewMode = PickerViewMode.Thumbnail;
                picker.SuggestedStartLocation = PickerLocationId.PicturesLibrary;
                picker.FileTypeFilter.Add(".jpg");
                picker.FileTypeFilter.Add(".jpeg");
                picker.FileTypeFilter.Add(".png");

                IntPtr hWnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
                WinRT.Interop.InitializeWithWindow.Initialize(picker, hWnd);

                StorageFile file = await picker.PickSingleFileAsync();
                if (file != null)
                {
                    string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OpticaPro");
                    if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);

                    string newFileName = "custom_login_bg" + file.FileType;
                    string destPath = Path.Combine(folder, newFileName);

                    using (var stream = await file.OpenStreamForReadAsync())
                    using (var outStream = File.Create(destPath))
                    {
                        await stream.CopyToAsync(outStream);
                    }

                    File.WriteAllText(Path.Combine(folder, "bg_setting.txt"), newFileName);

                    LoadCustomBackground();
                }
            }
            catch (Exception ex)
            {
                ShowError("Error: " + ex.Message);
            }
        }

        private void RestoreBackground_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OpticaPro");
                string settingsFile = Path.Combine(folder, "bg_setting.txt");
                string stretchFile = Path.Combine(folder, "bg_stretch.txt");

                if (File.Exists(settingsFile)) File.Delete(settingsFile);
                if (File.Exists(stretchFile)) File.Delete(stretchFile);

                BackgroundImage.Source = null;
                LoadCustomBackground(); // Vuelve a cargar el de fábrica
            }
            catch { }
        }

        // =======================================================
        // NUEVA LÓGICA PARA LOS AJUSTES (STRETCH)
        // =======================================================

        private void ChangeStretch_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuFlyoutItem item && item.Tag != null)
            {
                string stretchMode = item.Tag.ToString();
                ApplyStretchMode(stretchMode);
                SaveStretchSetting(stretchMode);
            }
        }

        private void ApplyStretchMode(string stretchMode)
        {
            switch (stretchMode)
            {
                case "Uniform":
                    BackgroundImage.Stretch = Stretch.Uniform;
                    break;
                case "Fill":
                    BackgroundImage.Stretch = Stretch.Fill;
                    break;
                case "None":
                    BackgroundImage.Stretch = Stretch.None;
                    break;
                case "UniformToFill":
                default:
                    BackgroundImage.Stretch = Stretch.UniformToFill;
                    break;
            }
        }

        private void SaveStretchSetting(string stretchMode)
        {
            try
            {
                string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OpticaPro");
                if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);

                File.WriteAllText(Path.Combine(folder, "bg_stretch.txt"), stretchMode);
            }
            catch { }
        }

        private void LoadStretchSetting()
        {
            try
            {
                string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OpticaPro");
                string file = Path.Combine(folder, "bg_stretch.txt");

                if (File.Exists(file))
                {
                    string mode = File.ReadAllText(file);
                    ApplyStretchMode(mode);
                }
                else
                {
                    ApplyStretchMode("UniformToFill"); // Default
                }
            }
            catch
            {
                ApplyStretchMode("UniformToFill");
            }
        }

        // =======================================================
        // LÓGICA ORIGINAL DE LOGIN
        // =======================================================

        private void CheckSystemStatus()
        {
            if (SecurityService.IsAppInitialized())
            {
                ShowUserSelection();
            }
            else
            {
                ShowLicensePanel();
            }
        }

        private void ShowUserSelection()
        {
            PanelLicense.Visibility = Visibility.Collapsed;
            PanelRegister.Visibility = Visibility.Collapsed;
            PanelPassword.Visibility = Visibility.Collapsed;

            UserSelectionList.Visibility = Visibility.Visible;
            LblWelcome.Text = "¡Bienvenido de nuevo!";
            LblInstruction.Text = "Selecciona tu usuario para acceder al sistema.";
            LblError.Text = "";
            LoadUsers();
        }

        private void ShowLicensePanel()
        {
            PanelLicense.Visibility = Visibility.Visible;
            PanelRegister.Visibility = Visibility.Collapsed;
            UserSelectionList.Visibility = Visibility.Collapsed;
            PanelPassword.Visibility = Visibility.Collapsed;
            LblWelcome.Text = "Activación de Sistema";
            LblInstruction.Text = "Este equipo requiere una licencia válida.";
        }

        private void ShowRegisterPanel()
        {
            PanelRegister.Visibility = Visibility.Visible;
            PanelLicense.Visibility = Visibility.Collapsed;
            LblWelcome.Text = "Registro de Administrador";
            LblInstruction.Text = "Configura la cuenta principal del sistema.";
        }

        // --- CARGA LA FOTO DEL USUARIO SELECCIONADO ---
        private void ShowPasswordPanel(UserDisplayModel user)
        {
            _selectedUser = user;
            SelectedUserName.Text = user.FullName;
            SelectedUserPic.DisplayName = user.FullName;

            // Reutilizamos la foto que ya cargamos para la lista
            SelectedUserPic.ProfilePicture = user.ProfileImage;

            // Si no hay foto, PersonPicture mostrará iniciales gracias al DisplayName
            if (SelectedUserPic.ProfilePicture == null)
            {
                var parts = user.FullName.Split(' ');
                string initials = parts[0].Substring(0, 1).ToUpper();
                if (parts.Length > 1) initials += parts[1].Substring(0, 1).ToUpper();
                SelectedUserPic.Initials = initials;
            }

            UserSelectionList.Visibility = Visibility.Collapsed;
            PanelPassword.Visibility = Visibility.Visible;

            LblWelcome.Text = $"Hola, {user.FullName.Split(' ')[0]}";
            LblInstruction.Text = "Introduce tu contraseña para continuar.";
            LblError.Text = "";

            TxtLoginPass.Password = "";
            TxtLoginPass.Focus(FocusState.Programmatic);
        }

        // --- CARGA LA LISTA Y SUS IMÁGENES DE FORMA SEGURA ---
        private async void LoadUsers()
        {
            var displayList = new List<UserDisplayModel>();

            var adminModel = new UserDisplayModel
            {
                Username = SecurityService.GetAdminName(),
                FullName = "Administrador",
                Role = "Gerente / Dueño",
                IsAdmin = true,
                ProfileImagePath = SecurityService.CurrentProfileImage // Leemos la foto del Admin
            };
            adminModel.ProfileImage = await LoadUserImageSafelyAsync(adminModel.ProfileImagePath);
            displayList.Add(adminModel);

            var employees = UserRepository.GetAllUsers();
            if (employees != null)
            {
                foreach (var emp in employees)
                {
                    if (!emp.IsActive)
                    {
                        continue;
                    }

                    var empModel = new UserDisplayModel
                    {
                        Username = emp.Username,
                        FullName = emp.FullName,
                        Role = emp.Role,
                        IsAdmin = false,
                        ProfileImagePath = emp.ProfileImagePath // Leemos la foto del empleado
                    };
                    empModel.ProfileImage = await LoadUserImageSafelyAsync(empModel.ProfileImagePath);
                    displayList.Add(empModel);
                }
            }
            UserSelectionList.ItemsSource = displayList;
        }

        // --- FUNCIÓN QUE LEE LA FOTO SIN BLOQUEARLA ---
        private async Task<BitmapImage> LoadUserImageSafelyAsync(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;

            try
            {
                string photoPath = path.Contains("\\") ? path : Path.Combine(GetProfilesFolder(), path);
                if (File.Exists(photoPath))
                {
                    var file = await StorageFile.GetFileFromPathAsync(photoPath);
                    using (var stream = await file.OpenReadAsync())
                    {
                        var bmp = new BitmapImage();
                        await bmp.SetSourceAsync(stream);
                        return bmp;
                    }
                }
            }
            catch { }
            return null;
        }

        private void UserItem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is UserDisplayModel user)
            {
                ShowPasswordPanel(user);
            }
        }

        private void BackToUsers_Click(object sender, RoutedEventArgs e) => ShowUserSelection();

        private void TxtLoginPass_KeyDown(object sender, KeyRoutedEventArgs e)
        {
            if (e.Key == Windows.System.VirtualKey.Enter) Login_Click(sender, e);
        }

        private void Login_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedUser == null) return;
            try
            {
                bool success;
                if (_selectedUser.IsAdmin)
                    success = SecurityService.Login(SecurityService.GetAdminName(), TxtLoginPass.Password);
                else
                    success = SecurityService.Login(_selectedUser.Username, TxtLoginPass.Password);

                if (success)
                {
                    OpenMainWindow();
                }
                else
                {
                    ShowError("Contraseña incorrecta. Inténtalo de nuevo.");
                    TxtLoginPass.Password = "";
                    TxtLoginPass.Focus(FocusState.Programmatic);
                }
            }
            catch (Exception ex)
            {
                ShowError("Error: " + ex.Message);
            }
        }

        private async void ForgotPassword_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedUser == null) return;

            if (!_selectedUser.IsAdmin)
            {
                await new ContentDialog
                {
                    Title = "Recuperación de Acceso",
                    Content = $"Solo el administrador puede restablecer las claves del personal.\n\nPor favor, contacta a {SecurityService.GetAdminName()} para que actualice tu contraseña.",
                    CloseButtonText = "Entendido",
                    XamlRoot = this.Content.XamlRoot
                }.ShowAsync();
            }
            else
            {
                TextBox txtLicenseVerify = new TextBox
                {
                    Header = "Licencia del Producto",
                    PlaceholderText = "Ingresa tu clave de activación",
                    FontFamily = new FontFamily("Consolas")
                };
                PasswordBox txtNewPass = new PasswordBox
                {
                    Header = "Nueva Contraseña",
                    PlaceholderText = "Escribe tu nueva clave maestra"
                };

                StackPanel panel = new StackPanel { Spacing = 15 };
                panel.Children.Add(new TextBlock
                {
                    Text = "Por seguridad, verifica tu identidad ingresando la licencia original.",
                    Foreground = new SolidColorBrush(Microsoft.UI.Colors.Gray),
                    TextWrapping = TextWrapping.Wrap
                });
                panel.Children.Add(txtLicenseVerify);
                panel.Children.Add(txtNewPass);

                ContentDialog dialog = new ContentDialog
                {
                    Title = "Restablecer Admin",
                    Content = panel,
                    PrimaryButtonText = "Cambiar Clave",
                    CloseButtonText = "Cancelar",
                    DefaultButton = ContentDialogButton.Primary,
                    XamlRoot = this.Content.XamlRoot
                };

                var result = await dialog.ShowAsync();

                if (result == ContentDialogResult.Primary)
                {
                    if (SecurityService.VerifyMasterLicense(txtLicenseVerify.Text))
                    {
                        if (!string.IsNullOrWhiteSpace(txtNewPass.Password))
                        {
                            SecurityService.UpdateAdminPassword(txtNewPass.Password);
                            var successDialog = new ContentDialog
                            {
                                Title = "¡Éxito!",
                                Content = "Contraseña actualizada. Úsala para ingresar.",
                                CloseButtonText = "Ok",
                                XamlRoot = this.Content.XamlRoot
                            };
                            await successDialog.ShowAsync();
                            TxtLoginPass.Password = "";
                        }
                        else
                        {
                            var errorDialog = new ContentDialog
                            {
                                Title = "Error",
                                Content = "La contraseña no puede estar vacía.",
                                CloseButtonText = "Ok",
                                XamlRoot = this.Content.XamlRoot
                            };
                            await errorDialog.ShowAsync();
                        }
                    }
                    else
                    {
                        var failDialog = new ContentDialog
                        {
                            Title = "Error",
                            Content = "Licencia incorrecta. No se pudo verificar la identidad.",
                            CloseButtonText = "Cerrar",
                            XamlRoot = this.Content.XamlRoot
                        };
                        await failDialog.ShowAsync();
                    }
                }
            }
        }

        private async void ValidateLicense_Click(object sender, RoutedEventArgs e)
        {
            TxtLicense.IsEnabled = false;
            LblError.Text = "Validando licencia...";
            LblError.Foreground = new SolidColorBrush(Color.FromArgb(255, 255, 255, 255));

            try
            {
                // 1. PRIMERO: Verificar si es la clave maestra offline o generada por hardware
                if (SecurityService.ValidateLicense(TxtLicense.Text))
                {
                    LblError.Text = "";
                    ShowRegisterPanel();
                    TxtLicense.IsEnabled = true;
                    return; // Detenemos aquí, NO busca en internet
                }

                // 2. SEGUNDO: Si no es la maestra, intentamos validar online en Supabase
                var result = await SupabaseService.ValidateAndRegisterLicense(TxtLicense.Text);

                if (result.isValid)
                {
                    LblError.Text = "";
                    ShowRegisterPanel();
                    if (!string.IsNullOrEmpty(result.clientName))
                    {
                        TxtBusinessName.Text = result.clientName;
                    }
                }
                else
                {
                    ShowError(result.message);
                }
            }
            catch (Exception ex)
            {
                ShowError("Error de conexión: " + ex.Message);
            }
            finally
            {
                TxtLicense.IsEnabled = true;
            }
        }

        private async void Register_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtRegUser.Text) || string.IsNullOrWhiteSpace(TxtRegPass.Password))
            {
                ShowError("Todos los campos son obligatorios.");
                return;
            }

            try
            {
                await SupabaseService.UpdateClientName(TxtLicense.Text, TxtBusinessName.Text);
                SecurityService.RegisterAdmin(TxtLicense.Text, TxtRegUser.Text, TxtRegPass.Password);
                OpenMainWindow();
            }
            catch (Exception ex)
            {
                try
                {
                    SecurityService.RegisterAdmin(TxtLicense.Text, TxtRegUser.Text, TxtRegPass.Password);
                    OpenMainWindow();
                }
                catch
                {
                    ShowError("Error al registrar: " + ex.Message);
                }
            }
        }

        private void OpenMainWindow()
        {
            MainWindow mainWindow = new MainWindow();
            App.m_window = mainWindow;
            mainWindow.Activate();
            this.Close();
        }

        private void ShowError(string message)
        {
            LblError.Foreground = new SolidColorBrush(Color.FromArgb(255, 255, 107, 107));
            LblError.Text = message;
        }
    }
}