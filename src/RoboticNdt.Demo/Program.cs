using RoboticNdt.Core;
using RoboticNdt.Simulation;

var robot = new SimulatedRobotController(
    robotId: "Robot_01",
    moveDelay: TimeSpan.FromMilliseconds(35));

var ut = new SimulatedUtDevice(
    deviceId: "SIM-UT-001",
    indicationCenterX: 120.0,
    indicationCenterY: 0.0);

var runner = new InspectionRunner(
    robot,
    ut,
    new UtAcquisitionSettings(
        SampleCount: 256,
        SampleRateMHz: 100.0,
        GainDb: 20));

var path = Enumerable.Range(0, 11)
    .Select(index => new MotionTarget(
        Name: $"ScanPoint_{index + 1:00}",
        Pose: new CartesianPose(
            X: index * 20.0,
            Y: 0.0,
            Z: 100.0,
            Rx: 180.0,
            Ry: 0.0,
            Rz: 180.0),
        ExternalAxes: new Dictionary<string, double>
        {
            // Illustrative linear-track position in mm.
            ["Track_01"] = index * 10.0
        }))
    .ToArray();

Console.WriteLine("Robotic NDT Platform - simulation");
Console.WriteLine($"Robot: {robot.RobotId}");
Console.WriteLine($"UT: {ut.DeviceId}");
Console.WriteLine($"Targets: {path.Length}");
Console.WriteLine();

var result = await runner.RunAsync(path);

Console.WriteLine($"Inspection: {result.InspectionId}");
Console.WriteLine($"Duration: {(result.CompletedAt - result.StartedAt).TotalMilliseconds:F0} ms");
Console.WriteLine();
Console.WriteLine("Point       X(mm)     Track(mm)   UT peak(%)");

foreach (var sample in result.Samples)
{
    var track = sample.ExternalAxes.TryGetValue("Track_01", out var position)
        ? position
        : double.NaN;

    Console.WriteLine(
        $"{sample.TargetName,-12}{sample.ActualPose.X,7:F1}     {track,8:F1}      {sample.AScan.PeakAmplitude,8:F2}");
}

Console.WriteLine();
Console.WriteLine("Simulation complete. The UT values are synthetic and are not inspection results.");
