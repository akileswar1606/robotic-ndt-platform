# Robotic NDT Desktop

Initial Windows WPF application for connecting to an ABB OmniCore controller using ABB PC SDK.

## Target environment

- ABB OmniCore 250XT
- RobotWare 8.1.0
- RobotStudio / Virtual Controller for initial development
- ABB PC SDK 2026.1 or a compatible PC SDK release
- Windows 11
- .NET 10 SDK and Visual Studio 2026 (or another IDE with .NET 10 WPF support)

ABB PC SDK 2026.1 supports standalone applications targeting .NET 10 and .NET Framework 4.8. This desktop project targets .NET 10.

## Install ABB PC SDK

Install the PC SDK version compatible with your RobotWare/controller environment. The default ABB installation location is commonly:

`C:\Program Files (x86)\ABB\SDK\PCSDK 2026.1`

In the application, set **PC SDK Installation Folder** to the folder that contains `ABB.Robotics.Controllers.PC.dll`.

## Run

From the repository root:

```powershell
dotnet run --project src\RoboticNdt.Desktop\RoboticNdt.Desktop.csproj
```

## First connection test

1. Start your RobotStudio station and its OmniCore RobotWare 8.1.0 Virtual Controller.
2. Confirm the Virtual Controller is running and note its IP address. Use the actual VC address shown by RobotStudio; do not assume it is always `127.0.0.1`.
3. Start this desktop application.
4. Enter the Virtual Controller IP and PC SDK folder.
5. Select **Discover**, then **Connect**.
6. Check the event log and controller state / operating mode fields.

For a real OmniCore controller, ABB PC SDK documentation specifies RobotWare option **3119-1 RobotStudio Connect** and a configured network path between the PC and controller. The virtual-controller development model does not require this option.

## Current scope and limitations

- Controller discovery and standalone connection are implemented through late-bound ABB PC SDK calls.
- The application attempts to log on using `UserInfo.DefaultUser`; controller account/security policy may require a different configured user.
- This first build reads connection identity, controller state and operating mode only.
- Robot motion, RAPID program loading, write access / Control Station registration, external-axis feedback, and real UT hardware are not enabled yet.
- Simulated UT remains in the separate simulation project; it is not yet wired into this desktop screen.
- This project has not yet been compiled against the user's local ABB PC SDK installation or tested against their Virtual Controller. Validate the SDK folder and connection on the development PC before relying on it.

## Safety

This is a connection and status prototype, not a safety-rated control system. It does not replace the ABB safety system, risk assessment, guarding, interlocks, or approved operating procedures. Motion commands are intentionally absent.
