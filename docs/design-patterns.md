# Architecture and Design Patterns

This document shows the architecture and one UML class diagram for each use of a design pattern. The diagrams
contain only the classes and members that matter for the pattern. The reasons for choosing each pattern are
described in the documents on the [arm](arm-and-kinematics.md#design-patterns) and on
[control](control-sensors-gui.md#design-patterns).

In the class diagrams, `+` is public, `#` protected, `~` internal and `-` private. Abstract
classes and methods are in italics, and static methods are underlined.

## High-level architecture

![High-level architecture](uml/architecture.png)

A dashed arrow means "depends on". All dependencies between the two layers point from Unity to the core. Control and sensors
know the arm only through `IRobotArm`, and sensors reach control only through events.

To keep the diagram readable, it leaves out the arrows of `ArmSystem`, which knows almost every module, and a few
dependencies on single types, such as the enum `ArmStateId`.

## Main classes

![Main classes of the project](uml/overview.png)

This class diagram shows how the main classes of all modules work together. Interfaces have the colour of the module
they belong to by topic. `QueuePresenter` stands for all four presenters, and `ContactSensor` with `ContactAdapter` for
all sensors that measure something in the scene. Less important classes and relations are left out. The following
sections show the details.

## Overview of the patterns

| Pattern | Used for |
|---|---|
| [Command](#command) | Actions in the queue |
| State | Behaviour of the [arm](#state-arm) and the [gripper](#state-gripper) |
| [Observer](#observer) | Events from sensors and control |
| [Model-View-Presenter](#model-view-presenter) | GUI |
| [Composite](#composite) | Structure of the arm |
| Strategy | [Inverse kinematics](#strategy-inverse-kinematics) and [grip rules](#strategy-grip-rules) |
| [Builder](#builder) | Assembling a valid arm |
| [Factory](#factory) | Creating joints, grippers, sensors and commands |
| [Facade](#facade) | Simple access to the arm |
| [Template Method](#template-method) | Shared steps of commands and sensors |
| [Adapter](#adapter) | Connecting Unity's physics to the sensors |

## Command

![Command: class diagram](uml/command.png)

| Role | Class |
|---|---|
| Command | `ICommand` |
| Concrete commands | `MoveToCommand`, `MoveJointCommand`, `HomeCommand`, `GripCommand`, `ReleaseCommand`, `WaitCommand` |
| Invoker | `CommandScheduler` |
| Receiver | `IRobotArm` |

## State: arm

![State: arm: class diagram](uml/state-arm.png)

| Role | Class |
|---|---|
| Context | `ArmController` |
| State | `ArmState` |
| Concrete states | `IdleState`, `PausedState`, `ExecutingState`, `EmergencyStopState` |

Each state shows only the methods it overrides. Everything else does what `ArmState` defines, which is usually nothing.
The transitions are shown in the [state diagram](control-sensors-gui.md#arm-states).

## State: gripper

![State: gripper: class diagram](uml/state-gripper.png)

![States of the gripper](uml/gripper-states.png)

| Role | Class |
|---|---|
| Context | `RobotGripper`, which the states see as `IGripperContext` |
| State | `IGripperState` |
| Concrete states | `OpenGripperState`, `ClosingGripperState`, `HoldingGripperState`, `OpeningGripperState` |

## Observer

![Observer: class diagram](uml/observer.png)

| Role | Class |
|---|---|
| Subject | `EventBus`, on behalf of all publishers |
| Observers | `SafetyMonitor`, `GripInterlock`, `SensorPresenter` |
| Message | Classes that implement `IArmEvent`. Three of eleven are shown. |

This is the publish-subscribe form of Observer. Publishers and observers know the bus, but not each other. The only
exception is `SafetyMonitor`, which calls `ArmController` to stop the arm.

## Model-View-Presenter

The joint panel is shown as an example.

![Model-View-Presenter: class diagram](uml/model-view-presenter.png)

| Role | Class |
|---|---|
| Model | `ArmController`, `IRobotArm` |
| View | `JointPanel`, which the presenter sees as `IJointPanelView` |
| Presenter | `JointPresenter` |

The view reports user input through the events `JointChanged` and `RecordRequested`. The other three panels have the
same structure:

| View interface | Panel | Presenter |
|---|---|---|
| `ICommandPanelView` | `CommandPanel` | `CommandPresenter` |
| `IQueuePanelView` | `QueuePanel` | `QueuePresenter` |
| `ISensorPanelView` | `SensorPanel` | `SensorPresenter` |

## Composite

![Composite: class diagram](uml/composite.png)

| Role | Class |
|---|---|
| Component | `IArmComponent` |
| Composite | `ArmSegment` |
| Leaf | `EndEffectorNode` |

## Strategy: inverse kinematics

![Strategy: inverse kinematics: class diagram](uml/strategy-inverse-kinematics.png)

| Role | Class |
|---|---|
| Context | `RobotArmFacade` |
| Strategy | `IIKSolver` |
| Concrete strategies | `FABRIKSolver`, `CCDSolver`, `FallbackSolver` (tries other solvers in order) |

## Strategy: grip rules

![Strategy: grip rules: class diagram](uml/strategy-grip-rules.png)

| Role | Class |
|---|---|
| Context | `RobotGripper` |
| Strategy | `IGripStrategy` |
| Concrete strategies | `ParallelGripStrategy`, `VacuumGripStrategy`, `MagneticGripStrategy` |

## Builder

![Builder: class diagram](uml/builder.png)

| Role | Class |
|---|---|
| Director | `ArmConfigLoader`, which takes the steps from the JSON file |
| Builder | `ArmBuilder` |
| Product | `AssembledArm` |

There is no abstract builder, because only one kind of product is built.

## Factory

`JointFactory` is shown as an example.

![Factory: class diagram](uml/factory.png)

| Factory | Product | How the type is chosen |
|---|---|---|
| `JointFactory` | `IJoint` | Type name in the JSON file |
| `GripperFactory` | `RobotGripper` with an `IGripStrategy` | Type name in the JSON file |
| `SensorFactory` | `ISensor` | Type name in a `SensorConfig` |
| `CommandFactory` | `ICommand` | One method for each command |

These are simple factories and not the Factory Method pattern, because no subclass decides what is created. The first
three keep a list of types, so a new type is registered instead of adding a case to a `switch`.

## Facade

![Facade: class diagram](uml/facade.png)

| Role | Class |
|---|---|
| Clients | Commands, presenters and sensors. One example of each is shown. |
| Facade | `RobotArmFacade`, used through `IRobotArm` |
| Subsystem | `AssembledArm`, `ForwardKinematics`, `IIKSolver` |

## Template Method

![Template Method: class diagram](uml/template-method.png)

| Template method | Fixed steps | Steps filled in by subclasses |
|---|---|---|
| `CommandBase.Execute` | Start once, count the time, update the status | `OnStart`, `OnTick` |
| `JointMotionCommand.OnStart` | Save the pose, find the goal pose, return to the start | `ApplyGoalPose` |
| `SensorBase.Update` | Measure, compare with the last result, report changes | `Measure`, `OnTriggered`, `OnCleared` |

`GripperCommand` works in the same way and is left out.

## Adapter

The contact sensor is shown as an example.

![Adapter: class diagram](uml/adapter.png)

| Role | Class |
|---|---|
| Client | `ContactSensor` |
| Target | `IContactSource` |
| Adapter | `ContactAdapter` |
| Adaptee | Unity's physics, called through the helper `NearbyObjects` |

`ProximityAdapter` provides `IDistanceSource` and `LoadAdapter` provides `ILoadSource` in the same way.
