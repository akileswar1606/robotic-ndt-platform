using RoboticNdt.Core;

namespace RoboticNdt.Simulation;

/// <summary>
/// Deterministic robot simulator. It updates its reported pose when a target
/// is reached; it is not a kinematic model and does not check reachability,
/// singularities, joint limits, or collisions.
/// </summary>
public sealed class SimulatedRobotController : IRobotController
{
    private readonly TimeSpan _moveDelay;
    private readonly object _sync = new();
    private CartesianPose _actualPose = new(0, 0, 300, 180, 0, 180);
    private Dictionary<string, double> _externalAxes = new(StringComparer.OrdinalIgnoreCase);
    private bool _connected;

    public SimulatedRobotController(
        string robotId = "Robot_01",
        TimeSpan? moveDelay = null)
    {
        RobotId = robotId;
        _moveDelay = moveDelay ?? TimeSpan.FromMilliseconds(40);
    }

    public string RobotId { get; }

    public Task ConnectAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _connected = true;
        return Task.CompletedTask;
    }

    public async Task MoveLinearAsync(
        MotionTarget target,
        CancellationToken cancellationToken = default)
    {
        EnsureConnected();

        if (string.IsNullOrWhiteSpace(target.Name))
            throw new ArgumentException("A target name is required.", nameof(target));

        await Task.Delay(_moveDelay, cancellationToken);

        lock (_sync)
        {
            _actualPose = target.Pose;
            _externalAxes = target.ExternalAxes is null
                ? new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase)
                : new Dictionary<string, double>(
                    target.ExternalAxes,
                    StringComparer.OrdinalIgnoreCase);
        }
    }

    public Task<CartesianPose> GetActualPoseAsync(
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        EnsureConnected();

        lock (_sync)
            return Task.FromResult(_actualPose);
    }

    public Task<IReadOnlyDictionary<string, double>> GetExternalAxisPositionsAsync(
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        EnsureConnected();

        lock (_sync)
        {
            IReadOnlyDictionary<string, double> snapshot =
                new Dictionary<string, double>(_externalAxes, StringComparer.OrdinalIgnoreCase);
            return Task.FromResult(snapshot);
        }
    }

    public Task DisconnectAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _connected = false;
        return Task.CompletedTask;
    }

    private void EnsureConnected()
    {
        if (!_connected)
            throw new InvalidOperationException($"Robot '{RobotId}' is not connected.");
    }
}
