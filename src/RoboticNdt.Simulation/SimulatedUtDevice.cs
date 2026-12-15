using RoboticNdt.Core;

namespace RoboticNdt.Simulation;

/// <summary>
/// Generates repeatable synthetic A-scans. A Gaussian amplitude indication is
/// centred around the configured X/Y location. This is test data, not a
/// physically validated ultrasonic propagation or defect model.
/// </summary>
public sealed class SimulatedUtDevice : IUtDevice
{
    private UtAcquisitionSettings _settings = new();
    private bool _connected;

    public SimulatedUtDevice(
        string deviceId = "SIM-UT-001",
        double indicationCenterX = 120.0,
        double indicationCenterY = 0.0)
    {
        DeviceId = deviceId;
        IndicationCenterX = indicationCenterX;
        IndicationCenterY = indicationCenterY;
    }

    public string DeviceId { get; }
    public double IndicationCenterX { get; }
    public double IndicationCenterY { get; }

    public Task ConnectAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _connected = true;
        return Task.CompletedTask;
    }

    public Task ConfigureAsync(
        UtAcquisitionSettings settings,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        EnsureConnected();

        if (settings.SampleCount < 32)
            throw new ArgumentOutOfRangeException(
                nameof(settings), "SampleCount must be at least 32.");

        if (settings.SampleRateMHz <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(settings), "SampleRateMHz must be greater than zero.");

        _settings = settings;
        return Task.CompletedTask;
    }

    public async Task<UtAScan> AcquireAsync(
        CartesianPose actualPose,
        CancellationToken cancellationToken = default)
    {
        EnsureConnected();
        await Task.Delay(5, cancellationToken);

        var dx = (actualPose.X - IndicationCenterX) / 22.0;
        var dy = (actualPose.Y - IndicationCenterY) / 18.0;
        var indication = 72.0 * Math.Exp(-0.5 * (dx * dx + dy * dy));
        var backWall = 38.0;
        var samples = new double[_settings.SampleCount];

        for (var i = 0; i < samples.Length; i++)
        {
            var backWallEcho = backWall * Gaussian(i, 190, 5.0);
            var indicationEcho = indication * Gaussian(i, 92, 7.0);
            var deterministicNoise = 0.35 * Math.Sin(i * 0.37);
            samples[i] = Math.Clamp(
                backWallEcho + indicationEcho + deterministicNoise,
                0.0,
                100.0);
        }

        var peak = samples.Max();

        return new UtAScan(
            DateTimeOffset.UtcNow,
            peak,
            samples,
            DeviceId);
    }

    public Task DisconnectAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _connected = false;
        return Task.CompletedTask;
    }

    private static double Gaussian(double x, double center, double sigma)
    {
        var normalized = (x - center) / sigma;
        return Math.Exp(-0.5 * normalized * normalized);
    }

    private void EnsureConnected()
    {
        if (!_connected)
            throw new InvalidOperationException($"UT device '{DeviceId}' is not connected.");
    }
}
