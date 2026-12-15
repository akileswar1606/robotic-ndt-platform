# RobotStudio virtual-controller test

`NdtVirtualTest.mod` is a small RAPID example for checking that a virtual ABB robot can execute a simple inspection-like path.

## Before using the module

1. Create or open a RobotStudio station with the intended ABB robot.
2. If testing a track, add and configure the correct linear external-axis mechanism and its mechanical-unit relationship to the robot.
3. Confirm the station's tool, workobject, robot configuration, and external-axis mapping.
4. Adapt the sample robtargets to positions that are valid in your virtual station.
5. If no external axis is configured, replace the sample external-axis values with the unused-axis marker `9E9`.

The coordinates and orientations in the sample are placeholders. They are not guaranteed to be reachable or collision-free for your robot model.

## What this test proves

- The RAPID module can be loaded and interpreted by the virtual controller.
- The virtual robot can execute the adapted target sequence.
- A configured external axis can be included in target data when the station is set up for coordinated motion.

## What it does not prove

- It does not connect the C# demo to the RobotStudio virtual controller.
- It does not validate CAD-to-part registration, robot reachability for arbitrary CAD surfaces, collision clearance, UT physics, or acquisition timing.
- It does not replace the cell's safety engineering or commissioning process.

## Next integration step

After the virtual station and external-axis configuration are known, add an ABB adapter behind `IRobotController`. Choose the communication route based on the installed RobotStudio/RobotWare version and available controller options (for example, the applicable ABB PC SDK or Robot Web Services capabilities). Keep the simulated adapter available so application development does not depend on the virtual controller being online.
