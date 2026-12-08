# Robot Arm Simulation

A 3D robot arm in Unity that runs queued commands, reacts to sensors and can be controlled by hand.
In the demo, the arm picks up a cube and carries it to a target. If it touches an obstacle on the way, it
makes an emergency stop.

## How to run

### In the Unity editor (recommended)

The full demo needs the editor, because the obstacle is switched off there.

1. Install [Unity Hub](https://unity.com/download) and, through it, **Unity 6000.6.10f1**.
2. Clone the repository.
3. In Unity Hub, click **Add**, select the cloned folder and open the project. The first start takes a few minutes.
4. In the Project window, open `Assets/Scenes/demo-scene.unity`.
5. Set the Game view to **16:9** and press **Play**.

### As a standalone app

The repository does not contain a finished app. To create one:

1. Open the project in Unity and select **File > Build Profiles**.
2. Select your platform and click **Build**.
3. Save the app in a folder named `build` in the project folder. Git ignores this folder.
4. Start the app from there. On Linux, with the file name you chose: `./build/<name>.x86_64`

Keep all files in `build` together, because the app needs them. The pillar cannot be switched off in the app, so the
demo ends with the emergency stop.

## Run the demo

1. Click **Pick & place demo**. Ten commands appear in the queue.
2. Click **Run / Resume**. The arm picks up the cube, touches the pillar and makes an emergency stop.
3. In Unity's Hierarchy, select **Pillar** and clear the checkbox next to its name in the Inspector.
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

- [Architecture and design patterns](docs/design-patterns.md)
- [Arm, kinematics and construction](docs/arm-and-kinematics.md)
- [Control, sensors and GUI](docs/control-sensors-gui.md)
- [Evaluation](docs/evaluation.md)
