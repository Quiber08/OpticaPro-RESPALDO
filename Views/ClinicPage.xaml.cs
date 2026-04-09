using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Storage;
using Windows.Storage.Pickers;
using OpticaPro.Services;
using OpticaPro.Models;
using System;
using System.IO;
using System.Linq;
using WinRT.Interop;

namespace OpticaPro.Views
{
    public sealed partial class ClinicPage : Page
    {
        public ClinicPage()
        {
            this.InitializeComponent();
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);

            SettingsService.Load();
            var s = SettingsService.Current;

            TxtName.Text = s.ClinicName ?? "";
            TxtRuc.Text = s.ClinicRuc ?? "";
            TxtAddress.Text = s.ClinicAddress ?? "";
            TxtCity.Text = s.ClinicCity ?? "";
            TxtPhone.Text = s.ClinicPhone ?? "";
            TxtEmail.Text = s.ClinicEmail ?? "";
            TxtSlogan.Text = s.ClinicSlogan ?? "";

            SyncClientNameFromCloud();
            LoadLogoPreview();
        }

        private async void SyncClientNameFromCloud()
        {
            var s = SettingsService.Current;

            if (string.IsNullOrWhiteSpace(s.ClinicName) || s.ClinicName == "Mi Óptica")
            {
                string myLicense = SecurityService.GetLicenseKey();

                if (!string.IsNullOrEmpty(myLicense) && SupabaseService.Client != null)
                {
                    try
                    {
                        var response = await SupabaseService.Client.From<LicenseModel>()
                            .Where(x => x.LicenseKey == myLicense).Get();

                        var licenseInfo = response.Models.FirstOrDefault();

                        if (licenseInfo != null && !string.IsNullOrWhiteSpace(licenseInfo.ClientName))
                        {
                            s.ClinicName = licenseInfo.ClientName;
                            SettingsService.Save();
                            TxtName.Text = s.ClinicName;
                        }
                    }
                    catch { }
                }
            }
        }

        // =========================================================================
        // SUBCARPETA ORGANIZADA: OpticaProData\Logotipos
        // =========================================================================
        private string GetLogoFolder()
        {
            // Creamos la ruta con la subcarpeta "Logotipos"
            string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OpticaProData", "Logotipos");

            // Si la carpeta no existe, la creamos
            if (!Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
            }

            return folder;
        }

        private async void LoadLogoPreview()
        {
            try
            {
                string fileName = SettingsService.Current.ClinicLogoPath;

                if (string.IsNullOrEmpty(fileName))
                {
                    SetDefaultLogo();
                    return;
                }

                // Buscamos el archivo directamente en nuestra subcarpeta organizada
                string filePath = Path.Combine(GetLogoFolder(), fileName);

                if (File.Exists(filePath))
                {
                    StorageFile file = await StorageFile.GetFileFromPathAsync(filePath);
                    using (var stream = await file.OpenReadAsync())
                    {
                        var bitmapImage = new BitmapImage();
                        await bitmapImage.SetSourceAsync(stream);
                        ImgLogoPreview.Source = bitmapImage;
                    }
                }
                else
                {
                    SetDefaultLogo();
                }
            }
            catch
            {
                SetDefaultLogo();
            }
        }

        private void SetDefaultLogo()
        {
            ImgLogoPreview.Source = new BitmapImage(new Uri("ms-appx:///Assets/StoreLogo.png"));
        }

        private async void BtnUploadLogo_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var picker = new FileOpenPicker();
                picker.ViewMode = PickerViewMode.Thumbnail;
                picker.SuggestedStartLocation = PickerLocationId.PicturesLibrary;
                picker.FileTypeFilter.Add(".jpg");
                picker.FileTypeFilter.Add(".jpeg");
                picker.FileTypeFilter.Add(".png");
                picker.FileTypeFilter.Add(".bmp");

                var window = App.m_window;

                if (window == null)
                {
                    await new ContentDialog { Title = "Error", Content = "No se encontró la ventana principal.", CloseButtonText = "Ok", XamlRoot = this.XamlRoot }.ShowAsync();
                    return;
                }

                var hwnd = WindowNative.GetWindowHandle(window);
                InitializeWithWindow.Initialize(picker, hwnd);

                var file = await picker.PickSingleFileAsync();
                if (file != null)
                {
                    string folder = GetLogoFolder();
                    string newFileName = $"clinic_logo_custom{file.FileType}";
                    string destPath = Path.Combine(folder, newFileName);

                    using (var stream = await file.OpenStreamForReadAsync())
                    using (var outStream = File.Create(destPath))
                    {
                        await stream.CopyToAsync(outStream);
                    }

                    SettingsService.Current.ClinicLogoPath = newFileName;
                    SettingsService.Save();

                    LoadLogoPreview();
                }
            }
            catch (Exception ex)
            {
                await new ContentDialog
                {
                    Title = "Error al subir imagen",
                    Content = $"Detalles: {ex.Message}",
                    CloseButtonText = "Ok",
                    XamlRoot = this.XamlRoot
                }.ShowAsync();
            }
        }

        private void BtnRemoveLogo_Click(object sender, RoutedEventArgs e)
        {
            SettingsService.Current.ClinicLogoPath = null;
            SettingsService.Save();
            SetDefaultLogo();
        }

        private async void Save_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var s = SettingsService.Current;
                s.ClinicName = TxtName.Text;
                s.ClinicRuc = TxtRuc.Text;
                s.ClinicAddress = TxtAddress.Text;
                s.ClinicCity = TxtCity.Text;
                s.ClinicPhone = TxtPhone.Text;
                s.ClinicEmail = TxtEmail.Text;
                s.ClinicSlogan = TxtSlogan.Text;

                SettingsService.Save();

                try
                {
                    string currentLicense = SecurityService.GetLicenseKey();
                    if (!string.IsNullOrEmpty(currentLicense))
                    {
                        await SupabaseService.UpdateClientName(currentLicense, TxtName.Text);
                    }
                }
                catch { /* Ignorar error de nube si no hay internet */ }

                await new ContentDialog
                {
                    Title = "Guardado Exitoso",
                    Content = "La información se actualizó correctamente.",
                    CloseButtonText = "Entendido",
                    XamlRoot = this.XamlRoot
                }.ShowAsync();

                if (Frame.CanGoBack) Frame.GoBack();
            }
            catch (Exception ex)
            {
                await new ContentDialog
                {
                    Title = "Error",
                    Content = $"No se pudo guardar: {ex.Message}",
                    CloseButtonText = "Cerrar",
                    XamlRoot = this.XamlRoot
                }.ShowAsync();
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            if (Frame.CanGoBack) Frame.GoBack();
        }
    }
}