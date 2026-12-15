# Robotic NDT Platform

A modular starting point for CAD-based robotic NDT inspection. The first development slice focuses on ABB-style robot motion abstraction, configurable external-axis positions, and ultrasonic inspection simulation.

## Current prototype

- Robot-control interface separated from the inspection workflow.
- Simulated robot controller for repeatable path-execution tests.
- Simulated UT instrument producing synthetic A-scan waveforms and a configurable indication region.
- Inspection runner associates each UT acquisition with the robot's reported pose and external-axis positions.
- A sample RAPID module for adapting a scan path to an ABB RobotStudio virtual controller.

> The simulator is not a validated NDT instrument model. Synthetic amplitudes and waveforms are for software integration and UI/path testing only.

## Requirements

- .NET 8 SDK
- ABB RobotStudio for the optional virtual-controller exercise

## Run the simulation

From the repository root:

```bash
dotnet run --project src/RoboticNdt.Demo/RoboticNdt.Demo.csproj
```

The demo creates a linear scan path, assigns a sample external-axis position to each target, runs the simulated robot, acquires synthetic UT A-scans, and prints the resulting measurements.

## RobotStudio virtual test

See [RobotStudio/README.md](RobotStudio/README.md) and [RobotStudio/NdtVirtualTest.mod](RobotStudio/NdtVirtualTest.mod).

The RAPID module is an adaptable example, not a machine-ready program. Robot targets, tool, workobject, robot configuration, external-axis mapping, and mechanical-unit setup must match your RobotStudio station. The C# demo does not yet connect to RobotStudio.

## Planned architecture

```text
src/
  RoboticNdt.Core/       Domain models and device contracts
  RoboticNdt.Simulation/ Simulated robot and UT implementations
  RoboticNdt.Demo/       Runnable integration demo
RobotStudio/             RAPID virtual-controller example
```

## Important coordinate-frame rule

CAD coordinates, registered workpiece coordinates, ABB WorkObject coordinates, robot base coordinates, and external-axis coordinates must be modelled explicitly. An ABB WorkObject by itself does not prove that the imported CAD model is aligned to the physical part. A registration/calibration workflow will be added before production path execution.

## Roadmap

1. Robot and UT simulation contracts.
2. CAD import and coordinate-frame registration.
3. ABB virtual-controller communication adapter.
4. External-axis-aware path planning and validation.
5. UT acquisition synchronization and C-scan generation.
6. Hardware-specific drivers and validated commissioning workflow.

## Safety

This repository is an R&D software prototype. It does not implement or replace robot safety functions, safety-rated PLC logic, guarding, interlocks, risk assessment, or the controller's safety configuration.