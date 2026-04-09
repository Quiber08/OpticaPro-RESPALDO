using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using SQLite;
using OpticaPro.Models;

namespace OpticaPro.Services
{
    public static class DatabaseService
    {
        private static readonly string DbName = "optica_pro.db3";

        // RUTA SEGURA (AppData - Donde debe vivir y donde están tus datos a salvo)
        public static readonly string DbPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), DbName);

        // RUTA VIEJA (Carpeta del EXE - Donde vivía antes)
        private static readonly string LegacyDbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, DbName);

        private static SQLiteConnection _connection;

        public static void Initialize()
        {
            if (_connection != null) return;

            // 1. OPERACIÓN RESCATE: Recuperar datos de versión anterior si existen
            try { RescueLegacyDatabase(); } catch { }

            try
            {
                // 2. Asegurar directorio
                var dir = Path.GetDirectoryName(DbPath);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

                // 3. Conectar
                var options = new SQLiteConnectionString(DbPath, true, key: null);
                _connection = new SQLiteConnection(options);

                // 4. Crear tablas y Migrar (RECONSTRUCCIÓN AUTOMÁTICA SEGURA)
                CreateAndMigrateTable<Patient>();
                CreateAndMigrateTable<Order>();
                CreateAndMigrateTable<Product>();
                CreateAndMigrateTable<ClinicalExam>();
                CreateAndMigrateTable<Appointment>();
                CreateAndMigrateTable<AppUser>();
                CreateAndMigrateTable<ActivationModel>();
                CreateAndMigrateTable<CertificateData>();

                // Tablas de laboratorios y proveedores
                CreateAndMigrateTable<Laboratory>();

                // ¡AQUÍ ESTÁ LA LÍNEA QUE FALTABA! -> Para el catálogo y precios
                CreateAndMigrateTable<SupplierItem>();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error Crítico BD: {ex.Message}");
                // Evitamos lanzar una excepción que cierre la app de golpe
            }
        }

        private static void RescueLegacyDatabase()
        {
            if (!File.Exists(DbPath) && File.Exists(LegacyDbPath))
            {
                System.Diagnostics.Debug.WriteLine("Recuperando base de datos antigua...");
                File.Copy(LegacyDbPath, DbPath, overwrite: true);
            }
        }

        private static void CreateAndMigrateTable<T>()
        {
            try
            {
                _connection.CreateTable<T>();

                var tableMapping = _connection.GetMapping(typeof(T));
                var existingCols = _connection.GetTableInfo(tableMapping.TableName);

                foreach (var prop in tableMapping.Columns)
                {
                    if (!existingCols.Any(c => c.Name.Equals(prop.Name, StringComparison.OrdinalIgnoreCase)))
                    {
                        try
                        {
                            var command = $"ALTER TABLE \"{tableMapping.TableName}\" ADD COLUMN \"{prop.Name}\" {GetSqlType(prop.ColumnType)}";
                            _connection.Execute(command);
                            System.Diagnostics.Debug.WriteLine($"Migración: Columna '{prop.Name}' añadida a '{tableMapping.TableName}'");
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"No se pudo añadir columna {prop.Name}: {ex.Message}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error migrando tabla {typeof(T).Name}: {ex.Message}");
            }
        }

        private static string GetSqlType(Type type)
        {
            if (type == typeof(string)) return "TEXT";
            if (type == typeof(int) || type == typeof(bool) || type.IsEnum) return "INTEGER";
            if (type == typeof(DateTime)) return "BIGINT";
            if (type == typeof(float) || type == typeof(double)) return "FLOAT";
            if (type == typeof(decimal)) return "DECIMAL";
            return "TEXT";
        }

        public static SQLiteConnection GetConnection()
        {
            if (_connection == null) Initialize();
            return _connection;
        }

        public static void CloseConnection()
        {
            if (_connection != null)
            {
                _connection.Close();
                _connection = null;
            }
        }
    }
}