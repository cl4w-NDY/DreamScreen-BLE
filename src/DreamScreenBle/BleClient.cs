using System.Text;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.Advertisement;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Storage.Streams;

namespace DreamScreenBle;

public sealed class BleClient : IDisposable
{
    private readonly object gate = new();
    private readonly Dictionary<string, string> pending = [];
    private readonly List<string> order = [];
    private bool pumping;

    private BluetoothLEDevice? device;
    private GattSession? session;
    private GattCharacteristic? command;
    private GattCharacteristic? response;
    private GattWriteOption writeOption;

    public event Action<Update>? Received;
    public event Action? Disconnected;
    public event Action<string>? Failed;

    public string? Name => device?.Name;

    private static readonly string AddressFile = Path.Combine(AppData.Folder, "box.txt");

    public async Task ConnectAsync(TimeSpan scanTime)
    {
        Close();
        if (File.Exists(AddressFile) && ulong.TryParse(File.ReadAllText(AddressFile), out var known))
        {
            AppData.Log($"Direkt verbinden mit {known:X12}");
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            try
            {
                await OpenAsync(known, timeout.Token);
                return;
            }
            catch (Exception ex)
            {
                AppData.Log("Direkt verbinden fehlgeschlagen: " + ex.Message);
                Close();
            }
        }

        AppData.Log("Suche Box");
        var address = await ScanAsync(scanTime)
            ?? throw new InvalidOperationException("Keine Box gefunden. Ist das Handy noch verbunden?");
        AppData.Log($"Box gefunden: {address:X12}");
        await OpenAsync(address, CancellationToken.None);
    }

    private async Task OpenAsync(ulong address, CancellationToken token)
    {
        device = await BluetoothLEDevice.FromBluetoothAddressAsync(address).AsTask(token)
            ?? throw new InvalidOperationException("Box gefunden, aber Verbindung abgelehnt.");
        session = await GattSession.FromDeviceIdAsync(device.BluetoothDeviceId).AsTask(token);
        session.MaintainConnection = true;
        session.SessionStatusChanged += OnSessionStatusChanged;

        var services = await device.GetGattServicesForUuidAsync(Protocol.Service, BluetoothCacheMode.Uncached).AsTask(token);
        var service = services.Status == GattCommunicationStatus.Success ? services.Services.FirstOrDefault() : null;
        if (service is null)
            throw new InvalidOperationException("DreamScreen-Dienst nicht erreichbar (" + services.Status + ").");

        command = await GetCharacteristic(service, Protocol.CommandChar, token);
        response = await GetCharacteristic(service, Protocol.ResponseChar, token);
        writeOption = command.CharacteristicProperties.HasFlag(GattCharacteristicProperties.Write)
            ? GattWriteOption.WriteWithResponse
            : GattWriteOption.WriteWithoutResponse;

        response.ValueChanged += OnValueChanged;
        var cccd = await response.WriteClientCharacteristicConfigurationDescriptorAsync(
            GattClientCharacteristicConfigurationDescriptorValue.Notify).AsTask(token);
        if (cccd != GattCommunicationStatus.Success)
            throw new InvalidOperationException("Rückmeldungen der Box nicht aktivierbar (" + cccd + ").");

        device.ConnectionStatusChanged += OnConnectionStatusChanged;
        File.WriteAllText(AddressFile, address.ToString());
        AppData.Log($"Verbunden mit {device.Name} ({address:X12})");
        foreach (var read in Protocol.ReadState)
            Send(read);
    }

    public void Send(string cmd)
    {
        lock (gate)
        {
            var key = cmd[..3];
            if (!pending.ContainsKey(key))
                order.Add(key);
            pending[key] = cmd;
            if (pumping)
                return;
            pumping = true;
        }
        _ = PumpAsync();
    }

    public void Dispose() => Close();

    private async Task PumpAsync()
    {
        while (true)
        {
            string cmd;
            GattCharacteristic target;
            lock (gate)
            {
                if (order.Count == 0 || command is null)
                {
                    order.Clear();
                    pending.Clear();
                    pumping = false;
                    return;
                }
                target = command;
                cmd = pending[order[0]];
                pending.Remove(order[0]);
                order.RemoveAt(0);
            }
            try
            {
                var status = await target.WriteValueAsync(
                    ToBuffer(Encoding.ASCII.GetBytes(cmd)), writeOption);
                if (status != GattCommunicationStatus.Success)
                {
                    AppData.Log($"Befehl {cmd} nicht angekommen: {status}");
                    Failed?.Invoke("Befehl nicht angekommen (" + status + ").");
                }
            }
            catch (Exception ex)
            {
                AppData.Log($"Befehl {cmd} fehlgeschlagen: {ex.Message}");
                Failed?.Invoke(ex.Message);
            }
        }
    }

    private static async Task<ulong?> ScanAsync(TimeSpan scanTime)
    {
        var found = new TaskCompletionSource<ulong?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var watcher = new BluetoothLEAdvertisementWatcher { ScanningMode = BluetoothLEScanningMode.Active };
        watcher.Received += (_, e) =>
        {
            var ad = e.Advertisement;
            if (ad.LocalName.Contains("DreamScreen", StringComparison.OrdinalIgnoreCase)
                || ad.ServiceUuids.Contains(Protocol.Service))
                found.TrySetResult(e.BluetoothAddress);
        };
        watcher.Stopped += (_, e) =>
        {
            if (e.Error != BluetoothError.Success)
                found.TrySetException(new InvalidOperationException("Bluetooth nicht verfügbar (" + e.Error + ")."));
        };
        watcher.Start();
        var winner = await Task.WhenAny(found.Task, Task.Delay(scanTime));
        watcher.Stop();
        return winner == found.Task ? await found.Task : null;
    }

    private static async Task<GattCharacteristic> GetCharacteristic(GattDeviceService service, Guid uuid, CancellationToken token)
    {
        var result = await service.GetCharacteristicsForUuidAsync(uuid, BluetoothCacheMode.Uncached).AsTask(token);
        return result.Status == GattCommunicationStatus.Success && result.Characteristics.Count > 0
            ? result.Characteristics[0]
            : throw new InvalidOperationException($"Merkmal {uuid} fehlt ({result.Status}).");
    }

    private static IBuffer ToBuffer(byte[] bytes)
    {
        var writer = new DataWriter();
        writer.WriteBytes(bytes);
        return writer.DetachBuffer();
    }

    private void OnValueChanged(GattCharacteristic sender, GattValueChangedEventArgs args)
    {
        var reader = DataReader.FromBuffer(args.CharacteristicValue);
        var bytes = new byte[reader.UnconsumedBufferLength];
        reader.ReadBytes(bytes);
        foreach (var update in Protocol.Parse(Encoding.ASCII.GetString(bytes)))
            Received?.Invoke(update);
    }

    private void OnSessionStatusChanged(GattSession sender, GattSessionStatusChangedEventArgs args) =>
        AppData.Log($"GATT-Sitzung: {args.Status}, Fehler: {args.Error}");

    private void OnConnectionStatusChanged(BluetoothLEDevice sender, object args)
    {
        AppData.Log($"Verbindungsstatus: {sender.ConnectionStatus}");
        if (sender.ConnectionStatus != BluetoothConnectionStatus.Disconnected)
            return;
        Close();
        Disconnected?.Invoke();
    }

    private void Close()
    {
        lock (gate)
        {
            if (response is not null)
                response.ValueChanged -= OnValueChanged;
            if (device is not null)
                device.ConnectionStatusChanged -= OnConnectionStatusChanged;
            command = null;
            response = null;
            if (session is not null)
                session.SessionStatusChanged -= OnSessionStatusChanged;
            session?.Dispose();
            session = null;
            device?.Dispose();
            device = null;
        }
    }
}
