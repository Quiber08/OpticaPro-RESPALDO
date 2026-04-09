using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.Web.WebView2.Core;
using OpticaPro.Services;
using OpticaPro.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Windows.UI;
using System.IO;

namespace OpticaPro.Views
{
    // ==========================================
    // 1. MODELOS AUXILIARES
    // ==========================================
    public class OrderNotificationItem
    {
        public Patient Patient { get; set; }
        public Order Order { get; set; }

        public string PatientName => Patient?.FullName ?? "Desconocido";
        public string OrderDetails => $"{Order?.FrameModel} • {Order?.Status}";
        public string Status => Order?.Status;

        public SolidColorBrush StatusBg
        {
            get
            {
                var s = Status?.ToLower() ?? "";
                if (s.Contains("listo") || s.Contains("terminado") || s.Contains("entregar"))
                    return new SolidColorBrush(Color.FromArgb(255, 220, 255, 220));
                if (s.Contains("proceso") || s.Contains("taller"))
                    return new SolidColorBrush(Color.FromArgb(255, 220, 240, 255));
                return new SolidColorBrush(Color.FromArgb(255, 255, 240, 220));
            }
        }

        public SolidColorBrush StatusFg
        {
            get
            {
                var s = Status?.ToLower() ?? "";
                if (s.Contains("listo") || s.Contains("terminado") || s.Contains("entregar"))
                    return new SolidColorBrush(Color.FromArgb(255, 0, 100, 0));
                if (s.Contains("proceso") || s.Contains("taller"))
                    return new SolidColorBrush(Color.FromArgb(255, 0, 50, 150));
                return new SolidColorBrush(Color.FromArgb(255, 150, 80, 0));
            }
        }
    }

    public class PromoQueueItem : INotifyPropertyChanged
    {
        public Patient Patient { get; set; }
        public string Message { get; set; }
        public string DisplayName => Patient?.FullName;

        private bool _isProcessed;
        public bool IsProcessed
        {
            get => _isProcessed;
            set
            {
                _isProcessed = value;
                OnPropertyChanged(nameof(IsProcessed));
                OnPropertyChanged(nameof(IsPending));
            }
        }

        private bool _isSent;
        public bool IsSent
        {
            get => _isSent;
            set
            {
                _isSent = value;
                OnPropertyChanged(nameof(IsSent));
            }
        }

        public bool IsPending => !_isProcessed;

        private string _statusText = "En espera";
        public string StatusText
        {
            get => _statusText;
            set
            {
                _statusText = value;
                OnPropertyChanged(nameof(StatusText));
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged(string p) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(p));
    }

    // ==========================================
    // 2. CLASE PRINCIPAL DE LA VENTANA
    // ==========================================
    public sealed partial class MarketingWindow : Window
    {
        private ObservableCollection<OrderNotificationItem> _notificationItems = new();
        private ObservableCollection<PromoQueueItem> _promoQueue = new();
        private List<Patient> _allPatients;

        private bool _isProcessingQueue = false;
        private bool _isWindowClosed = false;
        private bool _isWebViewReady = false;
        private bool _hasLoadedData = false;

        private string _selectedImagePath = null;

        public MarketingWindow()
        {
            this.InitializeComponent();

            this.Closed += (s, e) =>
            {
                _isWindowClosed = true;
                _isProcessingQueue = false;
                App.MarketingWindowInstance = null;
                try { WppBrowser?.Close(); } catch { }
            };

            ListReadyOrders.ItemsSource = _notificationItems;
            ListPromoQueue.ItemsSource = _promoQueue;

            this.Activated += MarketingWindow_Activated;
        }

        private async void MarketingWindow_Activated(object sender, WindowActivatedEventArgs args)
        {
            if (_hasLoadedData) return;
            _hasLoadedData = true;

            // Cargar la plantilla guardada en SQLite para Retiros
            string savedPickupTemplate = SettingsService.Current.PickupMsgTemplate;
            if (string.IsNullOrEmpty(savedPickupTemplate))
            {
                savedPickupTemplate = "Hola {Nombre}, le saludamos de ÓpticaPro. Sus lentes están listos para retiro. ¡Le esperamos!";
            }
            TxtPickupMsg.Text = savedPickupTemplate;

            TxtPromoMsg.Text = "Hola {Nombre}, tenemos descuento ";

            await InitializeWebViewSafe();
            LoadData();
        }

        // --- NUEVO MÉTODO PARA GUARDAR LA PLANTILLA ---
        private void BtnSavePickupMsg_Click(object sender, RoutedEventArgs e)
        {
            SettingsService.Current.PickupMsgTemplate = TxtPickupMsg.Text;
            SettingsService.Save();
            TxtStatus.Text = "✅ Plantilla de retiro guardada correctamente.";
        }

        private void BtnRefresh_Click(object sender, RoutedEventArgs e) => LoadData();

        private void LoadData()
        {
            try
            {
                TxtStatus.Text = "Leyendo pacientes y pedidos...";
                var patients = PatientRepository.GetAllPatients();
                var orders = PatientRepository.GetAllOrders();

                if (patients == null)
                {
                    TxtStatus.Text = "Error: Base de datos devolvió nulo.";
                    _allPatients = new List<Patient>();
                }
                else
                {
                    foreach (var p in patients)
                    {
                        if (p.OrderHistory == null) p.OrderHistory = new List<Order>();
                        if (orders != null)
                        {
                            var susPedidos = orders.Where(o => o.PatientId == p.Id.ToString()).ToList();
                            p.OrderHistory.AddRange(susPedidos);
                        }
                    }
                    _allPatients = patients;
                    RefreshNotificationList();
                }
            }
            catch (Exception ex)
            {
                TxtStatus.Text = $"Error BD: {ex.Message}";
                _allPatients = new List<Patient>();
            }
        }

        private void RefreshNotificationList()
        {
            if (_allPatients == null) return;
            _notificationItems.Clear();

            string filter = TxtSearchReady.Text?.ToLower() ?? "";
            int mode = CmbStatusFilter.SelectedIndex;
            int count = 0;

            foreach (var p in _allPatients)
            {
                if (p.OrderHistory == null) continue;

                foreach (var o in p.OrderHistory)
                {
                    bool match = false;
                    string s = o.Status?.ToLower() ?? "";

                    if (mode == 0) match = !s.Contains("entregado");
                    if (mode == 1) match = s.Contains("listo") || s.Contains("terminado");
                    if (mode == 2) match = s.Contains("proceso") || s.Contains("taller");

                    bool textMatch = string.IsNullOrEmpty(filter) ||
                                     (p.FullName != null && p.FullName.ToLower().Contains(filter)) ||
                                     (p.Dni != null && p.Dni.Contains(filter));

                    if (match && textMatch)
                    {
                        _notificationItems.Add(new OrderNotificationItem { Patient = p, Order = o });
                        count++;
                    }
                }
            }
            TxtStatus.Text = $"Datos cargados: {count} órdenes encontradas.";
        }

        private void FilterChanged(object sender, object e) => RefreshNotificationList();

        private async Task InitializeWebViewSafe()
        {
            try
            {
                if (WppBrowser != null && !_isWebViewReady)
                {
                    TxtStatus.Text = "Iniciando motor Web...";

                    string userDataFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OpticaPro_WebView2");

                    var env = await CoreWebView2Environment.CreateWithOptionsAsync(null, userDataFolder, null);

                    await WppBrowser.EnsureCoreWebView2Async(env);

                    if (WppBrowser.Source == null || !WppBrowser.Source.ToString().Contains("web.whatsapp.com"))
                    {
                        WppBrowser.Source = new Uri("https://web.whatsapp.com");
                    }

                    _isWebViewReady = true;
                    TxtStatus.Text = "Sistema listo. Escanea QR si es necesario.";
                }
            }
            catch (Exception ex)
            {
                TxtStatus.Text = "Error WebView2: " + ex.Message;
            }
        }

        private void BtnToggleBrowser_Click(object sender, RoutedEventArgs e)
        {
            if (BrowserContainer.Visibility == Visibility.Collapsed)
            {
                BrowserContainer.Visibility = Visibility.Visible;
            }
            else
            {
                BrowserContainer.Visibility = Visibility.Collapsed;
            }
        }

        // =========================================================
        // 3. ENVÍO DESDE OTRAS VENTANAS
        // =========================================================
        public async Task EnviarMensajeDesdeOrders(string telefono, string mensaje, string filePath = null)
        {
            if (!_isWebViewReady)
            {
                TxtStatus.Text = "Iniciando motor en segundo plano...";
                await InitializeWebViewSafe();
                await Task.Delay(4000);
            }
            await SendMessageInternal(telefono, mensaje, false, filePath);
        }

        // ==========================================
        // 4. LÓGICA DE AUTOMATIZACIÓN (NÚCLEO)
        // ==========================================

        private async Task<bool> SendMessageInternal(string phone, string message, bool useAttachedImage, string documentPath = null)
        {
            if (_isWindowClosed || !_isWebViewReady || WppBrowser?.CoreWebView2 == null)
            {
                TxtStatus.Text = "⚠️ Navegador no listo.";
                return false;
            }

            TxtStatus.Text = $"⏳ Conectando con {phone}...";

            try
            {
                // AQUI LLAMAMOS A LA NUEVA FUNCIÓN INTERNACIONAL EN VEZ DE LA LÓGICA MANUAL
                string cleanPhone = WhatsAppService.FormatInternationalNumber(phone);
                if (string.IsNullOrEmpty(cleanPhone))
                {
                    TxtStatus.Text = "⚠️ Número de teléfono inválido.";
                    return false;
                }

                bool hasImage = useAttachedImage && !string.IsNullOrEmpty(_selectedImagePath);

                if (!WppBrowser.Source.ToString().Contains("web.whatsapp.com"))
                {
                    WppBrowser.Source = new Uri("https://web.whatsapp.com");
                    await Task.Delay(8000);
                }

                string url = $"https://web.whatsapp.com/send?phone={cleanPhone}&text={Uri.EscapeDataString(message)}";

                string navigateScript = $@"
                    (function() {{
                        var link = document.createElement('a');
                        link.href = '{url}';
                        link.style.display = 'none';
                        document.body.appendChild(link);
                        link.click();
                        document.body.removeChild(link);
                        return 'NAVIGATED';
                    }})();";

                await WppBrowser.ExecuteScriptAsync(navigateScript);

                TxtStatus.Text = "⏳ Cargando chat (esperando a WhatsApp)...";

                bool isChatReady = false;
                for (int i = 0; i < 40; i++)
                {
                    if (_isWindowClosed) return false;
                    await Task.Delay(500);

                    string checkScript = @"
                        (function() {
                            var invalid = document.querySelector('div[data-animate-modal-popup=""true""]');
                            if (invalid && invalid.innerText.includes('inválido')) return 'INVALID';
                            
                            var box = document.querySelector('div[contenteditable=""true""]');
                            if (box) return 'READY';
                            
                            return 'WAIT';
                        })();";

                    string res = await WppBrowser.ExecuteScriptAsync(checkScript);

                    if (res != null && res.Contains("INVALID"))
                    {
                        await WppBrowser.ExecuteScriptAsync("try{ document.querySelector('div[data-animate-modal-popup=\"true\"] div[role=\"button\"]').click(); }catch(e){}");
                        TxtStatus.Text = "⚠️ Número sin WhatsApp.";
                        return false;
                    }
                    else if (res != null && res.Contains("READY"))
                    {
                        isChatReady = true;
                        break;
                    }
                }

                if (!isChatReady)
                {
                    TxtStatus.Text = "⚠️ El chat tardó demasiado en cargar.";
                    return false;
                }

                await Task.Delay(1000);

                if (!string.IsNullOrEmpty(documentPath) && File.Exists(documentPath))
                {
                    TxtStatus.Text = "⏳ Adjuntando PDF y enviando...";
                    return await InjectDocumentScript(documentPath);
                }
                else if (hasImage && !_isWindowClosed)
                {
                    TxtStatus.Text = "⏳ Adjuntando imagen y enviando...";
                    return await InjectImageNativeCaptionScript(_selectedImagePath);
                }
                else
                {
                    return await InjectClickScript();
                }
            }
            catch (Exception ex)
            {
                TxtStatus.Text = $"❌ Error: {ex.Message}";
                return false;
            }
        }

        private async Task<bool> InjectDocumentScript(string filePath)
        {
            try
            {
                string base64File = Convert.ToBase64String(System.IO.File.ReadAllBytes(filePath));
                string fileName = Path.GetFileName(filePath);
                string mimeType = "application/pdf";

                string pasteScript = $@"
                    (async function() {{
                        try {{
                            const base64 = 'data:{mimeType};base64,{base64File}';
                            const res = await fetch(base64);
                            const blob = await res.blob();
                            const file = new File([blob], '{fileName}', {{ type: '{mimeType}' }});
                            const dataTransfer = new DataTransfer();
                            dataTransfer.items.add(file);

                            const editables = document.querySelectorAll('div[contenteditable=""true""]');
                            if (editables.length > 0) {{
                                const mainInput = editables[editables.length - 1];
                                mainInput.focus();
                                mainInput.dispatchEvent(new ClipboardEvent('paste', {{
                                    clipboardData: dataTransfer,
                                    bubbles: true,
                                    cancelable: true
                                }}));
                            }}
                        }} catch (e) {{}}
                    }})();
                ";

                await WppBrowser.ExecuteScriptAsync(pasteScript);

                TxtStatus.Text = "⏳ Procesando archivo adjunto (esperando 8s)...";
                await Task.Delay(8000);

                string clickScript = @"
                    (function() {
                        var btn = document.querySelector('span[data-icon=""send""]');
                        if (!btn) btn = document.querySelector('span[data-icon=""wds-ic-send-filled""]');
                        if (!btn) btn = document.querySelector('button[aria-label=""Send""]');
                        if (!btn) btn = document.querySelector('button[aria-label=""Enviar""]');
                        
                        if (!btn) btn = document.querySelector('div[aria-label=""Enviar""]');
                        if (!btn) btn = document.querySelector('div[aria-label=""Send""]');
                        
                        if (btn) {
                            var clickable = btn.closest('div[role=""button""]') || btn.closest('button') || btn;
                            if (clickable) {
                                clickable.click();
                                return 'EXITO';
                            }
                        }
                        return 'NO_ENCONTRADO';
                    })();
                ";

                for (int i = 0; i < 20; i++)
                {
                    if (_isWindowClosed) return false;

                    string result = await WppBrowser.ExecuteScriptAsync(clickScript);

                    if (result != null && result.Contains("EXITO"))
                    {
                        await Task.Delay(1500);
                        TxtStatus.Text = "✅ PDF y mensaje enviados con éxito.";
                        return true;
                    }

                    await Task.Delay(500);
                }

                TxtStatus.Text = "❌ No se pudo confirmar el envío del PDF.";
                return false;
            }
            catch (Exception)
            {
                TxtStatus.Text = "❌ Error crítico adjuntando el PDF.";
                return false;
            }
        }

        private async Task<bool> InjectClickScript()
        {
            if (_isWindowClosed) return false;

            string jsCode = @"
                (function() {
                    var btn = document.querySelector('span[data-icon=""send""]');
                    if (!btn) btn = document.querySelector('span[data-icon=""wds-ic-send-filled""]');
                    if (!btn) btn = document.querySelector('button[aria-label=""Send""]');
                    if (!btn) btn = document.querySelector('button[aria-label=""Enviar""]');

                    if (btn) {
                        var clickable = btn.closest('button') || btn.closest('div[role=""button""]');
                        if (clickable) {
                            clickable.click();
                            return 'EXITO';
                        }
                    }
                    return 'NO_ENCONTRADO';
                })();
            ";

            for (int intentos = 0; intentos < 20; intentos++)
            {
                if (_isWindowClosed) return false;
                try
                {
                    string result = await WppBrowser.ExecuteScriptAsync(jsCode);
                    if (result != null && result.Contains("EXITO"))
                    {
                        TxtStatus.Text = "✅ Mensaje enviado.";
                        return true;
                    }
                }
                catch { }
                await Task.Delay(500);
            }
            TxtStatus.Text = "❌ Botón de enviar texto no encontrado.";
            return false;
        }

        private async Task<bool> InjectImageNativeCaptionScript(string imagePath)
        {
            try
            {
                string base64Image = Convert.ToBase64String(System.IO.File.ReadAllBytes(imagePath));
                string mimeType = imagePath.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ? "image/png" : "image/jpeg";

                string pasteScript = $@"
                    (async function() {{
                        try {{
                            const base64 = 'data:{mimeType};base64,{base64Image}';
                            const res = await fetch(base64);
                            const blob = await res.blob();
                            const file = new File([blob], 'promocion.jpg', {{ type: '{mimeType}' }});
                            const dataTransfer = new DataTransfer();
                            dataTransfer.items.add(file);

                            const editables = document.querySelectorAll('div[contenteditable=""true""]');
                            if (editables.length > 0) {{
                                const mainInput = editables[editables.length - 1];
                                mainInput.focus();
                                mainInput.dispatchEvent(new ClipboardEvent('paste', {{
                                    clipboardData: dataTransfer,
                                    bubbles: true,
                                    cancelable: true
                                }}));
                            }}
                        }} catch (e) {{}}
                    }})();
                ";

                await WppBrowser.ExecuteScriptAsync(pasteScript);
                await Task.Delay(2500);

                string clickScript = @"
                    (function() {
                        var btn = document.querySelector('span[data-icon=""send""]');
                        if (!btn) btn = document.querySelector('span[data-icon=""wds-ic-send-filled""]');
                        if (!btn) btn = document.querySelector('button[aria-label=""Send""]');
                        if (!btn) btn = document.querySelector('button[aria-label=""Enviar""]');
                        
                        if (btn) {
                            var clickable = btn.closest('button') || btn.closest('div[role=""button""]');
                            if (clickable) {
                                clickable.click();
                                return 'EXITO';
                            }
                        }
                        return 'NO_ENCONTRADO';
                    })();
                ";

                for (int i = 0; i < 20; i++)
                {
                    if (_isWindowClosed) return false;

                    string result = await WppBrowser.ExecuteScriptAsync(clickScript);

                    if (result != null && result.Contains("EXITO"))
                    {
                        await Task.Delay(1500);
                        TxtStatus.Text = "✅ Foto y texto enviados en un solo bloque.";
                        return true;
                    }

                    await Task.Delay(500);
                }

                TxtStatus.Text = "❌ No se pudo confirmar el envío de la foto.";
                return false;
            }
            catch (Exception)
            {
                TxtStatus.Text = "❌ Error crítico con la inyección de la imagen.";
                return false;
            }
        }

        // ==========================================
        // 5. LÓGICA DE SELECCIÓN DE IMÁGENES
        // ==========================================

        private async void BtnSelectImage_Click(object sender, RoutedEventArgs e)
        {
            var picker = new Windows.Storage.Pickers.FileOpenPicker();
            var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
            WinRT.Interop.InitializeWithWindow.Initialize(picker, hwnd);

            picker.ViewMode = Windows.Storage.Pickers.PickerViewMode.Thumbnail;
            picker.FileTypeFilter.Add(".jpg");
            picker.FileTypeFilter.Add(".jpeg");
            picker.FileTypeFilter.Add(".png");

            var file = await picker.PickSingleFileAsync();
            if (file != null)
            {
                _selectedImagePath = file.Path;
                TxtImagePath.Text = file.Name;
                BtnClearImage.Visibility = Visibility.Visible;
            }
        }

        private void BtnClearImage_Click(object sender, RoutedEventArgs e)
        {
            _selectedImagePath = null;
            TxtImagePath.Text = "Ninguna imagen seleccionada";
            BtnClearImage.Visibility = Visibility.Collapsed;
        }

        // ==========================================
        // 6. LÓGICA DE COLA MASIVA
        // ==========================================

        private void BtnPrepare_Click(object sender, RoutedEventArgs e)
        {
            _promoQueue.Clear();
            string msg = TxtPromoMsg.Text;

            if (string.IsNullOrWhiteSpace(msg) || _allPatients == null)
            {
                TxtStatus.Text = "⚠️ Escribe un mensaje o carga pacientes primero.";
                return;
            }

            foreach (var p in _allPatients)
            {
                if (!string.IsNullOrEmpty(p.Phone) && p.Phone.Length >= 9)
                {
                    _promoQueue.Add(new PromoQueueItem
                    {
                        Patient = p,
                        Message = msg.Replace("{Nombre}", p.FullName),
                        IsProcessed = false,
                        IsSent = false
                    });
                }
            }
            TxtStatus.Text = $"Lista preparada: {_promoQueue.Count} destinatarios.";
        }

        private async void BtnStartMass_Click(object sender, RoutedEventArgs e)
        {
            if (_promoQueue.Count == 0) return;

            if (_isProcessingQueue)
            {
                _isProcessingQueue = false;
                TxtStatus.Text = "⏸️ Campaña Pausada.";
                PromoProgress.IsIndeterminate = false;
                return;
            }

            _isProcessingQueue = true;
            PromoProgress.IsIndeterminate = true;
            TxtStatus.Text = "🚀 Iniciando campaña...";

            await ProcessQueueAsync();
        }

        private async Task ProcessQueueAsync()
        {
            while (_isProcessingQueue && !_isWindowClosed)
            {
                var next = _promoQueue.FirstOrDefault(x => x.IsPending);

                if (next == null)
                {
                    _isProcessingQueue = false;
                    PromoProgress.IsIndeterminate = false;
                    TxtStatus.Text = "🎉 Campaña finalizada con éxito.";
                    break;
                }

                ListPromoQueue.ScrollIntoView(next);
                next.StatusText = "--> Procesando...";

                int delay = new Random().Next(4000, 7000);
                TxtStatus.Text = $"⏳ Esperando {delay / 1000}s...";
                await Task.Delay(delay);

                if (!_isProcessingQueue || _isWindowClosed) break;

                bool result = await SendMessageInternal(next.Patient.Phone, next.Message, true);

                next.IsSent = result;
                next.IsProcessed = true;
                next.StatusText = result ? "Enviado" : "Error";
            }
        }

        // =======================================================
        // ENVÍO DE RECORDATORIO (USANDO LA PLANTILLA VISUAL)
        // =======================================================
        private async void BtnNotify_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is OrderNotificationItem item)
            {
                // Tomamos directamente el texto de la caja visual de la pantalla
                string mensajeBase = TxtPickupMsg.Text;

                // Reemplazamos el comodín por el nombre de este cliente
                string mensajeFinal = mensajeBase.Replace("{Nombre}", item.PatientName);

                // Enviamos silenciosamente
                bool ok = await SendMessageInternal(item.Patient.Phone, mensajeFinal, false);
                if (ok) TxtStatus.Text = "✅ Recordatorio de retiro enviado.";
            }
        }

        private async void BtnSendOne_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is PromoQueueItem item)
            {
                item.StatusText = "--> Procesando...";
                bool ok = await SendMessageInternal(item.Patient.Phone, item.Message, true);

                item.IsSent = ok;
                item.IsProcessed = true;
                item.StatusText = ok ? "Enviado" : "Error";
            }
        }
    }
}