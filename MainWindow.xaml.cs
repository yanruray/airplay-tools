using System;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shell;
using AirPlayTools.AirPlay;
using AirPlayTools.Controls;

namespace AirPlayTools
{
    public partial class MainWindow : Window
    {
        private enum LayoutMode { Auto, Quad, Single }

        private readonly AirPlayServer _server;
        private readonly DeviceSlotView[] _slotViews;
        private readonly Button[] _slotButtons;
        private LayoutMode _layoutMode = LayoutMode.Auto;
        private int _maximizedSlot = -1; // valid when _layoutMode == LayoutMode.Single
        private bool _isFullscreen;
        private bool _stretchFill;
        private WindowState _prevWindowState;
        private WindowStyle _prevWindowStyle;

        public MainWindow()
        {
            InitializeComponent();
            _server = new AirPlayServer();
            ServerNameText.Text = _server.ServerName;

            _slotViews = new[] { Slot0, Slot1, Slot2, Slot3 };
            _slotButtons = new[] { Slot1Btn, Slot2Btn, Slot3Btn, Slot4Btn };

            for (int i = 0; i < _slotViews.Length; i++)
            {
                _slotViews[i].SlotIndex = i;
                _slotViews[i].VideoDiagnostic += message => Server_LogMessage(this, message);
                _slotViews[i].MaximizeRequested += SlotView_MaximizeRequested;
                _slotViews[i].DisconnectRequested += SlotView_DisconnectRequested;
                _slotViews[i].MuteToggled += (_, e) => _server.SetSlotMuted(e.SlotIndex, e.Muted);
                _slotViews[i].StretchToggleRequested += (_, _) => ToggleStretchFill();
                _slotViews[i].FullscreenToggleRequested += (_, _) => ToggleFullscreen();
            }

            _stretchFill = AppSettings.Current.StretchFill;
            ApplyStretchFill();

            try
            {
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(LogFilePath)!);
                if (System.IO.File.Exists(LogFilePath))
                    System.IO.File.Copy(LogFilePath, LogFilePath + ".previous", true);
                System.IO.File.WriteAllText(LogFilePath, $"=== AirPlay Tools 記錄 {DateTime.Now} ==={Environment.NewLine}");
            }
            catch { }

            _server.SlotConnected += Server_SlotConnected;
            _server.SlotDisconnected += Server_SlotDisconnected;
            _server.SlotStatusChanged += Server_SlotStatusChanged;
            _server.H264FrameReceived += Server_H264FrameReceived;
            _server.LogMessage += Server_LogMessage;

            StartAirPlayServer();
            ApplyLayout();
            UpdateConnectedSummary();
        }

        private void StartAirPlayServer()
        {
            try
            {
                _server.Start();
                var ips = AirPlayServer.GetLocalIPv4Addresses();
                string ipText = ips.Count > 0 ? string.Join(" / ", ips.Take(2)) : "未偵測到區網 IP";
                NetworkInfoText.Text = $"運作中 · 區網 IP：{ipText}";
                ServiceDot.Fill = new SolidColorBrush(Color.FromRgb(34, 197, 94));
            }
            catch (Exception ex)
            {
                ServiceDot.Fill = new SolidColorBrush(Color.FromRgb(239, 68, 68));
                NetworkInfoText.Text = $"啟動失敗：{ex.Message}";
                MessageBox.Show(
                    $"無法啟動 AirPlay 接收服務（請確認連接埠 5000 / 7000 未被其他程式佔用）：\n\n{ex.Message}",
                    "AirPlay Tools",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }

        private void Server_SlotConnected(object? sender, SlotConnectedEventArgs e)
        {
            if (e.SlotIndex < 0 || e.SlotIndex >= _slotViews.Length) return;
            _slotViews[e.SlotIndex].SetConnected(e.DeviceName, e.ClientIp);
            Dispatcher.BeginInvoke(() =>
            {
                UpdateConnectedSummary();
                if (_layoutMode == LayoutMode.Auto)
                {
                    ApplyLayout();
                }
            });
        }

        private void Server_SlotDisconnected(object? sender, int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= _slotViews.Length) return;
            _slotViews[slotIndex].SetDisconnected();
            Dispatcher.BeginInvoke(() =>
            {
                if (_layoutMode == LayoutMode.Single && _maximizedSlot == slotIndex)
                {
                    _layoutMode = LayoutMode.Auto;
                    _maximizedSlot = -1;
                }
                UpdateConnectedSummary();
                ApplyLayout();
            });
        }

        private void Server_SlotStatusChanged(object? sender, (int SlotIndex, string Status) e)
        {
            if (e.SlotIndex < 0 || e.SlotIndex >= _slotViews.Length) return;
            _slotViews[e.SlotIndex].SetStatus(e.Status);
        }

        private void Server_H264FrameReceived(object? sender, H264FrameEventArgs e)
        {
            if (e.SlotIndex < 0 || e.SlotIndex >= _slotViews.Length) return;
            _slotViews[e.SlotIndex].PushH264Frame(e.AnnexBData, e.IsSpsPpsChanged, e.Width, e.Height);
        }

        private void Server_LogMessage(object? sender, string msg)
        {
            Debug.WriteLine($"[AirPlay] {msg}");
            try
            {
                lock (_logLock)
                {
                    System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(LogFilePath)!);
                    System.IO.File.AppendAllText(LogFilePath, $"{DateTime.Now:HH:mm:ss.fff} {msg}{Environment.NewLine}");
                }
            }
            catch { }
        }

        private static readonly object _logLock = new();
        public static readonly string LogFilePath = System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AirPlayTools", "airplay.log");

        private void OpenLogBtn_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!System.IO.File.Exists(LogFilePath))
                {
                    System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(LogFilePath)!);
                    System.IO.File.WriteAllText(LogFilePath, "");
                }
                Process.Start(new ProcessStartInfo("notepad.exe", $"\"{LogFilePath}\"") { UseShellExecute = true });
            }
            catch { }
        }

        private void UpdateConnectedSummary()
        {
            int count = 0;
            for (int i = 0; i < _slotViews.Length; i++)
            {
                bool active = _slotViews[i].IsConnected;
                if (active) count++;
                _slotButtons[i].Foreground = active
                    ? new SolidColorBrush(Color.FromRgb(30, 128, 102))
                    : new SolidColorBrush(Color.FromRgb(125, 112, 138));
                _slotButtons[i].Content = active ? $"● {i + 1}" : $"○ {i + 1}";
            }
            FooterBar.Visibility = count == 0 && !_isFullscreen ? Visibility.Visible : Visibility.Collapsed;
            StatusFooterText.Text = $"已連線：{count} / 4";
        }

        private void ApplyLayout()
        {
            var normalStyle = (Style)FindResource("ToolbarButton");
            var accentStyle = (Style)FindResource("AccentButton");

            AutoViewBtn.Style = _layoutMode == LayoutMode.Auto ? accentStyle : normalStyle;
            QuadViewBtn.Style = _layoutMode == LayoutMode.Quad ? accentStyle : normalStyle;
            for (int i = 0; i < _slotButtons.Length; i++)
            {
                bool isSelected = _layoutMode == LayoutMode.Single && _maximizedSlot == i;
                _slotButtons[i].Style = isSelected ? accentStyle : normalStyle;
                if (isSelected)
                {
                    _slotButtons[i].Foreground = Brushes.White;
                }
                else
                {
                    _slotButtons[i].Foreground = _slotViews[i].IsConnected
                        ? new SolidColorBrush(Color.FromRgb(30, 128, 102))
                        : new SolidColorBrush(Color.FromRgb(125, 112, 138));
                }
            }

            if (_layoutMode == LayoutMode.Single && _maximizedSlot >= 0 && _maximizedSlot < 4)
            {
                ShowSingleSlot(_maximizedSlot, isExplicitMaximize: true);
                return;
            }

            if (_layoutMode == LayoutMode.Quad)
            {
                ShowQuadSlots();
                return;
            }

            // LayoutMode.Auto:
            // 0 connected -> 1 full waiting screen (slot 0)
            // 1 connected -> 1 full screen (that connected device)
            // 2 connected -> 2 side-by-side (left / right)
            // 3 or 4 connected -> 2x2 quad grid
            var activeIndices = Enumerable.Range(0, 4).Where(i => _slotViews[i].IsConnected).ToList();
            if (activeIndices.Count == 0)
            {
                ShowSingleSlot(0, isExplicitMaximize: false);
            }
            else if (activeIndices.Count == 1)
            {
                ShowSingleSlot(activeIndices[0], isExplicitMaximize: false);
            }
            else if (activeIndices.Count == 2)
            {
                ShowSideBySideSlots(activeIndices[0], activeIndices[1]);
            }
            else
            {
                ShowQuadSlots();
            }
        }

        private void ShowSingleSlot(int index, bool isExplicitMaximize)
        {
            for (int i = 0; i < 4; i++)
            {
                var v = _slotViews[i];
                if (i == index)
                {
                    Grid.SetRow(v, 0);
                    Grid.SetColumn(v, 0);
                    Grid.SetRowSpan(v, 2);
                    Grid.SetColumnSpan(v, 2);
                    v.Visibility = Visibility.Visible;
                    v.SetMaximizedState(isExplicitMaximize);
                }
                else
                {
                    v.Visibility = Visibility.Collapsed;
                    v.SetMaximizedState(false);
                }
            }
        }

        private void ShowSideBySideSlots(int leftIndex, int rightIndex)
        {
            for (int i = 0; i < 4; i++)
            {
                var v = _slotViews[i];
                if (i == leftIndex)
                {
                    Grid.SetRow(v, 0);
                    Grid.SetColumn(v, 0);
                    Grid.SetRowSpan(v, 2);
                    Grid.SetColumnSpan(v, 1);
                    v.Visibility = Visibility.Visible;
                    v.SetMaximizedState(false);
                }
                else if (i == rightIndex)
                {
                    Grid.SetRow(v, 0);
                    Grid.SetColumn(v, 1);
                    Grid.SetRowSpan(v, 2);
                    Grid.SetColumnSpan(v, 1);
                    v.Visibility = Visibility.Visible;
                    v.SetMaximizedState(false);
                }
                else
                {
                    v.Visibility = Visibility.Collapsed;
                    v.SetMaximizedState(false);
                }
            }
        }

        private void ShowQuadSlots()
        {
            for (int i = 0; i < 4; i++)
            {
                var v = _slotViews[i];
                Grid.SetRow(v, i / 2);
                Grid.SetColumn(v, i % 2);
                Grid.SetRowSpan(v, 1);
                Grid.SetColumnSpan(v, 1);
                v.Visibility = Visibility.Visible;
                v.SetMaximizedState(false);
            }
        }

        private void SlotView_MaximizeRequested(object? sender, int slotIndex)
        {
            if (_layoutMode == LayoutMode.Single && _maximizedSlot == slotIndex)
            {
                _layoutMode = LayoutMode.Auto;
                _maximizedSlot = -1;
            }
            else
            {
                _layoutMode = LayoutMode.Single;
                _maximizedSlot = slotIndex;
            }
            ApplyLayout();
        }

        private void SlotView_DisconnectRequested(object? sender, int slotIndex)
        {
            _server.DisconnectSlot(slotIndex);
        }

        private void AutoViewBtn_Click(object sender, RoutedEventArgs e)
        {
            _layoutMode = LayoutMode.Auto;
            _maximizedSlot = -1;
            ApplyLayout();
        }

        private void QuadViewBtn_Click(object sender, RoutedEventArgs e)
        {
            _layoutMode = LayoutMode.Quad;
            _maximizedSlot = -1;
            ApplyLayout();
        }

        private void SlotSelectBtn_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && int.TryParse(btn.Tag?.ToString(), out int slotIdx))
            {
                _layoutMode = LayoutMode.Single;
                _maximizedSlot = slotIdx;
                ApplyLayout();
            }
        }

        private void FirewallBtn_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string exePath = Environment.ProcessPath ?? Process.GetCurrentProcess().MainModule?.FileName ?? "";
                string args = $"/c netsh advfirewall firewall delete rule name=\"AirPlayTools\" >nul 2>&1 & " +
                              $"netsh advfirewall firewall add rule name=\"AirPlayTools\" dir=in action=allow program=\"{exePath}\" enable=yes profile=any & " +
                              $"netsh advfirewall firewall add rule name=\"AirPlayTools\" dir=in action=allow protocol=UDP localport=5353,7011,7201-7204,7211-7214 enable=yes profile=any & " +
                              $"netsh advfirewall firewall add rule name=\"AirPlayTools\" dir=in action=allow protocol=TCP localport=5000,7000,7101-7104 enable=yes profile=any";

                var psi = new ProcessStartInfo("cmd.exe", args)
                {
                    Verb = "runas",
                    UseShellExecute = true,
                    WindowStyle = ProcessWindowStyle.Hidden
                };
                var proc = Process.Start(psi);
                proc?.WaitForExit(5000);
                MessageBox.Show(
                    "已新增 Windows 防火牆放行規則！\n請確認電腦與 iPhone/iPad 連線至同一個 Wi-Fi 區網。",
                    "防火牆設定完成",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"未能自動套用防火牆規則（可能已取消管理員授權）：\n{ex.Message}",
                    "AirPlay Tools",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
        }

        private void StretchBtn_Click(object sender, RoutedEventArgs e)
        {
            ToggleStretchFill();
        }

        private void ToggleStretchFill()
        {
            _stretchFill = !_stretchFill;
            AppSettings.Current.StretchFill = _stretchFill;
            AppSettings.Current.Save();
            ApplyStretchFill();
        }

        private void ApplyStretchFill()
        {
            var normalStyle = (Style)FindResource("ToolbarButton");
            var accentStyle = (Style)FindResource("AccentButton");
            StretchBtn.Style = _stretchFill ? accentStyle : normalStyle;
            StretchBtn.Content = _stretchFill ? "↔ 已拉伸" : "↔ 拉伸";
            foreach (var v in _slotViews)
            {
                v.SetStretchFill(_stretchFill);
            }
        }

        private void FullscreenBtn_Click(object sender, RoutedEventArgs e)
        {
            ToggleFullscreen();
        }

        private void Minimize_Click(object sender, RoutedEventArgs e) => SystemCommands.MinimizeWindow(this);
        private void Maximize_Click(object sender, RoutedEventArgs e)
        {
            if (WindowState == WindowState.Maximized) SystemCommands.RestoreWindow(this);
            else SystemCommands.MaximizeWindow(this);
        }
        private void Close_Click(object sender, RoutedEventArgs e) => Close();

        private WindowChrome? _normalChrome;
        protected override void OnStateChanged(EventArgs e)
        {
            base.OnStateChanged(e);
            if (WindowContent != null)
                WindowContent.Margin = !_isFullscreen && WindowState == WindowState.Maximized
                    ? SystemParameters.WindowNonClientFrameThickness with { Top = SystemParameters.WindowNonClientFrameThickness.Bottom }
                    : new Thickness(0);
        }

        private void ToggleFullscreen()
        {
            if (!_isFullscreen)
            {
                _isFullscreen = true;
                _normalChrome = WindowChrome.GetWindowChrome(this);
                WindowContent.Margin = new Thickness(0);
                WindowChrome.SetWindowChrome(this, null);
                _prevWindowState = WindowState;
                _prevWindowStyle = WindowStyle;
                TopBar.Visibility = Visibility.Collapsed;
                FooterBar.Visibility = Visibility.Collapsed;
                StageGrid.Margin = new Thickness(0);
                Background = Brushes.Black;
                foreach (var v in _slotViews)
                {
                    v.Margin = new Thickness(0);
                    v.SetFullscreenMode(true);
                }
                WindowStyle = WindowStyle.None;
                WindowState = WindowState.Normal;
                WindowState = WindowState.Maximized;
                ExitFullscreenFloatingBtn.Visibility = Visibility.Visible;

            }
            else
            {
                ExitFullscreenFloatingBtn.Visibility = Visibility.Collapsed;
                WindowState = WindowState.Normal;
                _isFullscreen = false;
                WindowStyle = _prevWindowStyle;
                WindowChrome.SetWindowChrome(this, _normalChrome);
                WindowState = _prevWindowState;
                TopBar.Visibility = Visibility.Visible;
                UpdateConnectedSummary();
                StageGrid.Margin = new Thickness(0);
                Background = new SolidColorBrush(Color.FromRgb(255, 249, 245));
                foreach (var v in _slotViews)
                {
                    v.Margin = new Thickness(1);
                    v.SetFullscreenMode(false);
                }

            }
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.F11)
            {
                ToggleFullscreen();
            }
            else if (e.Key == Key.Escape && _isFullscreen)
            {
                ToggleFullscreen();
            }
        }

        private void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
        {
            _server.Dispose();
            foreach (var v in _slotViews)
            {
                v.DisposeDecoder();
            }
        }
    }
}
