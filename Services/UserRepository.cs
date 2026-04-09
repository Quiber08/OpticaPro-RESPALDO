using OpticaPro.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace OpticaPro.Services
{
    public static class UserRepository
    {
        // Constructor estático: Se ejecuta una sola vez al iniciar la aplicación
        static UserRepository()
        {
            Initialize();
        }

        private static void Initialize()
        {
            var db = DatabaseService.GetConnection();

            // 1. Asegura que la tabla exista
            db.CreateTable<AppUser>();

            // 2. --- CORRECCIÓN DE RAÍZ: MIGRACIÓN FORZADA ---
            // Verificamos si la columna 'ProfileImagePath' existe. Si no, la creamos.
            try
            {
                var tableInfo = db.GetTableInfo("AppUser");
                bool colExists = tableInfo.Any(c => c.Name.Equals("ProfileImagePath", StringComparison.OrdinalIgnoreCase));

                if (!colExists)
                {
                    db.Execute("ALTER TABLE AppUser ADD COLUMN ProfileImagePath TEXT");
                    System.Diagnostics.Debug.WriteLine("MIGRACIÓN ÉXITOSA: Columna ProfileImagePath agregada.");
                }
            }
            catch (Exception ex)
            {
                // Si falla es probable que ya exista o la tabla esté bloqueada, solo registramos el aviso
                System.Diagnostics.Debug.WriteLine($"Aviso de migración: {ex.Message}");
            }
        }

        public static List<AppUser> GetAllUsers()
        {
            var db = DatabaseService.GetConnection();
            return db.Table<AppUser>().ToList();
        }

        public static AppUser GetUserByUsername(string username)
        {
            var db = DatabaseService.GetConnection();
            return db.Table<AppUser>().FirstOrDefault(u => u.Username == username);
        }

        public static List<AppUser> GetUsersByRole(string role)
        {
            var db = DatabaseService.GetConnection();
            return db.Table<AppUser>().Where(u => u.Role == role).ToList();
        }

        public static void AddUser(AppUser user)
        {
            var db = DatabaseService.GetConnection();
            db.Insert(user);
        }

        public static void UpdateUser(AppUser user)
        {
            var db = DatabaseService.GetConnection();
            db.Update(user);
        }

        public static void DeleteUser(int id)
        {
            var db = DatabaseService.GetConnection();
            db.Delete<AppUser>(id);
        }
    }
}