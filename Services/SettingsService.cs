using System;
using System.Linq;
using SQLite;
using OpticaPro.Models;
using System.Collections.Generic;

namespace OpticaPro.Services
{
    public class AppSettings
    {
        [PrimaryKey]
        public int Id { get; set; } = 1;

        // --- DATOS DE LA CLÍNICA ---
        public string ClinicName { get; set; } = "";
        public string ClinicAddress { get; set; } = "";
        public string ClinicPhone { get; set; } = "";
        public string ClinicRuc { get; set; } = "";
        public string ClinicEmail { get; set; } = "";
        public string ClinicCity { get; set; } = "";
        public string ClinicSlogan { get; set; } = "";

        // --- RUTA DEL LOGO (NUEVO) ---
        public string ClinicLogoPath { get; set; } = "";

        // --- DATOS DEL PROFESIONAL ---
        public string DoctorName { get; set; } = "";
        public string DoctorSpecialty { get; set; } = "Optometrista";
        public string DoctorLicense { get; set; } = "";

        // --- PLANTILLAS DE WHATSAPP (GUARDADAS EN SQLITE) ---
        public string DirectSaleMsgTemplate { get; set; } = "Hola {Nombre}, ¡gracias por tu compra en ÓpticaPro! Adjunto te enviaremos tu nota de venta por un total de {Total}.";
        public string OrderMsgTemplate { get; set; } = "Hola {Nombre}, adjunto le enviaremos el detalle de su orden de trabajo en ÓpticaPro. Saldo pendiente: {Saldo}.";

        // NUEVA PLANTILLA: RECORDATORIO DE RETIRO
        public string PickupMsgTemplate { get; set; } = "Hola {Nombre}, le saludamos de ÓpticaPro. Sus lentes están listos para retiro. ¡Le esperamos!";
    }

    public static class SettingsService
    {
        private static AppSettings _current;
        public static event Action<string> OnClientNameChanged;

        public static void Initialize()
        {
            Load();
        }

        public static void Load()
        {
            try
            {
                var db = DatabaseService.GetConnection();

                // 1. Aseguramos que la tabla exista
                db.CreateTable<AppSettings>();

                // 2. --- MIGRACIÓN SEGURA ---
                try
                {
                    var tableMapping = db.GetMapping(typeof(AppSettings));
                    var existingCols = db.GetTableInfo(tableMapping.TableName);

                    // Escudo de protección para evitar la pantalla roja
                    if (existingCols != null && existingCols.Count > 0)
                    {
                        foreach (var prop in tableMapping.Columns)
                        {
                            if (!existingCols.Any(c => c.Name.Equals(prop.Name, StringComparison.OrdinalIgnoreCase)))
                            {
                                string sqlType = prop.ColumnType == typeof(int) ? "INTEGER" : "TEXT";
                                var command = $"ALTER TABLE \"{tableMapping.TableName}\" ADD COLUMN \"{prop.Name}\" {sqlType}";
                                db.Execute(command);
                            }
                        }
                    }
                }
                catch (Exception migrationEx)
                {
                    System.Diagnostics.Debug.WriteLine($"Error migrando Settings: {migrationEx.Message}");
                }
                // -----------------------------

                // 3. Cargamos la configuración
                _current = db.Table<AppSettings>().FirstOrDefault(x => x.Id == 1);

                // Si no existe, creamos una nueva
                if (_current == null)
                {
                    _current = new AppSettings { Id = 1, ClinicName = "Mi Óptica" };
                    db.Insert(_current);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error cargando Settings: {ex.Message}");
                if (_current == null) _current = new AppSettings { ClinicName = "Error de Carga" };
            }
        }

        public static AppSettings Current
        {
            get
            {
                if (_current == null) Load();
                return _current;
            }
        }

        public static void Save()
        {
            try
            {
                if (_current != null)
                {
                    var db = DatabaseService.GetConnection();
                    db.InsertOrReplace(_current);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error guardando Settings: {ex.Message}");
            }
        }

        public static void SetClientName(string newName)
        {
            Current.ClinicName = newName;
            Save();
            OnClientNameChanged?.Invoke(newName);
        }

        public static string GetClientName()
        {
            return Current.ClinicName;
        }
    }
}