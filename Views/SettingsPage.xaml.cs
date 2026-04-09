using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using OpticaPro.Services;
using System;
using System.Threading.Tasks;
using System.IO;
using System.Diagnostics;
using System.Net.Http; // Agregado para descargar el updater

namespace OpticaPro.Views
{
    public sealed partial class SettingsPage : Page
    {
        private bool _isLoaded = false;

        // =========================================================================
        // 1. DEFINIMOS LA VERSIÓN ACTUAL DEL SISTEMA
        // =========================================================================
        private readonly string AppCurrentVersion = "1.6.4.0";

        public SettingsPage()
        {
            this.InitializeComponent();
            TxtAppVersion.Text = $"Versión {AppCurrentVersion} - © 2026 OpticaPro";
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);

            if (MainWindow.Current != null)
            {
                // Sincronizar Datos Usuario
                string nombreActual = MainWindow.Current.SidebarProfileName.Text;
                if (!string.IsNullOrEmpty(nombreActual))
                {
                    BigProfileName.Text = nombreActual.ToUpper();
                    BigProfilePic.DisplayName = nombreActual;
                    var parts = nombreActual.Split(' ');
                    if (parts.Length > 0) BigProfilePic.Initials = parts[0].Substring(0, 1).ToUpper();
                }

                if (MainWindow.Current.SidebarProfilePic.ProfilePicture != null)
                {
                    BigProfilePic.ProfilePicture = MainWindow.Current.SidebarProfilePic.ProfilePicture;
                }

                // Sincronizar Tema
                if (MainWindow.Current.Content is FrameworkElement root)
                {
                    switch (root.RequestedTheme)
                    {
                        case ElementTheme.Light: ThemeBox.SelectedIndex = 0; break;
                        case ElementTheme.Dark: ThemeBox.SelectedIndex = 1; break;
                        case ElementTheme.Default: ThemeBox.SelectedIndex = 2; break;
                    }
                }
            }
            _isLoaded = true;
        }

        private void Theme_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isLoaded && MainWindow.Current.Content is FrameworkElement root)
            {
                ElementTheme selectedTheme = ElementTheme.Default;

                switch (ThemeBox.SelectedIndex)
                {
                    case 0: selectedTheme = ElementTheme.Light; break;
                    case 1: selectedTheme = ElementTheme.Dark; break;
                    case 2: selectedTheme = ElementTheme.Default; break;
                }

                root.RequestedTheme = selectedTheme;
                MainWindow.Current.SetTitleBarTheme(selectedTheme);
            }
        }

        private void EditAccount_Click(object sender, RoutedEventArgs e) => Frame.Navigate(typeof(AccountPage));
        private void OpenBackup_Click(object sender, RoutedEventArgs e) => Frame.Navigate(typeof(BackupPage));
        private void EditClinic_Click(object sender, RoutedEventArgs e) => Frame.Navigate(typeof(ClinicPage));
        private void EditProfessional_Click(object sender, RoutedEventArgs e) => Frame.Navigate(typeof(ProfessionalPage));
        private void ManageUsers_Click(object sender, RoutedEventArgs e) => Frame.Navigate(typeof(UsersPage));

        private async void CheckUpdates_Click(object sender, RoutedEventArgs e)
        {
            ContentDialog loading = new ContentDialog
            {
                Title = "Buscando...",
                Content = new ProgressRing { IsActive = true },
                XamlRoot = this.XamlRoot
            };
            var t = loading.ShowAsync();

            var updateInfo = await SupabaseService.CheckForUpdates();

            loading.Hide();

            if (updateInfo != null && !string.IsNullOrEmpty(updateInfo.Version))
            {
                try
                {
                    Version currentVersion = new Version(AppCurrentVersion);
                    Version latestVersion = new Version(updateInfo.Version);

                    if (latestVersion > currentVersion)
                    {
                        ContentDialog dialog = new ContentDialog
                        {
                            Title = $"¡Nueva Versión {updateInfo.Version} Disponible!",
                            Content = $"Notas de la versión:\n{updateInfo.Notes}\n\n¿Deseas descargarla e instalarla ahora?",
                            PrimaryButtonText = "Actualizar Ahora",
                            CloseButtonText = "Cancelar",
                            DefaultButton = ContentDialogButton.Primary,
                            XamlRoot = this.XamlRoot
                        };

                        var result = await dialog.ShowAsync();

                        if (result == ContentDialogResult.Primary)
                        {
                            AbrirActualizador();
                        }
                    }
                    else
                    {
                        AbrirActualizador(true);
                    }
                }
                catch
                {
                    AbrirActualizador(true);
                }
            }
            else
            {
                AbrirActualizador(true);
            }
        }

        private void ShowUpToDateMessage()
        {
            AbrirActualizador(true);
        }

        // =========================================================================
        // MÉTODO PARA ACTUALIZAR EL UPDATER ANTES DE LANZARLO
        // =========================================================================
        private async Task ActualizarUpdaterSilenciosamente()
        {
            try
            {
                string rutaExeActual = Process.GetCurrentProcess().MainModule.FileName;
                string carpetaBase = Path.GetDirectoryName(rutaExeActual);
                string rutaUpdater = Path.Combine(carpetaBase, "OpticaPro.Updater.exe");

                // NOTA: REEMPLAZA ESTA URL por el link directo a tu OpticaPro.Updater.exe más reciente en la nube
                string urlNuevoUpdater = "https://tu-dominio.com/descargas/OpticaPro.Updater.exe";

                using (HttpClient client = new HttpClient())
                {
                    // Comentado por si acaso falla tu URL, si tienes la URL real descomenta el código de abajo
                    /*
                    var response = await client.GetAsync(urlNuevoUpdater);
                    if (response.IsSuccessStatusCode)
                    {
                        byte[] fileBytes = await response.Content.ReadAsByteArrayAsync();
                        await File.WriteAllBytesAsync(rutaUpdater, fileBytes);
                    }
                    */
                }
            }
            catch
            {
                // Si falla (ej: sin internet), se ignora y usa el que ya tiene
            }
        }

        private async void AbrirActualizador(bool esMensajeAlDia = false)
        {
            try
            {
                // 0. Intentar actualizar el propio Updater antes de lanzarlo
                await ActualizarUpdaterSilenciosamente();

                // 1. Pide a Windows la ruta EXACTA del .exe que está corriendo ahora mismo
                string rutaExeActual = Process.GetCurrentProcess().MainModule.FileName;

                // 2. Extrae solo la carpeta real donde vive
                string carpetaBase = Path.GetDirectoryName(rutaExeActual);

                // 3. Combina la carpeta con el actualizador
                string rutaUpdater = Path.Combine(carpetaBase, "OpticaPro.Updater.exe");

                if (File.Exists(rutaUpdater))
                {
                    ProcessStartInfo startInfo = new ProcessStartInfo
                    {
                        FileName = rutaUpdater,
                        UseShellExecute = true
                    };
                    Process.Start(startInfo);
                }
                else
                {
                    string mensaje = esMensajeAlDia
                        ? $"Tienes la última versión instalada ({AppCurrentVersion}).\n\nSin embargo, falta el archivo actualizador en:\n{rutaUpdater}"
                        : $"No se encontró el actualizador en:\n{rutaUpdater}\n\nAsegúrate de pegarlo ahí.";

                    await new ContentDialog
                    {
                        Title = esMensajeAlDia ? "Todo al día" : "Archivo no encontrado",
                        Content = mensaje,
                        CloseButtonText = "Entendido",
                        XamlRoot = this.XamlRoot
                    }.ShowAsync();
                }
            }
            catch (Exception ex)
            {
                await new ContentDialog
                {
                    Title = "Error de ejecución",
                    Content = "No se pudo abrir el actualizador: " + ex.Message,
                    CloseButtonText = "Aceptar",
                    XamlRoot = this.XamlRoot
                }.ShowAsync();
            }
        }
    }
}