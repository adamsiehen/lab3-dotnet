using System;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

namespace ConwayLifeWpf;

public partial class MainWindow : Window
{
    // --- stan symulacji ---
    private bool[,] _board = new bool[100, 100];
    private bool[,] _next  = new bool[100, 100];
    private int _rows = 100;
    private int _cols = 100;

    // --- statystyki ---
    private long _generation;
    private long _born;
    private long _died;
    private int _alive;

    // --- prezentacja ---
    private int _cellSize = 6;       // 6 = male, 14 = duze
    private bool _circle;            // ksztalt komorki
    private uint _aliveColor = 0xFF2E8B57; // SeaGreen (Bgra32: AARRGGBB)
    private readonly uint _deadColor = 0xFFE8EEF2;

    // --- bitmapa planszy ---
    private WriteableBitmap? _bitmap;

    // --- timer animacji ---
    private readonly DispatcherTimer _timer = new();
    private bool _isRunning;

    public MainWindow()
    {
        InitializeComponent();
        _timer.Tick += (_, _) => Step();
        _timer.Interval = TimeSpan.FromMilliseconds(120);
        CreateBoard(_rows, _cols);
    }

    // =====================================================================
    //  TWORZENIE / RESETY PLANSZY
    // =====================================================================
    private void CreateBoard(int rows, int cols)
    {
        StopTimer();
        _rows = Math.Max(rows, 10);
        _cols = Math.Max(cols, 10);
        _board = new bool[_rows, _cols];
        _next  = new bool[_rows, _cols];
        _generation = _born = _died = 0;
        _alive = 0;
        _bitmap = new WriteableBitmap(_cols * _cellSize, _rows * _cellSize, 96, 96, PixelFormats.Bgra32, null);
        BoardImage.Source = _bitmap;
        BoardImage.Width  = _cols * _cellSize;
        BoardImage.Height = _rows * _cellSize;
        Redraw();
        UpdateStats();
    }

    private void OnCreate(object sender, RoutedEventArgs e)
    {
        if (!int.TryParse(RowsBox.Text, out var r)) r = 100;
        if (!int.TryParse(ColsBox.Text, out var c)) c = 100;
        CreateBoard(r, c);
    }

    private void OnClear(object sender, RoutedEventArgs e) => CreateBoard(_rows, _cols);

    private void OnRandom(object sender, RoutedEventArgs e)
    {
        StopTimer();
        var rng = new Random();
        _generation = _born = _died = 0;
        _alive = 0;
        for (var r = 0; r < _rows; r++)
            for (var c = 0; c < _cols; c++)
            {
                var alive = rng.NextDouble() > 0.72;
                _board[r, c] = alive;
                if (alive) _alive++;
            }
        Redraw();
        UpdateStats();
    }

    // =====================================================================
    //  SYMULACJA
    // =====================================================================
    private void Step()
    {
        var rows = _rows;
        var cols = _cols;
        var b = _board;
        var n = _next;
        var born = 0;
        var died = 0;
        var alive = 0;

        for (var r = 0; r < rows; r++)
        {
            var rUp = r - 1; var rDn = r + 1;
            for (var c = 0; c < cols; c++)
            {
                var cLt = c - 1; var cRt = c + 1;
                var k = 0;

                if (rUp >= 0)
                {
                    if (cLt >= 0 && b[rUp, cLt]) k++;
                    if (b[rUp, c]) k++;
                    if (cRt < cols && b[rUp, cRt]) k++;
                }
                if (cLt >= 0 && b[r, cLt]) k++;
                if (cRt < cols && b[r, cRt]) k++;
                if (rDn < rows)
                {
                    if (cLt >= 0 && b[rDn, cLt]) k++;
                    if (b[rDn, c]) k++;
                    if (cRt < cols && b[rDn, cRt]) k++;
                }

                var was = b[r, c];
                var willLive = was ? (k == 2 || k == 3) : (k == 3);
                n[r, c] = willLive;
                if (willLive) alive++;
                if (!was &&  willLive) born++;
                if ( was && !willLive) died++;
            }
        }

        (_board, _next) = (n, b);
        _generation++;
        _born  += born;
        _died  += died;
        _alive  = alive;
        Redraw();
        UpdateStats();
    }

    private void OnStep(object sender, RoutedEventArgs e) => Step();

    private void OnToggleRun(object sender, RoutedEventArgs e)
    {
        if (_isRunning) StopTimer();
        else            StartTimer();
    }

    private void StartTimer()
    {
        _isRunning = true;
        _timer.Start();
        RunButton.Content = "Pauza";
        RunBadge.Background = (Brush)new BrushConverter().ConvertFromString("#2C7A7B")!;
        RunBadgeText.Text = "RUNNING";

        // Storyboard - pulsujaca animacja Opacity badge'a (wymagane: ANIMATION)
        var anim = new DoubleAnimation
        {
            From = 0.55, To = 1.0,
            Duration = TimeSpan.FromMilliseconds(700),
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever
        };
        var sb = new Storyboard();
        sb.Children.Add(anim);
        Storyboard.SetTarget(anim, RunBadge);
        Storyboard.SetTargetProperty(anim, new PropertyPath(OpacityProperty));
        sb.Begin(RunBadge, true);
        RunBadge.Tag = sb;
    }

    private void StopTimer()
    {
        _isRunning = false;
        _timer.Stop();
        if (RunButton != null)
        {
            RunButton.Content = "Start";
            RunBadge.Background = (Brush)new BrushConverter().ConvertFromString("#9CA3AF")!;
            RunBadgeText.Text = "PAUZA";
            if (RunBadge.Tag is Storyboard sb) sb.Stop(RunBadge);
            RunBadge.Opacity = 1.0;
        }
    }

    private void OnSpeedChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        var ms = (int)e.NewValue;
        if (SpeedText != null) SpeedText.Text = ms.ToString();
        _timer.Interval = TimeSpan.FromMilliseconds(Math.Max(16, ms));
    }

    // =====================================================================
    //  PREZENTACJA: ZOOM / KSZTALT / KOLOR
    // =====================================================================
    private void OnZoomChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded) return;
        var v = ((ComboBoxItem)ZoomBox.SelectedItem).Content?.ToString();
        _cellSize = v == "Duze" ? 14 : 6;
        CreateBoardKeepState();
    }

    private void OnShapeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded) return;
        _circle = ((ComboBoxItem)ShapeBox.SelectedItem).Content?.ToString() == "Kolko";
        Redraw();
    }

    private void OnColorChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded) return;
        var name = ((ComboBoxItem)ColorBox.SelectedItem).Content?.ToString() ?? "SeaGreen";
        var color = (Color)ColorConverter.ConvertFromString(name);
        _aliveColor = ((uint)color.A << 24) | ((uint)color.R << 16) | ((uint)color.G << 8) | color.B;
        Redraw();
    }

    private void CreateBoardKeepState()
    {
        // tylko zmiana wymiarow bitmapy + ponowne narysowanie
        _bitmap = new WriteableBitmap(_cols * _cellSize, _rows * _cellSize, 96, 96, PixelFormats.Bgra32, null);
        BoardImage.Source = _bitmap;
        BoardImage.Width  = _cols * _cellSize;
        BoardImage.Height = _rows * _cellSize;
        Redraw();
    }

    // =====================================================================
    //  MYSZ: KLIKNIECIE / RYSOWANIE
    // =====================================================================
    private void OnBoardMouseDown(object sender, MouseButtonEventArgs e) => ToggleCellAt(e);

    private void OnBoardMouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed) PaintCellAt(e);
    }

    private void ToggleCellAt(MouseEventArgs e)
    {
        var p = e.GetPosition(BoardImage);
        var c = (int)(p.X / _cellSize);
        var r = (int)(p.Y / _cellSize);
        if (r < 0 || c < 0 || r >= _rows || c >= _cols) return;

        _board[r, c] = !_board[r, c];
        _alive += _board[r, c] ? 1 : -1;
        Redraw();
        UpdateStats();
    }

    private void PaintCellAt(MouseEventArgs e)
    {
        var p = e.GetPosition(BoardImage);
        var c = (int)(p.X / _cellSize);
        var r = (int)(p.Y / _cellSize);
        if (r < 0 || c < 0 || r >= _rows || c >= _cols) return;
        if (_board[r, c]) return;

        _board[r, c] = true;
        _alive++;
        Redraw();
        UpdateStats();
    }

    // =====================================================================
    //  ZAPIS / ODCZYT (JSON)
    // =====================================================================
    private record Snapshot(int Rows, int Cols, long Generation, long Born, long Died, bool[] Cells);

    private void OnSave(object sender, RoutedEventArgs e)
    {
        var dlg = new SaveFileDialog { Filter = "JSON|*.json", FileName = "gra.json" };
        if (dlg.ShowDialog() != true) return;

        var flat = new bool[_rows * _cols];
        for (var r = 0; r < _rows; r++)
            for (var c = 0; c < _cols; c++)
                flat[r * _cols + c] = _board[r, c];

        var snap = new Snapshot(_rows, _cols, _generation, _born, _died, flat);
        File.WriteAllText(dlg.FileName, JsonSerializer.Serialize(snap));
    }

    private void OnLoad(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = "JSON|*.json" };
        if (dlg.ShowDialog() != true) return;

        var snap = JsonSerializer.Deserialize<Snapshot>(File.ReadAllText(dlg.FileName));
        if (snap is null) return;

        CreateBoard(snap.Rows, snap.Cols);
        _generation = snap.Generation;
        _born = snap.Born;
        _died = snap.Died;
        _alive = 0;
        for (var r = 0; r < _rows; r++)
            for (var c = 0; c < _cols; c++)
            {
                var v = snap.Cells[r * _cols + c];
                _board[r, c] = v;
                if (v) _alive++;
            }
        Redraw();
        UpdateStats();
    }

    // =====================================================================
    //  RYSOWANIE: WriteableBitmap (1 komorka = cellSize x cellSize px)
    // =====================================================================
    private unsafe void Redraw()
    {
        if (_bitmap is null) return;

        var size = _cellSize;
        var rows = _rows;
        var cols = _cols;
        var alive = _aliveColor;
        var dead  = _deadColor;
        var circle = _circle;
        // kwadrat promienia r=size/2; granica koła to (dx^2+dy^2) <= r^2
        var radius = size / 2.0;
        var r2 = radius * radius;

        _bitmap.Lock();
        try
        {
            var ptr = (uint*)_bitmap.BackBuffer;
            var stride = _bitmap.BackBufferStride / 4;

            for (var r = 0; r < rows; r++)
            {
                var y0 = r * size;
                for (var c = 0; c < cols; c++)
                {
                    var x0 = c * size;
                    var live = _board[r, c];
                    var color = live ? alive : dead;

                    if (live && circle && size >= 4)
                    {
                        // kolo wpisane w komorke
                        for (var dy = 0; dy < size; dy++)
                        {
                            var fy = dy + 0.5 - radius;
                            var rowPtr = ptr + (y0 + dy) * stride + x0;
                            for (var dx = 0; dx < size; dx++)
                            {
                                var fx = dx + 0.5 - radius;
                                rowPtr[dx] = (fx * fx + fy * fy) <= r2 ? alive : dead;
                            }
                        }
                    }
                    else
                    {
                        for (var dy = 0; dy < size; dy++)
                        {
                            var rowPtr = ptr + (y0 + dy) * stride + x0;
                            for (var dx = 0; dx < size; dx++) rowPtr[dx] = color;
                        }
                    }
                }
            }

            _bitmap.AddDirtyRect(new Int32Rect(0, 0, cols * size, rows * size));
        }
        finally
        {
            _bitmap.Unlock();
        }
    }

    private void UpdateStats()
    {
        GenText.Text   = _generation.ToString();
        AliveText.Text = _alive.ToString();
        BornText.Text  = _born.ToString();
        DiedText.Text  = _died.ToString();
    }
}
