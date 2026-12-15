namespace RoboticNdt.Core;

/// <summary>
/// Cartesian pose expressed in millimetres and Euler angles in degrees.
/// The coordinate frame must be documented by the caller; this prototype
/// does not silently assume CAD, WorkObject, or robot-base coordinates.
/// </summary>
public sealed record CartesianPose(
    double X,
    double Y,
    double Z,
    double Rx,
    double Ry,
    double Rz);

/// <summary>
/// One requested inspection target. External-axis values are keyed by the
/// configured axis ID, for example "Track_01". Values use the units configured
/// for that axis in the machine configuration (typically mm for a linear track).
/// </summary>
public sealed record MotionTarget(
    string Name,
    CartesianPose Pose,
    IReadOnlyDictionary<string, double>? ExternalAxes = null);

public sealed record UtAcquisitionSettings(
    int SampleCount = 256,
    double SampleRateMHz = 100.0,
    int GainDb = 20);

/// <summary>A single synthetic or instrument-provided ultrasonic A-scan.</summary>
public sealed record UtAScan(
    DateTimeOffset Timestamp,
    double PeakAmplitude,
    IReadOnlyList<double> Samples,
    string DeviceId);

/// <summary>
/// Associates acquired UT data with the actual robot pose reported after motion.
/// </summary>
public sealed record InspectionSample(
    string TargetName,
    DateTimeOffset Timestamp,
    CartesianPose ActualPose,
    IReadOnlyDictionary<string, double> ExternalAxes,
    UtAScan AScan);

public sealed record InspectionResult(
    string InspectionId,
    DateTimeOffset StartedAt,
    DateTimeOffset CompletedAt,
    IReadOnlyList<InspectionSample> Samples);
