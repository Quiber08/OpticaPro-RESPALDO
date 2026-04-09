using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media; // Importante para colores
using Microsoft.UI; // Importante para Colors.Red
using OpticaPro.Views;
using OpticaPro.Services;
using System;
using System.Threading.Tasks;

namespace OpticaPro
{
    public partial class App : Application
    {
        public static Window m_window;
        public static MarketingWindow MarketingWindowInstance { get; set; }

        public App()
        {
            this.InitializeComponent();
            this.UnhandledException += App_UnhandledException;
        }

        private void App_UnhandledException(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs e)
        {
            e.Handled = true;
            // Intentamos mostrar el error fatal si ocurre fuera del inicio normal
            ShowFatalError("ERROR NO CONTROLADO", e.Exception);
        }

        protected override async void OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs args)
        {
            try
            {
                // 1. INICIALIZAR BASE DE DATOS (Incluye rescate de datos viejos)
                DatabaseService.Initialize();

                // 2. INICIALIZAR CONFIGURACIÓN (Ahora es seguro llamarlo aquí)
                SettingsService.Initialize();

                // 3. INICIALIZAR NUBE (Opcional, en try para que no bloquee si no hay internet)
                try
                {
                    await SupabaseService.InitializeAsync();
                }
                catch { }

                // 4. ABRIR LOGIN (Solo si todo lo anterior funcionó)
                m_window = new LoginWindow();
                m_window.Activate();
            }
            catch (Exception ex)
            {
                // SI ALGO FALLA, MOSTRAMOS LA PANTALLA ROJA
                ShowFatalError("NO SE PUDO INICIAR EL SISTEMA", ex);
            }
        }

        // Método para construir una pantalla de error SIN usar XAML externo (para que no falle nunca)
        private void ShowFatalError(string title, Exception ex)
        {
            if (m_window == null) m_window = new Window();

            m_window.Title = "Error Fatal - OpticaPro";

            var grid = new Grid();
            grid.Background = new SolidColorBrush(Colors.DarkRed); // Fondo Rojo Oscuro
            grid.Padding = new Thickness(20);

            var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };

            var titleBlock = new TextBlock
            {
                Text = title,
                FontSize = 28,
                FontWeight = Microsoft.UI.Text.FontWeights.Bold,
                Foreground = new SolidColorBrush(Colors.White),
                Margin = new Thickness(0, 0, 0, 20)
            };

            var msgBlock = new TextBlock
            {
                Text = $"Error: {ex.Message}\n\nUbicación BD: {DatabaseService.DbPath}",
                FontSize = 16,
                Foreground = new SolidColorBrush(Colors.White),
                TextWrapping = TextWrapping.Wrap
            };

            // Sugerencia de solución para el cliente
            var helpBlock = new TextBlock
            {
                Text = "\nPosible solución: Instalar 'Visual C++ Redistributable' si es la primera vez que se ejecuta.",
                FontSize = 14,
                Foreground = new SolidColorBrush(Colors.Yellow),
                Margin = new Thickness(0, 20, 0, 0)
            };

            stack.Children.Add(titleBlock);
            stack.Children.Add(msgBlock);
            stack.Children.Add(helpBlock);

            grid.Children.Add(stack);
            m_window.Content = grid;
            m_window.Activate();
        }
    }
}