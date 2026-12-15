namespace RoboticNdt.Core;

/// <summary>
/// Hardware-independent robot contract. A future ABB adapter can implement
/// this using the selected ABB communication method and controller options.
/// </summary>
public interface IRobotController
{
    string RobotId { get; }

    Task ConnectAsync(CancellationToken cancellationToken = default);

    Task MoveLinearAsync(
        MotionTarget target,
        CancellationToken cancellationToken = default);

    Task<CartesianPose> GetActualPoseAsync(
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<string, double>> GetExternalAxisPositionsAsync(
        CancellationToken cancellationToken = default);

    Task DisconnectAsync(CancellationToken cancellationToken = default);
}

/// <summary>Hardware-independent ultrasonic acquisition contract.</summary>
public interface IUtDevice
{
    string DeviceId { get; }

    Task ConnectAsync(CancellationToken cancellationToken = default);

    Task ConfigureAsync(
        UtAcquisitionSettings settings,
        CancellationToken cancellationToken = default);

    Task<UtAScan> AcquireAsync(
        CartesianPose actualPose,
        CancellationToken cancellationToken = default);

    Task DisconnectAsync(CancellationToken cancellationToken = default);
}
