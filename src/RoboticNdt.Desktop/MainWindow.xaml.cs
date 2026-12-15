using System.Windows;

namespace RoboticNdt.Desktop;

public partial class MainWindow : Window
{
    private readonly AbbPcSdkConnector _abb = new();
    private IReadOnlyList<DiscoveredController> _discovered = Array.Empty<DiscoveredController>();

    public MainWindow()
    {
        InitializeComponent();
        AddLog("Application started. Select your ABB PC SDK installation folder.");
    }

    private void Discover_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            _discovered = _abb.Discover(SdkFolderBox.Text.Trim());
            AddLog($"Discovery completed. Controllers found: {_discovered.Count}.");
            foreach (var item in _discovered)
                AddLog($"{item.Name} | {item.IpAddress} | {item.Availability}");

            var match = _discovered.FirstOrDefault(x =>
                string.Equals(x.IpAddress, IpAddressBox.Text.Trim(), StringComparison.OrdinalIgnoreCase));
            if (match is not null)
            {
                ControllerNameText.Text = match.Name;
                ControllerIpText.Text = match.IpAddress;
                AddLog("Configured IP matches a discovered controller.");
            }
            else
            {
                AddLog("Configured IP was not found in the discovery results.");
            }
        }
        catch (Exception ex)
        {
            AddLog("DISCOVERY ERROR: " + RootMessage(ex));
            SetDisconnected();
        }
    }

    private async void Connect_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            // Read WPF controls on the UI thread before starting background work.
            var sdkFolder = SdkFolderBox.Text.Trim();
            var ipAddress = IpAddressBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(sdkFolder))
                throw new InvalidOperationException("Enter the ABB PC SDK installation folder.");
            if (string.IsNullOrWhiteSpace(ipAddress))
                throw new InvalidOperationException("Enter the controller IP address.");

            SetBusy(true);
            AddLog("Connecting through ABB PC SDK...");
            await Task.Run(() => _abb.Connect(sdkFolder, ipAddress));
            var snapshot = await Task.Run(_abb.ReadSnapshot);

            ConnectionStateText.Text = "Connected";
            ControllerNameText.Text = snapshot.Name;
            ControllerIpText.Text = IpAddressBox.Text.Trim();
            ControllerStateText.Text = snapshot.State;
            OperatingModeText.Text = snapshot.OperatingMode;
            AddLog($"Connected to {snapshot.Name}.");
            AddLog($"Controller state: {snapshot.State}; operating mode: {snapshot.OperatingMode}.");
        }
        catch (Exception ex)
        {
            AddLog("CONNECTION ERROR: " + RootMessage(ex));
            SetDisconnected();
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void Disconnect_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            _abb.Disconnect();
            SetDisconnected();
            AddLog("Controller disconnected.");
        }
        catch (Exception ex)
        {
            AddLog("DISCONNECT ERROR: " + RootMessage(ex));
        }
    }

    private void SetDisconnected()
    {
        ConnectionStateText.Text = "Disconnected";
        ControllerStateText.Text = "—";
        OperatingModeText.Text = "—";
    }

    private void SetBusy(bool busy)
    {
        IsEnabled = !busy;
        if (busy) ConnectionStateText.Text = "Connecting...";
    }

    private void AddLog(string message)
    {
        LogBox.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");
        LogBox.ScrollToEnd();
    }

    private static string RootMessage(Exception exception)
    {
        while (exception.InnerException is not null) exception = exception.InnerException;
        return exception.Message;
    }

    protected override void OnClosed(EventArgs e)
    {
        _abb.Dispose();
        base.OnClosed(e);
    }
}
