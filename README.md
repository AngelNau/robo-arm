# Robot Arm Simulation

A 3D robot arm in Unity that runs queued commands, reacts to sensors and can be controlled by hand.
In the demo, the arm picks up a cube and carries it to a target. If it touches an obstacle on the way, it
makes an emergency stop.

## Install and start

1. Install **Unity 6000.6.10f1** with Unity Hub.
2. Clone the repository and add its folder to Unity Hub as a project. The first start takes a few minutes.
3. Open `Assets/Scenes/angel-scene.unity`.
4. Press **Play**. The interface is designed for a 16:9 Game view.

## Run the demo

1. Click **Pick & place demo**. Ten commands appear in the queue.
2. Click **Run / Resume**. The arm picks up the cube, touches the pillar and makes an emergency stop.
3. In Unity's Hierarchy, disable **Pillar**.
4. Click **Reset**, **Release** and **Run / Resume**. The cube drops to the floor.
5. Click **Pick & place demo** and **Run / Resume** again. The arm now brings the cube to the target.

The demo reads the cube's position when it is added to the queue, so wait until the cube lies still.

## Controls

| Panel | What it does |
|---|---|
| Joints | Sliders move a joint directly while no command is in progress. **Queue** adds a move to the joint's current value. |
| Add to queue | Adds a command. Positions are in meters, relative to the arm's base, with Y pointing up. |
| Queue | **Run / Resume**, **Pause** and **Step** (one command) control the queue. **Skip** drops the first command, **Clear** drops all, **Undo** reverts the last one. |
| EMERGENCY STOP / Reset | Stops at once and clears the queue. Nothing else works until **Reset** is clicked. |
| Sensors | Shows live readings and a log of all events. |

If a command fails, for example because a position is out of reach, the queue pauses. The command can then be
retried with **Run / Resume** or dropped with **Skip**. While the arm still touches an obstacle after a reset,
the queue does not run. Move the arm away with the sliders first.

## Change the arm

Arms are described by JSON files in `Assets/StreamingAssets/ArmConfigs`. To use another one, select
`RobotArmSystem` in the scene and change **Config File** on the `JsonArmSource` component. The IK method is
set there too.

| File | Arm |
|---|---|
| `four_dof_parallel.json` | Four rotating joints and a gripper with two jaws. Used by the demo. |
| `telescopic_magnetic.json` | Two rotating joints, one sliding joint and a magnet. It cannot reach closer than 1.5 m to its shoulder, so the demo's cube is too close for it. |

## Tests

Open **Window > General > Test Runner**, select **EditMode** and click **Run All**. The tests need no scene.

## Project structure

| Folder | Contents |
|---|---|
| `Assets/Scripts/Core` | All logic, in plain C#. This assembly cannot reference Unity. |
| `Assets/Scripts/Engine` | The Unity layer: drawing, physics queries and GUI panels |
| `Assets/Tests/EditMode` | Unit tests for the core |

## Documentation

- [Arm, kinematics and construction](docs/arm-and-kinematics.md)
- [Control, sensors and GUI](docs/control-sensors-gui.md)
- [AI usage and outside resources](docs/ai-and-resources.md)
