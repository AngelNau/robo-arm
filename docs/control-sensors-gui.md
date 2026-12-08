# Control, Sensors and GUI

This part of the project queues and runs commands, reacts to sensors and provides the user interface.
All decisions are made in plain C# (`Assets/Scripts/Core`, which cannot reference Unity). The Unity layer
(`Assets/Scripts/Engine`) only measures, displays and passes on input.

| Folder | Contents |
|---|---|
| `Core/Control` | Commands, scheduler, arm states, safety reactions, demo scenario |
| `Core/Events` | Event bus and event types |
| `Core/Sensors` | Sensors and their factory |
| `Core/Presentation` | Presenters and view interfaces |
| `Engine/Sensors` | Adapters that feed the sensors with physics data |
| `Engine/UI` | Panels, built with UI Toolkit |
| `Engine/ArmSystem.cs` | Creates and connects everything, and updates it once per frame |

## Class diagram

```mermaid
classDiagram
    class ICommand {
        <<interface>>
        Status
        Execute()
        Undo()
        Reset()
    }
    class ISensor {
        <<interface>>
        IsTriggered
        Reading
        Update()
    }
    class IEventBus {
        <<interface>>
        Subscribe()
        Unsubscribe()
        Publish()
    }
    class ArmState {
        <<abstract>>
        Run()
        Pause()
        Step()
        Update()
    }
    class CommandBase {
        <<abstract>>
    }
    class JointMotionCommand {
        <<abstract>>
    }
    class GripperCommand {
        <<abstract>>
    }
    class StoppedState {
        <<abstract>>
    }
    class SensorBase {
        <<abstract>>
    }

    ArmController --> ArmState
    ArmController --> CommandScheduler
    ArmController --> IEventBus
    CommandScheduler o-- ICommand
    CommandScheduler --> IEventBus
    SafetyMonitor --> ArmController
    SafetyMonitor ..> IEventBus
    IEventBus <|.. EventBus

    ArmState <|-- StoppedState
    StoppedState <|-- IdleState
    StoppedState <|-- PausedState
    ArmState <|-- ExecutingState
    ArmState <|-- EmergencyStopState

    ICommand <|.. CommandBase
    CommandBase <|-- JointMotionCommand
    CommandBase <|-- GripperCommand
    CommandBase <|-- WaitCommand
    JointMotionCommand <|-- MoveJointCommand
    JointMotionCommand <|-- MoveToCommand
    JointMotionCommand <|-- HomeCommand
    GripperCommand <|-- GripCommand
    GripperCommand <|-- ReleaseCommand
    GripCommand --> IGripPermission
    IGripPermission <|.. GripInterlock

    ISensor <|.. SensorBase
    SensorBase --> IEventBus
    SensorBase <|-- ProximitySensor
    SensorBase <|-- ContactSensor
    SensorBase <|-- LoadSensor
    SensorBase <|-- JointLimitSensor
```

## Sequence: executing a command

`ArmSystem.Update` drives everything. A command runs over several frames.

```mermaid
sequenceDiagram
    actor User
    participant View as QueuePanel
    participant Controller as ArmController
    participant State as ArmState
    participant Scheduler as CommandScheduler
    participant Command as MoveToCommand
    participant Arm as IRobotArm
    participant Bus as EventBus

    Note over Controller,Scheduler: A MoveToCommand is already queued
    User->>View: click Run
    View->>Controller: Run() (connected by QueuePresenter)
    Controller->>State: IdleState.Run(controller)
    State->>Controller: TransitionTo(ExecutingState)
    Controller->>Bus: Publish(ArmStateChanged)

    loop every frame while Executing
        Note over Controller: ArmSystem calls Update(dt)
        Controller->>State: ExecutingState.Update(controller, dt)
        State->>Scheduler: Advance(dt)
        opt command has not started
            Scheduler->>Bus: Publish(CommandStarted)
        end
        Scheduler->>Command: Execute(dt)
        opt first call
            Command->>Arm: MoveToTarget(target)
            Note over Command,Arm: Reads the goal joint values,<br/>then restores the start pose
        end
        Command->>Arm: SetJointValue(id, interpolated value)
        Command-->>Scheduler: finished?
        alt succeeded
            Scheduler->>Bus: Publish(CommandCompleted)
        else failed
            Scheduler->>Command: Undo()
            Scheduler->>Bus: Publish(CommandFailed)
        end
        Scheduler-->>State: status
        opt queue is empty
            State->>Controller: TransitionTo(IdleState)
        end
        opt command failed and is still queued
            State->>Controller: TransitionTo(PausedState)
        end
    end
```

If the target is unreachable, the command fails in its first call and the arm does not move.

## Sequence: collision to emergency stop

```mermaid
sequenceDiagram
    participant System as ArmSystem
    participant Sensor as ContactSensor
    participant Adapter as ContactAdapter
    participant Bus as EventBus
    participant Safety as SafetyMonitor
    participant Controller as ArmController
    participant Scheduler as CommandScheduler
    participant Log as SensorPresenter

    System->>Controller: Update(dt)
    Note over Controller: The arm moves into an obstacle
    System->>Sensor: Update(dt)
    Sensor->>Adapter: TouchedObstacle
    Adapter-->>Sensor: "Pillar"
    Sensor->>Bus: Publish(CollisionDetected)
    Bus->>Safety: CollisionDetected
    Safety->>Controller: EmergencyStop("collision with Pillar")
    Controller->>Scheduler: Clear()
    Controller->>Controller: TransitionTo(EmergencyStopState)
    Controller->>Bus: Publish(ArmStateChanged)
    Controller->>Bus: Publish(EmergencyStopTriggered)
    Note over Bus: Events published inside a handler wait<br/>until the current one is delivered
    Bus->>Log: CollisionDetected
    Bus->>Log: ArmStateChanged
    Bus->>Log: EmergencyStopTriggered
```

Sensors are read after the arm has moved, so the stop happens in the same frame as the collision.

## Arm states

```mermaid
stateDiagram-v2
    [*] --> Idle
    Idle --> Executing: Run or Step, if commands are queued
    Executing --> Idle: queue finished, or Clear
    Executing --> Paused: Pause, Step finished,<br/>command failed, or overload
    Paused --> Executing: Run or Step
    Paused --> Idle: Clear, or last command skipped
    Idle --> EmergencyStop: emergency stop
    Executing --> EmergencyStop: emergency stop
    Paused --> EmergencyStop: emergency stop
    EmergencyStop --> Idle: Reset
```

## Design patterns

### Command
**Where:** `ICommand`, the classes in `Core/Control/Commands`, and `CommandScheduler` as the invoker.

**Why:** Queueing, pausing, retrying and undoing an action require the action to be an object. The scheduler
runs any `ICommand` without knowing what it does. A command takes `dt` and reports whether it has finished,
because movements last many frames.

**Trade-off:** `Undo` restores the previous pose at once instead of driving back to it.

### State
**Where:** `ArmController` is the context. `IdleState`, `ExecutingState`, `PausedState` and
`EmergencyStopState` derive from `ArmState`.

**Why:** The same button means different things in different situations. Each state class contains only what it
allows, and ignores everything else by default. `EmergencyStopState`, for example, is safe because it overrides
almost nothing, not because every method checks a flag.

### Observer
**Where:** `EventBus`. Sensors, the scheduler and the controller publish. `SafetyMonitor`, `GripInterlock` and
`SensorPresenter` subscribe.

**Why:** A contact sensor does not know that an emergency stop exists. New reactions are added by subscribing,
without changing the sensor. The event log subscribes to `IArmEvent` and so shows new event types automatically.

**Trade-off:** The path from cause to effect is not visible in one place, which is why the collision sequence is
documented above.

### Model-View-Presenter
**Where:** Four presenters in `Core/Presentation`, each with one view interface that is implemented by a panel in
`Engine/UI`.

**Why:** Panels contain no control logic and never access the arm. The presenters do not use Unity, so they are
tested with fake views. One presenter per panel avoids a single class that knows the whole GUI.

### Supporting patterns
| Pattern | Where | Why |
|---|---|---|
| Template Method | `CommandBase`, `JointMotionCommand`, `GripperCommand`, `SensorBase` | Shared steps exist once. `HomeCommand` only defines its name and goal pose. |
| Factory | `SensorFactory`, `CommandFactory` | Sensors are created by type name. Callers do not handle a command's dependencies. |
| Adapter | `SensorAdapter` and its subclasses | Turns Unity physics queries into the small interfaces the core sensors need. |

## Metric: extension cost

**Definition:** the number of existing source files that must be edited to add a new part. Lower is better, and
the target is 0 to 1.

| New part | New files | Existing files edited | Basis |
|---|---|---|---|
| Sensor | 2 (sensor, adapter) | 1 (`SensorFactory`, one registration) | Measured in a trial, see below |
| Reaction to an event | 1 | 1 (`ArmSystem`, one line) | From the code structure |
| Command, without a button | 1 | 0 | From the code structure |
| Command, with a button | 1 | 4 (`CommandFactory`, `ICommandPanelView`, `CommandPresenter`, `CommandPanel`) | From the code structure |

**Trial:** a sensor that measures the gripper's height was added to a temporary copy of the project. It appeared in
the GUI with a live reading, without any change to the GUI, the event bus or `ArmSystem`. It was not kept.

**Assessment:** sensors, reactions and commands themselves meet the target. A command with its own button does not.
This is the cost of explicit view interfaces, and is accepted because it keeps the GUI replaceable and testable.

## Known limitations

- Only places with a `ContactAdapter` detect collisions. The prefab has one at the gripper, so the links and a
  carried object can pass through obstacles.
- Commands interpolate joint values, so the gripper moves along a curve and not a straight line.
- After an overload pauses the queue, the user can resume it with the same load.
