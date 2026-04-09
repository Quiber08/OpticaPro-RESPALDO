using SQLite;
using System;

namespace OpticaPro.Models
{
    public class AppUser
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        [Unique]
        public string Username { get; set; }
        public string Password { get; set; } // En producción idealmente usar hash
        public string FullName { get; set; }
        public string Role { get; set; }     // "Admin", "Optometrista", "Vendedor"
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // --- NUEVO CAMPO PARA LA FOTO ---
        public string ProfileImagePath { get; set; }

        // Propiedad auxiliar para la UI (Devuelve iniciales si no hay foto)
        [Ignore]
        public string Initials
        {
            get
            {
                if (string.IsNullOrEmpty(FullName)) return "U";
                var parts = FullName.Split(' ');
                if (parts.Length > 1)
                    return $"{parts[0][0]}{parts[1][0]}".ToUpper();
                return parts[0].Substring(0, 1).ToUpper();
            }
        }
    }
}