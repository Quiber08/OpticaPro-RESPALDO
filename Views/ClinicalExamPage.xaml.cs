using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using OpticaPro.Models;
using OpticaPro.Services;
using System;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using Windows.Storage;
using Windows.Storage.Pickers;
using Windows.Graphics.Imaging;
using System.IO;
using System.Threading.Tasks;

namespace OpticaPro.Views
{
    public sealed partial class ClinicalExamPage : Window
    {
        private Patient _currentPatient;
        private ClinicalExam _examToEdit;

        // Variables para guardar las rutas ABSOLUTAS de cada archivo
        private string _pathFondoOjo;
        private string _pathAnexos;
        private string _pathVersiones;

        public ClinicalExamPage(Patient patient, ClinicalExam examToEdit = null)
        {
            this.InitializeComponent();

            IntPtr hWnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
            Microsoft.UI.WindowId windowId = Microsoft.UI.Win32Interop.GetWindowIdFromWindow(hWnd);
            Microsoft.UI.Windowing.AppWindow appWindow = Microsoft.UI.Windowing.AppWindow.GetFromWindowId(windowId);

            if (appWindow.Presenter is Microsoft.UI.Windowing.OverlappedPresenter presenter)
            {
                presenter.Maximize();
            }

            _currentPatient = patient;
            _examToEdit = examToEdit;

            InitializeForm();
        }

        private void InitializeForm()
        {
            if (_currentPatient != null)
                PatientNameTitle.Text = $"PACIENTE: {_currentPatient.FullName}";

            DpExamDate.Date = DateTimeOffset.Now;

            if (_examToEdit != null)
            {
                LoadExistingData();
                BtnDeleteExam.Visibility = Visibility.Visible;
            }
        }

        private void LoadExistingData()
        {
            if (!string.IsNullOrEmpty(_examToEdit.Date))
            {
                if (DateTime.TryParse(_examToEdit.Date, out DateTime savedDate))
                {
                    DpExamDate.Date = new DateTimeOffset(savedDate);
                }
            }

            TxtMotivo.Text = _examToEdit.MotivoConsulta ?? "";
            TxtHistoriaActual.Text = _examToEdit.HistoriaEnfermedad ?? "";
            TxtMedication.Text = _examToEdit.MedicacionActual ?? "";

            TxtLensoSphOD.Text = _examToEdit.LensoSphOD; TxtLensoCylOD.Text = _examToEdit.LensoCylOD; TxtLensoAxisOD.Text = _examToEdit.LensoAxisOD; TxtLensoAddOD.Text = _examToEdit.LensoAddOD;
            TxtLensoSphOI.Text = _examToEdit.LensoSphOI; TxtLensoCylOI.Text = _examToEdit.LensoCylOI; TxtLensoAxisOI.Text = _examToEdit.LensoAxisOI; TxtLensoAddOI.Text = _examToEdit.LensoAddOI;
            TxtTipoLenteUso.Text = _examToEdit.LensoTipoLente;

            CheckFromString(_examToEdit.AntecedentesSistemicos, ChkDiabetes, ChkHipertension, ChkColesterol, ChkTiroides, ChkAlergias);
            CheckFromString(_examToEdit.AntecedentesOculares, ChkGlaucomaFam, ChkCatarataFam, ChkCirugiaRef, ChkTrauma, ChkEstrabismoFam);

            TxtSphereOD.Text = _examToEdit.SphereOD; TxtCylOD.Text = _examToEdit.CylOD; TxtAxisOD.Text = _examToEdit.AxisOD; TxtAddOD.Text = _examToEdit.AddOD;
            TxtSphereOI.Text = _examToEdit.SphereOI; TxtCylOI.Text = _examToEdit.CylOI; TxtAxisOI.Text = _examToEdit.AxisOI; TxtAddOI.Text = _examToEdit.AddOI;

            TxtAvOD.Text = string.IsNullOrEmpty(_examToEdit.AvOD) ? "20/" : _examToEdit.AvOD;
            TxtAvOI.Text = string.IsNullOrEmpty(_examToEdit.AvOI) ? "20/" : _examToEdit.AvOI;
            TxtAvscOD.Text = string.IsNullOrEmpty(_examToEdit.AvscOD) ? "20/" : _examToEdit.AvscOD;
            TxtAvscOI.Text = string.IsNullOrEmpty(_examToEdit.AvscOI) ? "20/" : _examToEdit.AvscOI;

            TxtK1OD.Text = _examToEdit.K1OD; TxtK2OD.Text = _examToEdit.K2OD; TxtKAxisOD.Text = _examToEdit.KAxisOD;
            TxtK1OI.Text = _examToEdit.K1OI; TxtK2OI.Text = _examToEdit.K2OI; TxtKAxisOI.Text = _examToEdit.KAxisOI;

            if (double.TryParse(_examToEdit.Dip, NumberStyles.Any, CultureInfo.InvariantCulture, out double dp) && !double.IsNaN(dp))
            {
                NbDP.Text = dp.ToString();
            }
            else
            {
                NbDP.Text = "";
            }

            if (_examToEdit.ParpadosOD == "Alterado") RbParpadosOD_Alterado.IsChecked = true; else RbParpadosOD_Normal.IsChecked = true;
            if (_examToEdit.ParpadosOI == "Alterado") RbParpadosOI_Alterado.IsChecked = true; else RbParpadosOI_Normal.IsChecked = true;

            if (_examToEdit.PterigionOD == "Presente") RbPterigionOD_Presente.IsChecked = true; else RbPterigionOD_Ninguna.IsChecked = true;
            if (_examToEdit.PterigionOI == "Presente") RbPterigionOI_Presente.IsChecked = true; else RbPterigionOI_Ninguna.IsChecked = true;

            if (_examToEdit.CorneaOD == "Opacidad") RbCorneaOD_Opacidad.IsChecked = true; else RbCorneaOD_Transparente.IsChecked = true;
            if (_examToEdit.CorneaOI == "Opacidad") RbCorneaOI_Opacidad.IsChecked = true; else RbCorneaOI_Transparente.IsChecked = true;

            if (_examToEdit.CatarataOD == "Presente") RbCatarataOD_Presente.IsChecked = true; else RbCatarataOD_Ninguna.IsChecked = true;
            if (_examToEdit.CatarataOI == "Presente") RbCatarataOI_Presente.IsChecked = true; else RbCatarataOI_Ninguna.IsChecked = true;

            if (_examToEdit.GlaucomaOD == "Sospecha") RbGlaucomaOD_Sospecha.IsChecked = true; else RbGlaucomaOD_Normal.IsChecked = true;
            if (_examToEdit.GlaucomaOI == "Sospecha") RbGlaucomaOI_Sospecha.IsChecked = true; else RbGlaucomaOI_Normal.IsChecked = true;

            TxtFondoExcavacion.Text = _examToEdit.FondoExcavacion ?? "";
            TxtFondoMacula.Text = _examToEdit.FondoMacula ?? "";
            TxtFondoRetina.Text = _examToEdit.FondoRetina ?? "";

            if (_examToEdit.MotilidadVersiones == "Alterado") RbMotilidad_Alterado.IsChecked = true; else RbMotilidad_Normal.IsChecked = true;
            TxtCTLejos.Text = _examToEdit.CoverTestLejos ?? "";
            TxtCTCerca.Text = _examToEdit.CoverTestCerca ?? "";
            TxtPPC.Text = _examToEdit.PPC ?? "";
            TxtMotilidadObs.Text = _examToEdit.MotilidadObs ?? "";

            TxtRetinoscopy.Text = _examToEdit.Retinoscopy ?? "";
            TxtOphthalmoscopy.Text = _examToEdit.Ophthalmoscopy ?? "";

            TxtWorthTest.Text = _examToEdit.WorthTest ?? "";
            TxtHirschberg.Text = _examToEdit.Hirschberg ?? "";
            TxtIshihara.Text = _examToEdit.Ishihara ?? "";
            TxtTitmusFly.Text = _examToEdit.TitmusFly ?? "";
            TxtAmsler.Text = _examToEdit.Amsler ?? "";
            TxtArp.Text = _examToEdit.Arp ?? "";
            TxtArn.Text = _examToEdit.Arn ?? "";

            CheckFromString(_examToEdit.DiagnosticoResumen, ChkMiopia, ChkHipermetropia, ChkAstigmatismo, ChkPresbicia, ChkEmetropia);
            CheckFromString(_examToEdit.PatologiaBinocular, ChkAmbliopia, ChkEstrabismo, ChkConjuntivitis, ChkBlefaritis, ChkOjoSeco, ChkQueratocono);

            TxtObs.Text = _examToEdit.Observaciones ?? "";

            SetComboValue(CmbDiseno, _examToEdit.SugerenciaDiseno);
            SetComboValue(CmbMaterial, _examToEdit.SugerenciaMaterial);

            // --- CARGAR LAS IMÁGENES (Usan rutas absolutas ahora) ---
            _pathFondoOjo = _examToEdit.ImagenFondoOjo;
            _pathAnexos = _examToEdit.ImagenAnexos;
            _pathVersiones = _examToEdit.ImagenVersiones;

            LoadImageToUI(_pathFondoOjo, ImgFondoOjo, BtnDelFondoOjo);
            LoadImageToUI(_pathAnexos, ImgAnexos, BtnDelAnexos);
            LoadImageToUI(_pathVersiones, ImgVersiones, BtnDelVersiones);
        }

        private void LoadImageToUI(string absolutePath, Image imgControl, Button delButton)
        {
            if (!string.IsNullOrEmpty(absolutePath) && File.Exists(absolutePath))
            {
                imgControl.Source = new Microsoft.UI.Xaml.Media.Imaging.BitmapImage(new Uri(absolutePath));
                delButton.Visibility = Visibility.Visible;
            }
        }

        // --- FUNCIÓN PARA CREAR LA ESTRUCTURA DE CARPETAS EXACTA ---
        private async Task<StorageFolder> GetPatientExamFolderAsync()
        {
            // 1. Obtener la carpeta base LocalState de la App
            StorageFolder localFolder = ApplicationData.Current.LocalFolder;

            // 2. Crear "OpticaProData" si no existe
            StorageFolder appDataFolder = await localFolder.CreateFolderAsync("OpticaProData", CreationCollisionOption.OpenIfExists);

            // 3. Crear "Pacientes" si no existe
            StorageFolder patientsFolder = await appDataFolder.CreateFolderAsync("Pacientes", CreationCollisionOption.OpenIfExists);

            // 4. Crear carpeta con el Nombre del Paciente (limpiando caracteres inválidos por seguridad)
            string rawName = _currentPatient?.FullName ?? "Paciente_Sin_Nombre";
            string safePatientName = string.Join("_", rawName.Split(Path.GetInvalidFileNameChars())).Trim();
            if (string.IsNullOrEmpty(safePatientName)) safePatientName = "Paciente_Sin_Nombre";

            StorageFolder patientFolder = await patientsFolder.CreateFolderAsync(safePatientName, CreationCollisionOption.OpenIfExists);

            // 5. Crear subcarpeta con la fecha (ej: 09_04_2026)
            string dateFolderName = DpExamDate.Date?.ToString("dd_MM_yyyy") ?? DateTime.Now.ToString("dd_MM_yyyy");
            StorageFolder examFolder = await patientFolder.CreateFolderAsync(dateFolderName, CreationCollisionOption.OpenIfExists);

            return examFolder;
        }

        private async void AddImage_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Saber qué botón originó el clic mediante su propiedad "Tag"
                var btn = sender as Button;
                string tagCategory = btn?.Tag?.ToString() ?? "";

                var picker = new FileOpenPicker();
                IntPtr hWnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
                WinRT.Interop.InitializeWithWindow.Initialize(picker, hWnd);

                picker.ViewMode = PickerViewMode.Thumbnail;
                picker.SuggestedStartLocation = PickerLocationId.PicturesLibrary;
                picker.FileTypeFilter.Add(".jpg");
                picker.FileTypeFilter.Add(".jpeg");
                picker.FileTypeFilter.Add(".png");

                StorageFile file = await picker.PickSingleFileAsync();
                if (file != null)
                {
                    // OBTENER LA RUTA CORRECTA PARA ESTE PACIENTE Y FECHA
                    StorageFolder examFolder = await GetPatientExamFolderAsync();

                    // El nombre del archivo será el tipo de foto + un ID (ej: FondoOjo_4f2d.jpg)
                    string newFileName = $"{tagCategory}_{Guid.NewGuid().ToString().Substring(0, 5)}.jpg";
                    StorageFile newFile = await examFolder.CreateFileAsync(newFileName, CreationCollisionOption.ReplaceExisting);

                    // --- COMPRESIÓN SEGURA: SOLO POR ESCALADO, SIN PROPERTYSET PARA EVITAR EL ERROR ---
                    using (var sourceStream = await file.OpenReadAsync())
                    {
                        BitmapDecoder decoder = await BitmapDecoder.CreateAsync(sourceStream);
                        var softwareBitmap = await decoder.GetSoftwareBitmapAsync();

                        using (var destinationStream = await newFile.OpenAsync(FileAccessMode.ReadWrite))
                        {
                            // Instanciamos el codificador limpio
                            BitmapEncoder encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.JpegEncoderId, destinationStream);

                            // Escalar si la imagen es gigante (mayor a 1000px)
                            uint targetWidth = decoder.PixelWidth;
                            uint targetHeight = decoder.PixelHeight;

                            if (targetWidth > 1000 || targetHeight > 1000)
                            {
                                double ratio = Math.Min(1000.0 / targetWidth, 1000.0 / targetHeight);
                                targetWidth = (uint)(targetWidth * ratio);
                                targetHeight = (uint)(targetHeight * ratio);
                            }

                            encoder.BitmapTransform.ScaledWidth = targetWidth;
                            encoder.BitmapTransform.ScaledHeight = targetHeight;
                            encoder.BitmapTransform.InterpolationMode = BitmapInterpolationMode.Fant;

                            encoder.SetSoftwareBitmap(softwareBitmap);
                            await encoder.FlushAsync();
                        }
                    }

                    // Mostrar en UI dependiendo de dónde se dio clic
                    var bitmapImage = new Microsoft.UI.Xaml.Media.Imaging.BitmapImage(new Uri(newFile.Path));

                    // GUARDAMOS LA RUTA FÍSICA COMPLETA
                    if (tagCategory == "FondoOjo")
                    {
                        _pathFondoOjo = newFile.Path;
                        ImgFondoOjo.Source = bitmapImage;
                        BtnDelFondoOjo.Visibility = Visibility.Visible;
                    }
                    else if (tagCategory == "Anexos")
                    {
                        _pathAnexos = newFile.Path;
                        ImgAnexos.Source = bitmapImage;
                        BtnDelAnexos.Visibility = Visibility.Visible;
                    }
                    else if (tagCategory == "Versiones")
                    {
                        _pathVersiones = newFile.Path;
                        ImgVersiones.Source = bitmapImage;
                        BtnDelVersiones.Visibility = Visibility.Visible;
                    }
                }
            }
            catch (Exception ex)
            {
                await new ContentDialog { Title = "Error", Content = $"No se pudo adjuntar la imagen: {ex.Message}", CloseButtonText = "OK", XamlRoot = Content.XamlRoot }.ShowAsync();
            }
        }

        private void RemoveImage_Click(object sender, RoutedEventArgs e)
        {
            var btn = sender as Button;
            string tagCategory = btn?.Tag?.ToString() ?? "";

            string fileToDelete = null;

            if (tagCategory == "FondoOjo")
            {
                fileToDelete = _pathFondoOjo;
                _pathFondoOjo = null;
                ImgFondoOjo.Source = null;
                BtnDelFondoOjo.Visibility = Visibility.Collapsed;
            }
            else if (tagCategory == "Anexos")
            {
                fileToDelete = _pathAnexos;
                _pathAnexos = null;
                ImgAnexos.Source = null;
                BtnDelAnexos.Visibility = Visibility.Collapsed;
            }
            else if (tagCategory == "Versiones")
            {
                fileToDelete = _pathVersiones;
                _pathVersiones = null;
                ImgVersiones.Source = null;
                BtnDelVersiones.Visibility = Visibility.Collapsed;
            }

            if (!string.IsNullOrEmpty(fileToDelete) && File.Exists(fileToDelete))
            {
                try
                {
                    File.Delete(fileToDelete);
                }
                catch { }
            }
        }

        private async void SaveExam_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var exam = _examToEdit ?? new ClinicalExam();
                exam.PatientId = _currentPatient.Id;

                if (DpExamDate.Date.HasValue)
                {
                    exam.Date = DpExamDate.Date.Value.ToString("dd/MM/yyyy");
                }
                else
                {
                    exam.Date = DateTime.Now.ToString("dd/MM/yyyy");
                }

                exam.MotivoConsulta = TxtMotivo.Text;
                exam.HistoriaEnfermedad = TxtHistoriaActual.Text;
                exam.MedicacionActual = TxtMedication.Text;

                exam.LensoSphOD = TxtLensoSphOD.Text; exam.LensoCylOD = TxtLensoCylOD.Text; exam.LensoAxisOD = TxtLensoAxisOD.Text; exam.LensoAddOD = TxtLensoAddOD.Text;
                exam.LensoSphOI = TxtLensoSphOI.Text; exam.LensoCylOI = TxtLensoCylOI.Text; exam.LensoAxisOI = TxtLensoAxisOI.Text; exam.LensoAddOI = TxtLensoAddOI.Text;
                exam.LensoTipoLente = TxtTipoLenteUso.Text;

                exam.AntecedentesSistemicos = GetCheckedString(ChkDiabetes, ChkHipertension, ChkColesterol, ChkTiroides, ChkAlergias);
                exam.AntecedentesOculares = GetCheckedString(ChkGlaucomaFam, ChkCatarataFam, ChkCirugiaRef, ChkTrauma, ChkEstrabismoFam);

                exam.SphereOD = TxtSphereOD.Text; exam.CylOD = TxtCylOD.Text; exam.AxisOD = TxtAxisOD.Text; exam.AddOD = TxtAddOD.Text;
                exam.SphereOI = TxtSphereOI.Text; exam.CylOI = TxtCylOI.Text; exam.AxisOI = TxtAxisOI.Text; exam.AddOI = TxtAddOI.Text;
                exam.AvOD = TxtAvOD.Text; exam.AvOI = TxtAvOI.Text;
                exam.AvscOD = TxtAvscOD.Text; exam.AvscOI = TxtAvscOI.Text;
                exam.K1OD = TxtK1OD.Text; exam.K2OD = TxtK2OD.Text; exam.KAxisOD = TxtKAxisOD.Text;
                exam.K1OI = TxtK1OI.Text; exam.K2OI = TxtK2OI.Text; exam.KAxisOI = TxtKAxisOI.Text;

                exam.Dip = NbDP.Text;

                exam.ParpadosOD = RbParpadosOD_Alterado.IsChecked == true ? "Alterado" : "Normal";
                exam.ParpadosOI = RbParpadosOI_Alterado.IsChecked == true ? "Alterado" : "Normal";

                exam.PterigionOD = RbPterigionOD_Presente.IsChecked == true ? "Presente" : "Ninguna";
                exam.PterigionOI = RbPterigionOI_Presente.IsChecked == true ? "Presente" : "Ninguna";

                exam.CorneaOD = RbCorneaOD_Opacidad.IsChecked == true ? "Opacidad" : "Transparente";
                exam.CorneaOI = RbCorneaOI_Opacidad.IsChecked == true ? "Opacidad" : "Transparente";

                exam.CatarataOD = RbCatarataOD_Presente.IsChecked == true ? "Presente" : "Ninguna";
                exam.CatarataOI = RbCatarataOI_Presente.IsChecked == true ? "Presente" : "Ninguna";

                exam.GlaucomaOD = RbGlaucomaOD_Sospecha.IsChecked == true ? "Sospecha" : "Normal";
                exam.GlaucomaOI = RbGlaucomaOI_Sospecha.IsChecked == true ? "Sospecha" : "Normal";

                exam.FondoExcavacion = TxtFondoExcavacion.Text;
                exam.FondoMacula = TxtFondoMacula.Text;
                exam.FondoRetina = TxtFondoRetina.Text;

                exam.MotilidadVersiones = RbMotilidad_Alterado.IsChecked == true ? "Alterado" : "Normal";
                exam.CoverTestLejos = TxtCTLejos.Text;
                exam.CoverTestCerca = TxtCTCerca.Text;
                exam.PPC = TxtPPC.Text;
                exam.MotilidadObs = TxtMotilidadObs.Text;

                exam.Retinoscopy = TxtRetinoscopy.Text;
                exam.Ophthalmoscopy = TxtOphthalmoscopy.Text;

                exam.WorthTest = TxtWorthTest.Text;
                exam.Hirschberg = TxtHirschberg.Text;
                exam.Ishihara = TxtIshihara.Text;
                exam.TitmusFly = TxtTitmusFly.Text;
                exam.Amsler = TxtAmsler.Text;
                exam.Arp = TxtArp.Text;
                exam.Arn = TxtArn.Text;

                exam.DiagnosticoResumen = GetCheckedString(ChkMiopia, ChkHipermetropia, ChkAstigmatismo, ChkPresbicia, ChkEmetropia);
                exam.PatologiaBinocular = GetCheckedString(ChkAmbliopia, ChkEstrabismo, ChkConjuntivitis, ChkBlefaritis, ChkOjoSeco, ChkQueratocono);
                exam.Observaciones = TxtObs.Text;

                exam.SugerenciaDiseno = (CmbDiseno.SelectedItem as ComboBoxItem)?.Content?.ToString();
                exam.SugerenciaMaterial = (CmbMaterial.SelectedItem as ComboBoxItem)?.Content?.ToString();

                // --- GUARDAR RUTAS EN BD ---
                exam.ImagenFondoOjo = _pathFondoOjo;
                exam.ImagenAnexos = _pathAnexos;
                exam.ImagenVersiones = _pathVersiones;

                PatientRepository.SaveClinicalExam(exam);

                await new ContentDialog { Title = "Éxito", Content = "Ficha clínica guardada correctamente.", CloseButtonText = "OK", XamlRoot = Content.XamlRoot }.ShowAsync();
                this.Close();
            }
            catch (Exception ex)
            {
                await new ContentDialog { Title = "Error", Content = $"Error al guardar: {ex.Message}", CloseButtonText = "OK", XamlRoot = Content.XamlRoot }.ShowAsync();
            }
        }

        private string GetCheckedString(params CheckBox[] boxes)
        {
            var list = new List<string>();
            foreach (var b in boxes)
            {
                if (b != null && b.IsChecked == true) list.Add(b.Content.ToString());
            }
            return string.Join(", ", list);
        }

        private void CheckFromString(string data, params CheckBox[] boxes)
        {
            if (string.IsNullOrEmpty(data)) return;
            foreach (var b in boxes)
            {
                if (b != null && data.Contains(b.Content.ToString())) b.IsChecked = true;
            }
        }

        private void SetComboValue(ComboBox cmb, string value)
        {
            if (string.IsNullOrEmpty(value) || cmb == null) return;
            foreach (ComboBoxItem item in cmb.Items)
            {
                if (item.Content.ToString() == value)
                {
                    cmb.SelectedItem = item;
                    break;
                }
            }
        }

        private void OnRefractionChanged(object sender, TextChangedEventArgs e)
        {
            decimal sphOD = Parse(TxtSphereOD.Text); decimal sphOI = Parse(TxtSphereOI.Text);
            decimal cylOD = Parse(TxtCylOD.Text); decimal cylOI = Parse(TxtCylOI.Text);
            decimal add = Parse(TxtAddOD.Text);

            if (ChkMiopia == null) return;

            ChkMiopia.IsChecked = (sphOD < 0 || sphOI < 0);
            ChkHipermetropia.IsChecked = (sphOD > 0 || sphOI > 0);
            ChkAstigmatismo.IsChecked = (cylOD != 0 || cylOI != 0);
            ChkPresbicia.IsChecked = (add > 0);
            ChkEmetropia.IsChecked = (sphOD == 0 && sphOI == 0 && cylOD == 0 && cylOI == 0 && add == 0);
        }

        private async void DeleteExam_Click(object sender, RoutedEventArgs e)
        {
            if (_examToEdit != null)
            {
                ContentDialog dialog = new ContentDialog
                {
                    Title = "Confirmar Eliminación",
                    Content = "¿Está seguro que desea eliminar permanentemente esta ficha clínica? Esta acción no se puede deshacer.",
                    PrimaryButtonText = "Eliminar",
                    CloseButtonText = "Cancelar",
                    XamlRoot = this.Content.XamlRoot,
                    DefaultButton = ContentDialogButton.Close
                };

                if (await dialog.ShowAsync() == ContentDialogResult.Primary)
                {
                    try
                    {
                        DeleteFileIfExists(_examToEdit.ImagenFondoOjo);
                        DeleteFileIfExists(_examToEdit.ImagenAnexos);
                        DeleteFileIfExists(_examToEdit.ImagenVersiones);

                        PatientRepository.DeleteClinicalExam(_examToEdit);
                        this.Close();
                    }
                    catch (Exception ex)
                    {
                        await new ContentDialog { Title = "Error", Content = $"No se pudo eliminar: {ex.Message}", CloseButtonText = "OK", XamlRoot = this.Content.XamlRoot }.ShowAsync();
                    }
                }
            }
        }

        private void DeleteFileIfExists(string absolutePath)
        {
            if (!string.IsNullOrEmpty(absolutePath) && File.Exists(absolutePath))
            {
                try
                {
                    File.Delete(absolutePath);
                }
                catch { }
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) => this.Close();
        private decimal Parse(string t) => decimal.TryParse(t, out decimal r) ? r : 0;
    }
}