using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using OpticaPro.Models;
using OpticaPro.Services;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text.Json;
using System.Threading.Tasks;
using Windows.Storage;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace OpticaPro.Views
{
    public sealed partial class BackupPage : Page
    {
        public BackupPage()
        {
            this.InitializeComponent();
        }

        private void Log(string message)
        {
            TxtLog.Text = $"[{DateTime.Now:HH:mm:ss}] {message}\n" + TxtLog.Text;
        }

        // --- 1. GENERAR RESPALDO FISICO DE LA BASE DE DATOS EN FORMATO ZIP ---
        private async void BtnBackup_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                BtnBackup.IsEnabled = false;
                Log("Preparando copia de seguridad comprimida...");

                var savePicker = new FileSavePicker();
                InitializePicker(savePicker);
                savePicker.SuggestedStartLocation = PickerLocationId.Desktop;
                // Ahora guarda directamente como .zip
                savePicker.FileTypeChoices.Add("Respaldo Comprimido OpticaPro", new List<string>() { ".zip" });
                savePicker.SuggestedFileName = $"Respaldo_Optica_{DateTime.Now:yyyy-MM-dd}";

                StorageFile destinationFile = await savePicker.PickSaveFileAsync();

                if (destinationFile != null)
                {
                    // 2. Cerramos la conexión de la BD
                    DatabaseService.CloseConnection();

                    // 3. Creamos un archivo ZIP y copiamos la base de datos adentro
                    using (Stream destStream = await destinationFile.OpenStreamForWriteAsync())
                    {
                        destStream.SetLength(0); // Limpia si ya existe
                        using (ZipArchive archive = new ZipArchive(destStream, ZipArchiveMode.Create))
                        {
                            ZipArchiveEntry dbEntry = archive.CreateEntry("OpticaPro.db3");
                            using (Stream entryStream = dbEntry.Open())
                            using (Stream sourceStream = new FileStream(DatabaseService.DbPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                            {
                                await sourceStream.CopyToAsync(entryStream);
                            }
                        }
                    }

                    Log($"¡Respaldo ZIP guardado exitosamente en: {destinationFile.Name}!");
                    ShowMessage("Éxito", "Copia de seguridad completa generada en formato .ZIP correctamente.");

                    // 4. Volvemos a iniciar
                    DatabaseService.Initialize();
                }
                else
                {
                    Log("Operación cancelada por el usuario.");
                }
            }
            catch (Exception ex)
            {
                Log($"ERROR AL RESPALDAR: {ex.Message}");
                ShowMessage("Error", ex.Message);
                DatabaseService.Initialize();
            }
            finally
            {
                BtnBackup.IsEnabled = true;
            }
        }

        // --- 2. RESTAURAR BASE DE DATOS FISICA O DESDE JSON ---
        private async void BtnRestore_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var openPicker = new FileOpenPicker();
                InitializePicker(openPicker);
                openPicker.ViewMode = PickerViewMode.List;
                openPicker.SuggestedStartLocation = PickerLocationId.Desktop;
                openPicker.FileTypeFilter.Add(".db3");
                openPicker.FileTypeFilter.Add(".bak");
                openPicker.FileTypeFilter.Add(".json");
                openPicker.FileTypeFilter.Add(".zip"); // Soporte para restaurar si seleccionan el zip que creamos

                StorageFile backupFile = await openPicker.PickSingleFileAsync();

                if (backupFile != null)
                {
                    var dialog = new ContentDialog
                    {
                        Title = "⚠️ ADVERTENCIA DE SOBRESCRITURA",
                        Content = "Al restaurar este archivo, se borrarán los datos actuales correspondientes y tu sistema volverá al estado del respaldo.\n\n¿Estás completamente seguro de continuar?",
                        PrimaryButtonText = "Sí, Restaurar",
                        CloseButtonText = "Cancelar",
                        DefaultButton = ContentDialogButton.Close,
                        XamlRoot = this.XamlRoot
                    };

                    if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;

                    BtnRestore.IsEnabled = false;
                    Log($"Iniciando restauración desde archivo {backupFile.FileType}...");

                    if (backupFile.FileType.ToLower() == ".json")
                    {
                        string jsonString = await FileIO.ReadTextAsync(backupFile);
                        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                        var backupData = JsonSerializer.Deserialize<BackupJsonModel>(jsonString, options);

                        if (backupData != null && backupData.Patients != null)
                        {
                            var db = DatabaseService.GetConnection();
                            db.RunInTransaction(() =>
                            {
                                // 1. Limpiamos las tablas principales para evitar duplicados o datos huérfanos
                                db.DeleteAll<Patient>();
                                db.DeleteAll<ClinicalExam>();
                                db.DeleteAll<Order>();

                                // 2. Insertamos paciente por paciente junto con sus historiales
                                foreach (var patient in backupData.Patients)
                                {
                                    db.Insert(patient); // Guarda los datos personales

                                    // Guardamos las fichas clínicas si el paciente tiene alguna
                                    if (patient.ExamHistory != null && patient.ExamHistory.Count > 0)
                                    {
                                        foreach (var exam in patient.ExamHistory)
                                        {
                                            exam.Id = 0; // Obligamos a crear un nuevo ID autoincremental en BD
                                            exam.PatientId = patient.Id; // Vinculamos con este paciente
                                            db.Insert(exam);
                                        }
                                    }

                                    // Guardamos los pedidos si el paciente tiene alguno
                                    if (patient.OrderHistory != null && patient.OrderHistory.Count > 0)
                                    {
                                        foreach (var order in patient.OrderHistory)
                                        {
                                            order.Id = 0; // Obligamos a crear un nuevo ID autoincremental en BD
                                            order.PatientId = patient.Id; // Vinculamos con este paciente
                                            db.Insert(order);
                                        }
                                    }
                                }
                            });

                            Log($"Restauración lógica completada. {backupData.Patients.Count} pacientes insertados con sus fichas médicas y pedidos.");
                            ShowMessage("Éxito", "Los datos del JSON se han importado correctamente.");
                        }
                        else
                        {
                            Log("El archivo JSON no contenía pacientes o su formato no es compatible.");
                            ShowMessage("Error", "No se encontraron datos válidos en el JSON.");
                        }
                    }
                    else if (backupFile.FileType.ToLower() == ".zip")
                    {
                        // Si el usuario eligió restaurar desde el ZIP que creamos
                        DatabaseService.CloseConnection();
                        GC.Collect();
                        GC.WaitForPendingFinalizers();
                        Log("Descomprimiendo y restaurando base de datos...");

                        await Task.Delay(1500);

                        using (Stream zipStream = await backupFile.OpenStreamForReadAsync())
                        using (ZipArchive archive = new ZipArchive(zipStream, ZipArchiveMode.Read))
                        {
                            var entry = archive.GetEntry("OpticaPro.db3");
                            if (entry != null)
                            {
                                using (Stream sourceStream = entry.Open())
                                using (Stream destStream = new FileStream(DatabaseService.DbPath, FileMode.Create, FileAccess.Write, FileShare.None))
                                {
                                    await sourceStream.CopyToAsync(destStream);
                                }
                                Log("Restauración física desde ZIP completada.");
                                DatabaseService.Initialize();
                                ShowMessage("Restauración Completa", "La base de datos se extrajo del ZIP y ha sido reemplazada correctamente. Reinicia la aplicación.");
                            }
                            else
                            {
                                Log("El archivo ZIP no contiene un respaldo válido (OpticaPro.db3).");
                                ShowMessage("Error", "El archivo ZIP seleccionado no contiene una base de datos válida.");
                                DatabaseService.Initialize();
                            }
                        }
                    }
                    else
                    {
                        // LÓGICA: Si el usuario eligió un archivo físico .db3 o .bak directamente
                        DatabaseService.CloseConnection();
                        GC.Collect();
                        GC.WaitForPendingFinalizers();

                        Log("Esperando a que el sistema libere el archivo...");
                        await Task.Delay(1500);

                        int intentos = 3;
                        bool exito = false;

                        while (intentos > 0 && !exito)
                        {
                            try
                            {
                                using (Stream sourceStream = await backupFile.OpenStreamForReadAsync())
                                using (Stream destStream = new FileStream(DatabaseService.DbPath, FileMode.Create, FileAccess.Write, FileShare.None))
                                {
                                    await sourceStream.CopyToAsync(destStream);
                                }
                                exito = true;
                            }
                            catch (IOException ex) when (ex.Message.Contains("proceso") || ex.Message.Contains("process"))
                            {
                                intentos--;
                                if (intentos == 0) throw;
                                Log($"El archivo sigue ocupado, reintentando en 2 segundos... (Quedan {intentos} intentos)");
                                await Task.Delay(2000);
                            }
                        }

                        Log("Restauración física completada. Reiniciando base de datos...");
                        DatabaseService.Initialize();
                        ShowMessage("Restauración Completa", "La base de datos ha sido reemplazada correctamente. Por favor, cierra la aplicación y vuelve a abrirla.");
                    }
                }
            }
            catch (Exception ex)
            {
                Log($"ERROR RESTAURANDO: {ex.Message}");
                ShowMessage("Error Crítico", $"Hubo un fallo al restaurar.\nDetalles: {ex.Message}");
                DatabaseService.Initialize();
            }
            finally
            {
                BtnRestore.IsEnabled = true;
            }
        }

        private void InitializePicker(object picker)
        {
            var window = MainWindow.Current;
            if (window != null)
            {
                var hWnd = WindowNative.GetWindowHandle(window);
                InitializeWithWindow.Initialize(picker, hWnd);
            }
        }

        private async void ShowMessage(string title, string content)
        {
            var dialog = new ContentDialog
            {
                Title = title,
                Content = content,
                CloseButtonText = "Ok",
                XamlRoot = this.XamlRoot
            };
            await dialog.ShowAsync();
        }
    }

    public class BackupJsonModel
    {
        public DateTime CreatedAt { get; set; }
        public string Version { get; set; }
        public List<Patient> Patients { get; set; }
    }
}