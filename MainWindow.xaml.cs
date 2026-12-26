using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace FormatUSB;

public class UsbDriveInfo
{
    public int DiskIndex { get; set; }
    public string Model { get; set; } = "";
    public string DriveLetter { get; set; } = "";
    public double SizeGb { get; set; }
    public string DisplayName => $"{Model} ({DriveLetter}) [{SizeGb:F1} GB]";
    public override string ToString() => DisplayName;
}

public partial class MainWindow : Window
{
    private const int WM_DEVICECHANGE = 0x0219;
    private const int DBT_DEVICEARRIVAL = 0x8000;
    private const int DBT_DEVICEREMOVECOMPLETE = 0x8004;
    private const int DBT_DEVTYP_VOLUME = 0x00000002;
    private const int DBT_DEVTYP_DEVICEINTERFACE = 0x00000005;

    [StructLayout(LayoutKind.Sequential)]
    private struct DEV_BROADCAST_HDR
    {
        public int dbch_size;
        public int dbch_devicetype;
        public int dbch_reserved;
    }

    private bool _isTurkish;
    private readonly DispatcherTimer _debounceTimer;

    public MainWindow()
    {
        InitializeComponent();
        _debounceTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) };
        _debounceTimer.Tick += (_, _) =>
        {
            _debounceTimer.Stop();
            LoadUsbDevices(autoSelectNewDevice: true);
        };
        Loaded += MainWindow_Loaded;
        Closed += MainWindow_Closed;
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        ApplySystemLanguage();
        ApplyTheme(isWin11: Environment.OSVersion.Version.Build >= 22000);
        ResetToDefaults();
        LoadUsbDevices(autoSelectNewDevice: true);

        if (PresentationSource.FromVisual(this) is HwndSource source)
        {
            source.AddHook(WndProc);
        }
    }

    private void MainWindow_Closed(object? sender, EventArgs e)
    {
        _debounceTimer.Stop();
        if (PresentationSource.FromVisual(this) is HwndSource source)
        {
            source.RemoveHook(WndProc);
        }
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_DEVICECHANGE)
        {
            int eventType = wParam.ToInt32();
            if (eventType == DBT_DEVICEARRIVAL || eventType == DBT_DEVICEREMOVECOMPLETE)
            {
                if (lParam != IntPtr.Zero)
                {
                    var hdr = Marshal.PtrToStructure<DEV_BROADCAST_HDR>(lParam);
                    if (hdr.dbch_devicetype == DBT_DEVTYP_VOLUME || hdr.dbch_devicetype == DBT_DEVTYP_DEVICEINTERFACE)
                    {
                        _debounceTimer.Stop();
                        _debounceTimer.Start();
                    }
                }
                else
                {
                    _debounceTimer.Stop();
                    _debounceTimer.Start();
                }
            }
        }
        return IntPtr.Zero;
    }

    private void ApplySystemLanguage()
    {
        string lang = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant();
        _isTurkish = lang == "tr";

        if (!_isTurkish)
        {
            Title = "USB Formatter";
            TxtAppTitle.Text = "USB Formatter";
            LblDevice.Text = "Device";
            LblPartition.Text = "Partition scheme";
            LblVolumeLabel.Text = "Volume label";
            LblFileSystem.Text = "File system";
            LblClusterSize.Text = "Cluster size";
            ChkQuickFormat.Content = "Quick format";
            TxtStatus.Text = "READY";
            BtnDefault.Content = "DEFAULT";
            BtnStart.Content = "START";
        }

        MenuWin11.Header = "Windows 11";
        MenuWin10.Header = "Windows 10";
    }

    private void ApplyTheme(bool isWin11)
    {
        MenuWin11.IsChecked = isWin11;
        MenuWin10.IsChecked = !isWin11;

        if (isWin11)
        {
            Application.Current.Resources["WindowCornerRadius"] = new CornerRadius(12);
            Application.Current.Resources["CardCornerRadius"] = new CornerRadius(10);
            Application.Current.Resources["ControlCornerRadius"] = new CornerRadius(6);
            Application.Current.Resources["CheckCornerRadius"] = new CornerRadius(4);
            Application.Current.Resources["HoverCornerRadius"] = new CornerRadius(6);
            Application.Current.Resources["HoverMargin"] = new Thickness(2, 1, 2, 1);
            Application.Current.Resources["MenuHoverBrush"] = new SolidColorBrush(Color.FromRgb(0x33, 0x33, 0x33));
            Application.Current.Resources["MenuHoverBorderBrush"] = Brushes.Transparent;
        }
        else
        {
            Application.Current.Resources["WindowCornerRadius"] = new CornerRadius(0);
            Application.Current.Resources["CardCornerRadius"] = new CornerRadius(0);
            Application.Current.Resources["ControlCornerRadius"] = new CornerRadius(0);
            Application.Current.Resources["CheckCornerRadius"] = new CornerRadius(0);
            Application.Current.Resources["HoverCornerRadius"] = new CornerRadius(0);
            Application.Current.Resources["HoverMargin"] = new Thickness(0);
            Application.Current.Resources["MenuHoverBrush"] = new SolidColorBrush(Color.FromRgb(0x40, 0x40, 0x40));
            Application.Current.Resources["MenuHoverBorderBrush"] = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66));
        }
    }

    private void ApplyUsbDefaultsForSelectedDevice()
    {
        double sizeGb = (CmbDevices.SelectedItem as UsbDriveInfo)?.SizeGb ?? 32.0;

        CmbPartition.SelectedIndex = 0; // MBR
        CmbFileSystem.SelectedIndex = sizeGb <= 32.0 ? 0 : 1; // <=32GB FAT32, >32GB exFAT
        CmbClusterSize.SelectedIndex = 0;
        ChkQuickFormat.IsChecked = true;
    }

    private void ResetToDefaults()
    {
        ApplyUsbDefaultsForSelectedDevice();
        TxtVolumeLabel.Text = "USB_DISK";
        UpdateProgress(0, _isTurkish ? "HAZIR" : "READY");
    }

    private void CmbDevices_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded) return;
        ApplyUsbDefaultsForSelectedDevice();
    }

    private void LoadUsbDevices(bool autoSelectNewDevice = false)
    {
        int? previousDiskIndex = (CmbDevices.SelectedItem as UsbDriveInfo)?.DiskIndex;
        var list = new List<UsbDriveInfo>();
        try
        {
            using var diskSearcher = new ManagementObjectSearcher("SELECT Index, Model, Size, InterfaceType FROM Win32_DiskDrive WHERE InterfaceType='USB'");
            foreach (ManagementObject disk in diskSearcher.Get())
            {
                int index = Convert.ToInt32(disk["Index"]);
                string model = disk["Model"]?.ToString() ?? "USB Drive";
                double sizeGb = Convert.ToDouble(disk["Size"] ?? 0) / (1024.0 * 1024.0 * 1024.0);
                string letter = "";

                using var partSearcher = new ManagementObjectSearcher($"ASSOCIATORS OF {{Win32_DiskDrive.DeviceID='\\.\PHYSICALDRIVE{index}'}} WHERE AssocClass=Win32_DiskDriveToDiskPartition");
                foreach (ManagementObject part in partSearcher.Get())
                {
                    using var logSearcher = new ManagementObjectSearcher($"ASSOCIATORS OF {{Win32_DiskPartition.DeviceID='{part["DeviceID"]}'}} WHERE AssocClass=Win32_LogicalDiskToPartition");
                    foreach (ManagementObject log in logSearcher.Get())
                    {
                        letter = log["DeviceID"]?.ToString() ?? "";
                    }
                }

                list.Add(new UsbDriveInfo { DiskIndex = index, Model = model, DriveLetter = string.IsNullOrEmpty(letter) ? $"Disk {index}" : letter, SizeGb = sizeGb });
            }
        }
        catch { }

        CmbDevices.ItemsSource = list;
        if (list.Count == 0)
        {
            ApplyUsbDefaultsForSelectedDevice();
            return;
        }

        if (autoSelectNewDevice)
        {
            var newlyAdded = list.FirstOrDefault(d => previousDiskIndex == null || d.DiskIndex != previousDiskIndex.Value);
            if (newlyAdded != null && previousDiskIndex != null)
            {
                CmbDevices.SelectedItem = newlyAdded;
                ApplyUsbDefaultsForSelectedDevice();
                return;
            }
        }

        if (previousDiskIndex != null)
        {
            var existing = list.FirstOrDefault(d => d.DiskIndex == previousDiskIndex.Value);
            if (existing != null)
            {
                CmbDevices.SelectedItem = existing;
                return;
            }
        }

        CmbDevices.SelectedIndex = list.Count - 1;
        ApplyUsbDefaultsForSelectedDevice();
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed) DragMove();
    }

    private void BtnMinimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void BtnClose_Click(object sender, RoutedEventArgs e) => Close();
    private void BtnRefresh_Click(object sender, RoutedEventArgs e) => LoadUsbDevices(autoSelectNewDevice: true);

    private void BtnDefault_Click(object sender, RoutedEventArgs e)
    {
        ResetToDefaults();
        LoadUsbDevices(autoSelectNewDevice: true);
    }

    private void MenuWin11_Click(object sender, RoutedEventArgs e) => ApplyTheme(true);
    private void MenuWin10_Click(object sender, RoutedEventArgs e) => ApplyTheme(false);

    private async Task ClearWriteProtectionAsync(int diskIndex)
    {
        string attrScript = Path.GetTempFileName();
        string attrContent = $"select disk {diskIndex}
attributes disk clear readonly
exit
";
        await File.WriteAllTextAsync(attrScript, attrContent);
        await RunDiskpartAsync(attrScript);
        File.Delete(attrScript);
    }

    private async Task CheckBadBlocksAsync(UsbDriveInfo target)
    {
        string drive = target.DriveLetter.EndsWith(":") ? target.DriveLetter : "";
        if (string.IsNullOrEmpty(drive)) return;

        var psi = new ProcessStartInfo
        {
            FileName = "chkdsk.exe",
            Arguments = $"{drive} /scan",
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        using var proc = Process.Start(psi)!;
        await proc.WaitForExitAsync();
    }

    private async void BtnStart_Click(object sender, RoutedEventArgs e)
    {
        if (CmbDevices.SelectedItem is not UsbDriveInfo target)
        {
            DarkDialogWindow.ShowDialog(this, _isTurkish ? "Lütfen bir USB aygıtı seçin." : "Please select a USB device.", Title, MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        string warnMsg = _isTurkish
            ? $"UYARI: {target.DisplayName} üzerindeki TÜM VERİLER SİLİNECEK. Devam edilsin mi?"
            : $"WARNING: ALL DATA on {target.DisplayName} will be destroyed. Continue?";

        if (DarkDialogWindow.ShowDialog(this, warnMsg, Title, MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;

        BtnStart.IsEnabled = false;
        BtnDefault.IsEnabled = false;
        string fs = ((ComboBoxItem)CmbFileSystem.SelectedItem).Content.ToString() ?? "FAT32";
        string part = CmbPartition.SelectedIndex == 0 ? "mbr" : "gpt";
        string label = string.IsNullOrWhiteSpace(TxtVolumeLabel.Text) ? "USB_DISK" : TxtVolumeLabel.Text.Trim();
        string quick = ChkQuickFormat.IsChecked == true ? "quick" : "";

        string allocClause = "";
        string clusterText = ((ComboBoxItem)CmbClusterSize.SelectedItem).Content.ToString() ?? "";
        if (clusterText.Contains("4096")) allocClause = " alloc=4096";
        else if (clusterText.Contains("8192")) allocClause = " alloc=8192";
        else if (clusterText.Contains("16")) allocClause = " alloc=16384";
        else if (clusterText.Contains("32")) allocClause = " alloc=32768";
        else if (clusterText.Contains("128")) allocClause = " alloc=131072";

        try
        {
            UpdateProgress(15, _isTurkish ? "Yazma koruması ve bölümler temizleniyor..." : "Clearing write protection and partitions...");
            await ClearWriteProtectionAsync(target.DiskIndex);

            string scriptPath = Path.GetTempFileName();
            string scriptContent = $"select disk {target.DiskIndex}
clean
convert {part}
create partition primary
select partition 1
format fs={fs}{allocClause} label="{label}" {quick}
assign
exit
";
            await File.WriteAllTextAsync(scriptPath, scriptContent);

            UpdateProgress(65, _isTurkish ? "Biçimlendiriliyor..." : "Formatting...");
            await RunDiskpartAsync(scriptPath);
            File.Delete(scriptPath);

            UpdateProgress(85, _isTurkish ? "Birim ve bozuk blok kontrolü yapılıyor..." : "Checking volume and bad blocks...");
            LoadUsbDevices(autoSelectNewDevice: false);
            if (CmbDevices.SelectedItem is UsbDriveInfo refreshed)
            {
                await CheckBadBlocksAsync(refreshed);
            }

            UpdateProgress(100, _isTurkish ? "TAMAMLANDI" : "COMPLETED");
            LoadUsbDevices(autoSelectNewDevice: false);
        }
        catch (Exception ex)
        {
            UpdateProgress(0, _isTurkish ? "HATA OLUŞTU" : "ERROR");
            DarkDialogWindow.ShowDialog(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            BtnStart.IsEnabled = true;
            BtnDefault.IsEnabled = true;
        }
    }

    private void UpdateProgress(int percent, string status)
    {
        ProgressBarMain.Value = percent;
        TxtPercent.Text = $"{percent}%";
        TxtStatus.Text = status;
    }

    private static async Task RunDiskpartAsync(string scriptPath)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "diskpart.exe",
            Arguments = $"/s "{scriptPath}"",
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        using var proc = Process.Start(psi)!;
        await proc.WaitForExitAsync();
        if (proc.ExitCode != 0) throw new Exception(await proc.StandardError.ReadToEndAsync());
    }
}
