using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using OpticaPro.Models;
using OpticaPro.Services;
using System;
using System.IO;
using System.Collections.Generic;
using Windows.Storage;
using Windows.Storage.Pickers;

namespace OpticaPro.Views
{
    public sealed partial class CertificatePreviewWindow : Window
    {
        private CertificateData _currentData;

        public CertificatePreviewWindow()
        {
            this.InitializeComponent();
            try { this.AppWindow.Resize(new Windows.Graphics.SizeInt32(900, 1000)); } catch { }
        }

        public void LoadData(CertificateData data)
        {
            if (data == null) return;

            _currentData = data;

            // 1. CARGAMOS EL LOGOTIPO SI EXISTE
            LoadClinicLogo();

            // 2. CARGAMOS LOS DATOS DE TEXTO
            RunClinicName.Text = !string.IsNullOrEmpty(data.ClinicName) ? data.ClinicName : "OPTICA";
            RunClinicAddress.Text = data.ClinicAddress;
            RunClinicPhone.Text = "Telf: " + data.ClinicPhone;
            RunClinicRuc.Text = "RUC: " + data.ClinicRuc;

            RunPatientName.Text = data.PatientName?.ToUpper();
            RunPatientAge.Text = data.PatientAge;
            RunHistory.Text = data.PatientHistory;
            RunDate.Text = data.Date;

            TxtSphOD.Text = data.SphereOD; TxtCylOD.Text = data.CylOD; TxtAxisOD.Text = data.AxisOD; TxtAddOD.Text = data.AddOD; TxtAvOD.Text = data.AvOD;
            TxtSphOI.Text = data.SphereOI; TxtCylOI.Text = data.CylOI; TxtAxisOI.Text = data.AxisOI; TxtAddOI.Text = data.AddOI; TxtAvOI.Text = data.AvOI;

            if (!string.IsNullOrWhiteSpace(data.Dip))
            {
                TxtDipVisual.Text = $"Distancia Pupilar (D.P.): {data.Dip}";
                TxtDipVisual.Visibility = Visibility.Visible;
            }

            if (!string.IsNullOrWhiteSpace(data.MotivoConsulta))
            {
                PanelMotivo.Visibility = Visibility.Visible;
                RunMotivo.Text = data.MotivoConsulta;
            }

            if (!string.IsNullOrWhiteSpace(data.Queratometria))
            {
                PanelQueratometria.Visibility = Visibility.Visible;
                RunQueratometria.Text = data.Queratometria;
            }

            if (!string.IsNullOrWhiteSpace(data.SaludOcular))
            {
                PanelSalud.Visibility = Visibility.Visible;
                RunSalud.Text = data.SaludOcular;
            }

            if (!string.IsNullOrWhiteSpace(data.MotilidadOcular))
            {
                PanelMotilidad.Visibility = Visibility.Visible;
                RunMotilidad.Text = data.MotilidadOcular;
            }

            TxtDiag.Text = data.Diagnosis;
            TxtRec.Text = data.Recommendation;

            RunDoctorName.Text = data.DoctorName;
            RunDoctorSpecialty.Text = data.DoctorSpecialty;
            RunDoctorLicense.Text = "Reg: " + data.DoctorLicense;
        }

        // =======================================================
        // MÉTODO INFALIBLE PARA CARGAR EL LOGO DE LA CLÍNICA
        // =======================================================
        private async void LoadClinicLogo()
        {
            try
            {
                // Obtenemos el nombre del logo guardado en configuración
                string fileName = SettingsService.Current.ClinicLogoPath;

                if (!string.IsNullOrEmpty(fileName))
                {
                    // Buscamos en nuestra carpeta segura de logotipos
                    string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OpticaProData", "Logotipos");
                    string filePath = Path.Combine(folder, fileName);

                    if (File.Exists(filePath))
                    {
                        // Leemos la imagen por Stream para evitar bloqueos
                        StorageFile file = await StorageFile.GetFileFromPathAsync(filePath);
                        using (var stream = await file.OpenReadAsync())
                        {
                            var bitmapImage = new BitmapImage();
                            await bitmapImage.SetSourceAsync(stream);

                            // Asignamos la imagen y la hacemos visible
                            ImgClinicLogo.Source = bitmapImage;
                            ImgClinicLogo.Visibility = Visibility.Visible;
                        }
                    }
                }
            }
            catch
            {
                // Si hay un error, el logo simplemente se queda oculto (Visibility="Collapsed")
            }
        }

        private async void SavePdf_Click(object sender, RoutedEventArgs e)
        {
            var btn = sender as Button;
            if (btn != null) btn.IsEnabled = false;

            try
            {
                if (_currentData == null)
                {
                    ShowError("No hay datos cargados para generar el certificado.");
                    return;
                }

                var savePicker = new FileSavePicker();
                savePicker.SuggestedStartLocation = PickerLocationId.DocumentsLibrary;
                savePicker.FileTypeChoices.Add("Documento PDF", new List<string>() { ".pdf" });
                savePicker.SuggestedFileName = $"Certificado_{_currentData.PatientName.Replace(" ", "_")}";

                var hWnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
                WinRT.Interop.InitializeWithWindow.Initialize(savePicker, hWnd);

                var file = await savePicker.PickSaveFileAsync();

                if (file != null)
                {
                    // IMPORTANTE: Le decimos a PrintService cuál es el nombre del logo 
                    // para que también lo incluya en el PDF generado.
                    _currentData.ClinicLogoPath = SettingsService.Current.ClinicLogoPath;

                    var printService = new PrintService();
                    printService.GenerateCertificate(_currentData, file.Path);
                    await Windows.System.Launcher.LaunchFileAsync(file);
                }
            }
            catch (Exception ex)
            {
                ShowError($"Error al guardar el PDF:\n{ex.Message}");
            }
            finally
            {
                if (btn != null) btn.IsEnabled = true;
            }
        }

        private async void ShowError(string message)
        {
            var dialog = new ContentDialog { Title = "Información", Content = message, CloseButtonText = "Ok", XamlRoot = this.Content.XamlRoot };
            await dialog.ShowAsync();
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}