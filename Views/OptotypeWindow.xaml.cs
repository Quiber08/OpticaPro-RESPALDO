using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.UI;
using System;
using System.Collections.Generic;
using System.Numerics;
using WinRT.Interop;

namespace OpticaPro.Views
{
    public class OptotypeChar
    {
        public string Character { get; set; }
        public int Angle { get; set; }
    }

    public sealed partial class OptotypeWindow : Window
    {
        private readonly List<string> _acuities = new List<string>
        {
            "20/200", "20/100", "20/70", "20/50", "20/40", "20/30", "20/25", "20/20", "20/15", "20/10"
        };

        // 6 METROS
        private readonly double[] _sizes6m = { 600, 300, 210, 150, 120, 90, 75, 60, 45, 30 };
        // 3 METROS
        private readonly double[] _sizes3m = { 300, 150, 105, 75, 60, 45, 37.5, 30, 22.5, 15 };

        private int _currentIndex = 0;
        private readonly Random _random = new Random();
        private string _mode = "Letras";
        private bool _isSingleCharMode = false;

        // Bloqueo de seguridad
        private bool _isInitialized = false;

        public OptotypeWindow()
        {
            this.InitializeComponent();

            if (this.Content is FrameworkElement rootElement)
            {
                rootElement.KeyDown += OnKeyDown;
                rootElement.Loaded += (s, e) => rootElement.Focus(FocusState.Programmatic);
            }

            try
            {
                if (GetAppWindow().Presenter is OverlappedPresenter presenter)
                {
                    presenter.Maximize();
                }
            }
            catch { }

            _isInitialized = true;
            UpdateDisplay();
        }

        private AppWindow GetAppWindow()
        {
            IntPtr hWnd = WindowNative.GetWindowHandle(this);
            Microsoft.UI.WindowId windowId = Microsoft.UI.Win32Interop.GetWindowIdFromWindow(hWnd);
            return AppWindow.GetFromWindowId(windowId);
        }

        // ========================================================
        // LÓGICA DE VISUALIZACIÓN Y NAVEGACIÓN
        // ========================================================

        private void UpdateDisplay()
        {
            if (!_isInitialized) return;
            if (MainViewbox == null || CmbDistance == null || LblFloatingAcuity == null || TglSingleChar == null) return;

            string currentAcuityText = _mode == "Daltonismo" ? "TEST COLOR" : _acuities[_currentIndex];
            LblFloatingAcuity.Text = currentAcuityText;

            HighlightActiveAcuityButton();

            if (_mode == "Daltonismo")
            {
                MainViewbox.Visibility = Visibility.Collapsed;
                if (IshiharaViewbox != null) IshiharaViewbox.Visibility = Visibility.Visible;
                TglSingleChar.IsEnabled = false;
            }
            else
            {
                MainViewbox.Visibility = Visibility.Visible;
                if (IshiharaViewbox != null) IshiharaViewbox.Visibility = Visibility.Collapsed;
                TglSingleChar.IsEnabled = true;

                double[] currentSizes = (CmbDistance.SelectedIndex == 0) ? _sizes6m : _sizes3m;

                if (_currentIndex < currentSizes.Length)
                {
                    MainViewbox.Height = currentSizes[_currentIndex];
                    MainViewbox.Margin = new Thickness(0);
                }
            }

            GenerateRandomContent();
        }

        private void GenerateRandomContent()
        {
            if (!_isInitialized) return;

            if (_mode == "Daltonismo")
            {
                GenerateIshiharaTest();
                return;
            }

            if (OptotypeList == null) return;

            int count = 1;
            if (!_isSingleCharMode)
            {
                if (_currentIndex > 2) count = 2;
                if (_currentIndex > 4) count = 3;
                if (_currentIndex > 6) count = 4;
                if (_currentIndex > 8) count = 5;
            }

            var items = new List<OptotypeChar>();

            if (_mode == "E" || _mode == "E Direccional")
            {
                int[] angles = { 0, 90, 180, 270 };
                for (int i = 0; i < count; i++)
                {
                    items.Add(new OptotypeChar { Character = "E", Angle = angles[_random.Next(angles.Length)] });
                }
            }
            else if (_mode == "Numeros" || _mode == "Números")
            {
                string nums = "35689247";
                for (int i = 0; i < count; i++)
                {
                    items.Add(new OptotypeChar { Character = nums[_random.Next(nums.Length)].ToString(), Angle = 0 });
                }
            }
            else if (_mode == "Figuras")
            {
                string[] shapes = { "●", "■", "★", "♥", "▲" };
                for (int i = 0; i < count; i++)
                {
                    items.Add(new OptotypeChar { Character = shapes[_random.Next(shapes.Length)], Angle = 0 });
                }
            }
            else
            {
                string chars = "CDEFLOPTZHVNRKS";
                for (int i = 0; i < count; i++)
                {
                    items.Add(new OptotypeChar { Character = chars[_random.Next(chars.Length)].ToString(), Angle = 0 });
                }
            }

            OptotypeList.ItemsSource = items;
        }

        // ========================================================
        // INTERACCIONES DEL PANEL CLÍNICO
        // ========================================================

        private void DirectAcuity_Click(object sender, RoutedEventArgs e)
        {
            if (!_isInitialized) return;
            if (sender is Button btn && btn.Tag != null)
            {
                if (int.TryParse(btn.Tag.ToString(), out int newIndex))
                {
                    if (_mode == "Daltonismo")
                    {
                        CmbType.SelectedIndex = 0;
                    }
                    _currentIndex = newIndex;
                    UpdateDisplay();
                }
            }
        }

        private void HighlightActiveAcuityButton()
        {
            if (!_isInitialized || AcuityButtonsGrid == null) return;

            foreach (var child in AcuityButtonsGrid.Children)
            {
                if (child is Button btn && btn.Tag != null)
                {
                    if (btn.Tag.ToString() == _currentIndex.ToString() && _mode != "Daltonismo")
                    {
                        btn.Background = new SolidColorBrush(Color.FromArgb(255, 0, 95, 184));
                        btn.Foreground = new SolidColorBrush(Color.FromArgb(255, 255, 255, 255));
                        btn.FontWeight = Microsoft.UI.Text.FontWeights.Bold;
                    }
                    else
                    {
                        btn.ClearValue(Button.BackgroundProperty);
                        btn.ClearValue(Button.ForegroundProperty);
                        btn.ClearValue(Button.FontWeightProperty);
                    }
                }
            }
        }

        private void TglSingleChar_Toggled(object sender, RoutedEventArgs e)
        {
            if (!_isInitialized) return;
            _isSingleCharMode = TglSingleChar.IsOn;
            GenerateRandomContent();
        }

        // MÉTODO UNIFICADO PARA MOSTRAR/OCULTAR EL PANEL
        private void TogglePanelVisibility()
        {
            if (!_isInitialized) return;
            if (SideControlPanel == null || BtnShowPanel == null) return;

            if (SideControlPanel.Visibility == Visibility.Visible)
            {
                SideControlPanel.Visibility = Visibility.Collapsed;
                BtnShowPanel.Visibility = Visibility.Visible;
            }
            else
            {
                SideControlPanel.Visibility = Visibility.Visible;
                BtnShowPanel.Visibility = Visibility.Collapsed;
            }
        }

        private void BtnHidePanel_Click(object sender, RoutedEventArgs e) => TogglePanelVisibility();
        private void BtnShowPanel_Click(object sender, RoutedEventArgs e) => TogglePanelVisibility();

        private void CmbDistance_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isInitialized) return;
            UpdateDisplay();
        }

        private void CmbType_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_isInitialized) return;
            if (CmbType.SelectedItem is ComboBoxItem item && item.Content != null)
            {
                _mode = item.Content.ToString().Split(' ')[0];
                UpdateDisplay();
            }
        }

        private void TglDuochrome_Toggled(object sender, RoutedEventArgs e)
        {
            if (!_isInitialized || DuochromeLayer == null) return;
            DuochromeLayer.Visibility = TglDuochrome.IsOn ? Visibility.Visible : Visibility.Collapsed;
        }

        private void BtnRandom_Click(object sender, RoutedEventArgs e)
        {
            if (!_isInitialized) return;
            GenerateRandomContent();
        }

        // ========================================================
        // ATAJOS DE TECLADO Y TAMAÑO
        // ========================================================

        private void BtnZoomIn_Click(object sender, RoutedEventArgs e)
        {
            if (!_isInitialized) return;
            if (_mode == "Daltonismo") return;
            if (_currentIndex < _acuities.Count - 1)
            {
                _currentIndex++;
                UpdateDisplay();
            }
        }

        private void BtnZoomOut_Click(object sender, RoutedEventArgs e)
        {
            if (!_isInitialized) return;
            if (_mode == "Daltonismo") return;
            if (_currentIndex > 0)
            {
                _currentIndex--;
                UpdateDisplay();
            }
        }

        private void BtnFullscreen_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (GetAppWindow().Presenter is OverlappedPresenter presenter)
                {
                    if (presenter.State == OverlappedPresenterState.Maximized)
                        presenter.Restore();
                    else
                        presenter.Maximize();
                }
            }
            catch { }
        }

        private void OnKeyDown(object sender, KeyRoutedEventArgs e)
        {
            if (!_isInitialized) return;
            switch (e.Key)
            {
                case Windows.System.VirtualKey.Up:
                    BtnZoomOut_Click(null, null);
                    break;
                case Windows.System.VirtualKey.Down:
                    BtnZoomIn_Click(null, null);
                    break;
                case Windows.System.VirtualKey.Space:
                    GenerateRandomContent();
                    break;
                case Windows.System.VirtualKey.F11:
                    BtnFullscreen_Click(null, null);
                    break;
                case Windows.System.VirtualKey.D:
                    if (TglDuochrome != null) TglDuochrome.IsOn = !TglDuochrome.IsOn;
                    break;
                case Windows.System.VirtualKey.S:
                    if (TglSingleChar != null && TglSingleChar.IsEnabled) TglSingleChar.IsOn = !TglSingleChar.IsOn;
                    break;
                // NUEVO ATAJO: P para Panel
                case Windows.System.VirtualKey.P:
                    TogglePanelVisibility();
                    break;
            }
        }

        // ========================================================
        // ALGORITMO PROCEDURAL TEST DE ISHIHARA DE ALTA DENSIDAD
        // ========================================================
        private void GenerateIshiharaTest()
        {
            if (IshiharaCanvas == null) return;
            IshiharaCanvas.Children.Clear();

            double canvasSize = 600;
            double radius = canvasSize / 2;
            Vector2 center = new Vector2((float)radius, (float)radius);

            string targetText = _random.Next(1, 101).ToString();

            Color[] fgColors = {
                Color.FromArgb(255, 229, 91, 60), Color.FromArgb(255, 242, 122, 51),
                Color.FromArgb(255, 217, 69, 58), Color.FromArgb(255, 240, 101, 67)
            };
            Color[] bgColors = {
                Color.FromArgb(255, 123, 168, 112), Color.FromArgb(255, 91, 143, 96),
                Color.FromArgb(255, 148, 181, 108), Color.FromArgb(255, 166, 196, 122),
                Color.FromArgb(255, 130, 166, 113)
            };

            float maxR = 10f;
            float cellSize = maxR * 2f;
            int gridCols = (int)(canvasSize / cellSize) + 1;
            List<Vector3>[,] grid = new List<Vector3>[gridCols, gridCols];

            for (int i = 0; i < gridCols; i++)
                for (int j = 0; j < gridCols; j++)
                    grid[i, j] = new List<Vector3>();

            int attempts = 0;
            int maxAttempts = 60000;

            while (attempts < maxAttempts)
            {
                attempts++;

                float r = (float)(_random.NextDouble() * 6.0 + 2.5);
                float x = (float)(_random.NextDouble() * (canvasSize - r * 2) + r);
                float y = (float)(_random.NextDouble() * (canvasSize - r * 2) + r);

                Vector2 pos = new Vector2(x, y);

                if (Vector2.Distance(pos, center) > radius - r - 2) continue;

                int cellX = Math.Clamp((int)(x / cellSize), 0, gridCols - 1);
                int cellY = Math.Clamp((int)(y / cellSize), 0, gridCols - 1);

                bool overlap = false;

                int startX = Math.Max(0, cellX - 1);
                int endX = Math.Min(gridCols - 1, cellX + 1);
                int startY = Math.Max(0, cellY - 1);
                int endY = Math.Min(gridCols - 1, cellY + 1);

                for (int cx = startX; cx <= endX; cx++)
                {
                    for (int cy = startY; cy <= endY; cy++)
                    {
                        foreach (var c in grid[cx, cy])
                        {
                            if (Vector2.Distance(pos, new Vector2(c.X, c.Y)) < (r + c.Z + 0.3f))
                            {
                                overlap = true;
                                goto checkDone;
                            }
                        }
                    }
                }

            checkDone:
                if (!overlap)
                {
                    grid[cellX, cellY].Add(new Vector3(x, y, r));

                    bool isInsideFigure = IsPointInsideText(x, y, targetText, canvasSize);

                    Color dotColor = isInsideFigure
                        ? fgColors[_random.Next(fgColors.Length)]
                        : bgColors[_random.Next(bgColors.Length)];

                    Ellipse dot = new Ellipse
                    {
                        Width = r * 2,
                        Height = r * 2,
                        Fill = new SolidColorBrush(dotColor)
                    };

                    Canvas.SetLeft(dot, x - r);
                    Canvas.SetTop(dot, y - r);
                    IshiharaCanvas.Children.Add(dot);
                }
            }
        }

        private bool IsPointInsideText(float px, float py, string text, double canvasSize)
        {
            float w = 110; float h = 230; float stroke = 32; float spacing = 20;

            float totalWidth = text.Length * w + (text.Length - 1) * spacing;
            float startX = (float)(canvasSize / 2) - (totalWidth / 2);

            for (int i = 0; i < text.Length; i++)
            {
                float charCenterX = startX + (i * (w + spacing)) + (w / 2);
                float relX = px - charCenterX;
                float relY = py - (float)(canvasSize / 2);

                if (Math.Abs(relX) > w / 2 || Math.Abs(relY) > h / 2) continue;

                char c = text[i];
                bool isInside = false;

                bool top = false, bottom = false, middle = false;
                bool tl = false, tr = false, bl = false, br = false;

                switch (c)
                {
                    case '0': top = bottom = tl = tr = bl = br = true; break;
                    case '1': tr = br = true; break;
                    case '2': top = tr = middle = bl = bottom = true; break;
                    case '3': top = tr = middle = br = bottom = true; break;
                    case '4': tl = tr = middle = br = true; break;
                    case '5': top = tl = middle = br = bottom = true; break;
                    case '6': top = tl = middle = bl = br = bottom = true; break;
                    case '7': top = tr = br = true; break;
                    case '8': top = tl = tr = middle = bl = br = bottom = true; break;
                    case '9': top = tl = tr = middle = br = bottom = true; break;
                }

                if (top && relY < -h / 2 + stroke) isInside = true;
                if (bottom && relY > h / 2 - stroke) isInside = true;
                if (middle && Math.Abs(relY) < stroke / 2) isInside = true;
                if (tl && relX < -w / 2 + stroke && relY < 0) isInside = true;
                if (tr && relX > w / 2 - stroke && relY < 0) isInside = true;
                if (bl && relX < -w / 2 + stroke && relY > 0) isInside = true;
                if (br && relX > w / 2 - stroke && relY > 0) isInside = true;

                if (c == '1') isInside = Math.Abs(relX) < stroke / 2;

                if (isInside) return true;
            }

            return false;
        }
    }
}