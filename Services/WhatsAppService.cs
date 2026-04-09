using System;
using System.Linq;
using System.Threading.Tasks;

namespace OpticaPro.Services
{
    public static class WhatsAppService
    {
        // Nueva función universal para formatear teléfonos
        public static string FormatInternationalNumber(string phoneNumber, string defaultPrefix = "593")
        {
            if (string.IsNullOrWhiteSpace(phoneNumber)) return "";

            // Revisar si el usuario incluyó explícitamente el código de país
            bool hasInternationalPlus = phoneNumber.TrimStart().StartsWith("+");

            // Limpiar todo menos los números
            string cleanNumber = new string(phoneNumber.Where(char.IsDigit).ToArray());

            if (string.IsNullOrEmpty(cleanNumber)) return "";

            // Si ya era internacional, simplemente devolvemos los números (WhatsApp web no necesita el signo +)
            if (hasInternationalPlus)
            {
                return cleanNumber;
            }

            // Si es un número local, normalmente empiezan con 0 (Ej: 099 en Ecuador, 011 en Argentina)
            // Le quitamos todos los ceros iniciales antes de ponerle el código de país
            cleanNumber = cleanNumber.TrimStart('0');

            // Añadimos el prefijo del país por defecto
            return defaultPrefix + cleanNumber;
        }

        public static async Task<bool> SendMessageAsync(string phoneNumber, string message, string filePath = null)
        {
            if (string.IsNullOrWhiteSpace(phoneNumber)) return false;

            // Usar la nueva función de formateo
            string finalNumber = FormatInternationalNumber(phoneNumber);

            // --- REDIRECCIÓN AL MÓDULO DE MARKETING INTERNO ---
            if (MainWindow.Current != null)
            {
                MainWindow.Current.DispatcherQueue.TryEnqueue(async () =>
                {
                    // Llama a la función puente en MainWindow pasando la ruta del PDF
                    await MainWindow.Current.OpenMarketingAndSend(finalNumber, message, filePath);
                });
                return true;
            }

            return false;
        }
    }
}