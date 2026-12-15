using RoboticNdt.Core;

namespace RoboticNdt.Simulation;

/// <summary>
/// Basic sequential inspection orchestration for simulation and early
/// integration tests. Production synchronization will need controller and
/// UT timestamps/triggers with a measured timing-error budget.
/// </summary>
public sealed class InspectionRunner
{
    private readonly IRobotController _robot;
    private readonly IUtDevice _ut;
    private readonly UtAcquisitionSettings _settings;

    public InspectionRunner(
        IRobotController robot,
        IUtDevice ut,
        UtAcquisitionSettings? settings = null)
    {
        _robot = robot;
        _ut = ut;
        _settings = settings ?? new UtAcquisitionSettings();
    }

    public async Task<InspectionResult> RunAsync(
        IReadOnlyList<MotionTarget> path,
        CancellationToken cancellationToken = default)
    {
        if (path.Count == 0)
            throw new ArgumentException("The inspection path contains no targets.", nameof(path));

        var startedAt = DateTimeOffset.UtcNow;
        var samples = new List<InspectionSample>(path.Count);
        var robotConnected = false;
        var utConnected = false;

        try
        {
            await _robot.ConnectAsync(cancellationToken);
            robotConnected = true;

            await _ut.ConnectAsync(cancellationToken);
            utConnected = true;

            await _ut.ConfigureAsync(_settings, cancellationToken);

            foreach (var target in path)
            {
                cancellationToken.ThrowIfCancellationRequested();

                await _robot.MoveLinearAsync(target, cancellationToken);

                // Read actual feedback after the simulated/real controller reports motion complete.
                var actualPose = await _robot.GetActualPoseAsync(cancellationToken);
                var externalAxes = await _robot.GetExternalAxisPositionsAsync(cancellationToken);
                var aScan = await _ut.AcquireAsync(actualPose, cancellationToken);

                samples.Add(new InspectionSample(
                    target.Name,
                    aScan.Timestamp,
                    actualPose,
                    externalAxes,
                    aScan));
            }
        }
        finally
        {
            if (utConnected)
                await _ut.DisconnectAsync(CancellationToken.None);

            if (robotConnected)
                await _robot.DisconnectAsync(CancellationToken.None);
        }

        return new InspectionResult(
            Guid.NewGuid().ToString("N"),
            startedAt,
            DateTimeOffset.UtcNow,
            samples);
    }
}
