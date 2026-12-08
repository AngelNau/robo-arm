# Arm, Kinematics and Construction

This part of the project describes the arm, calculates its movement and builds it from a file.
It is plain C# in `Assets/Scripts/Core`. Only drawing the arm and finding objects near the gripper need Unity.

| Folder | Contents |
|---|---|
| `Core/Model` | Joints, segments and the gripper |
| `Core/Kinematics` | Forward kinematics and the IK solvers |
| `Core/Construction` | Builder, factories and JSON loading |
| `Core/Facade` | `RobotArmFacade`, the arm as the rest of the program sees it |
| `Engine/JsonArmSource.cs` | Connects the arm to the Unity scene |
| `Engine/View` | Draws the arm and the gripper |

## Class diagram: arm structure and kinematics

```mermaid
classDiagram
    class IRobotArm {
        <<interface>>
        Joints
        Gripper
        SetJointValue()
        MoveToTarget()
        ResetToHome()
    }
    class IArmComponent {
        <<interface>>
        LocalTransform
        WorldTransform
        Children
        UpdateWorldTransform()
        Traverse()
    }
    class IJoint {
        <<interface>>
        CurrentValue
        MinLimit
        MaxLimit
        SetValue()
        GetLocalTransform()
        TryGetStep()
    }
    class IIKSolver {
        <<interface>>
        Solve()
    }
    class JointBase {
        <<abstract>>
    }
    class ArmComponentBase {
        <<abstract>>
    }

    IRobotArm <|.. RobotArmFacade
    RobotArmFacade --> AssembledArm
    RobotArmFacade --> ForwardKinematics
    RobotArmFacade --> IIKSolver
    AssembledArm --> ArmSegment
    AssembledArm --> EndEffectorNode

    IArmComponent <|.. ArmComponentBase
    ArmComponentBase <|-- ArmSegment
    ArmComponentBase <|-- EndEffectorNode
    ArmSegment o-- IArmComponent
    ArmSegment --> IJoint
    EndEffectorNode --> IGripper

    IJoint <|.. JointBase
    JointBase <|-- RevoluteJoint
    JointBase <|-- PrismaticJoint

    IIKSolver <|.. FABRIKSolver
    IIKSolver <|.. CCDSolver
    IIKSolver <|.. FallbackSolver
    FallbackSolver o-- IIKSolver
```

## Class diagram: gripper

```mermaid
classDiagram
    class IGripper {
        <<interface>>
        State
        IsHoldingObject
        Open()
        Close()
        Update()
    }
    class IGripperContext {
        <<interface>>
        AttachCandidate()
        ReleaseHeldObject()
        TransitionTo()
    }
    class IGripperState {
        <<interface>>
        OnEnter()
        Open()
        Close()
        Update()
    }
    class IGripStrategy {
        <<interface>>
        MaxPayloadKg
        MaxOpeningMeters
        CanGrip()
    }

    IGripper <|.. RobotGripper
    IGripperContext <|.. RobotGripper
    RobotGripper --> IGripperState
    RobotGripper --> IGripStrategy
    RobotGripper --> GrippableObject

    IGripperState <|.. OpenGripperState
    IGripperState <|.. ClosingGripperState
    IGripperState <|.. HoldingGripperState
    IGripperState <|.. OpeningGripperState

    IGripStrategy <|.. ParallelGripStrategy
    IGripStrategy <|.. VacuumGripStrategy
    IGripStrategy <|.. MagneticGripStrategy
```

## Class diagram: construction and connection to Unity

```mermaid
classDiagram
    class RobotArmSource {
        <<abstract>>
        CreateArm()
    }

    RobotArmSource <|-- JsonArmSource
    JsonArmSource ..> ArmConfigLoader
    JsonArmSource ..> RobotArmFacade
    JsonArmSource --> ArmVisualizer
    JsonArmSource --> RobotGripper
    JsonArmSource --> Graspable
    ArmVisualizer --> GripperVisual

    ArmConfigLoader ..> ArmConfig
    ArmConfigLoader --> JointFactory
    ArmConfigLoader --> GripperFactory
    ArmConfigLoader ..> ArmBuilder
    ArmBuilder ..> AssembledArm
```

## Design patterns

### Composite
**Where:** `IArmComponent`, with `ArmSegment` as the composite and `EndEffectorNode` as the leaf.

**Why:** Every part passes its transform on to its children, so forward kinematics is one call on the root. It
works for any number of joints.

**Trade-off:** The structure allows branches, but `ArmBuilder` and the solvers only support a single chain.

### Strategy
**Where:** `IIKSolver` for inverse kinematics and `IGripStrategy` for the rules of what can be gripped.

**Why:** The facade does not know which algorithm it uses. This made it possible to add `FallbackSolver`, which
combines the other two, without changing them or the facade. A grip strategy decides by mass and by width,
surface or magnetism, while the opening and closing sequence stays the same.

### State
**Where:** `RobotGripper` is the context. The states are open, closing, holding and opening.

**Why:** Opening and closing take time, and the same call has a different effect in each phase. For example,
`Open` drops the object only in `HoldingGripperState`.

### Builder
**Where:** `ArmBuilder`.

**Why:** An arm is only valid if it has a base, unique ids and an end effector at the tip. The builder checks
this step by step, so an incomplete arm never exists.

### Factory
**Where:** `JointFactory` and `GripperFactory`, used by `ArmConfigLoader`.

**Why:** The JSON file names a type, and the factory creates the matching object. A new type is added with one
`Register` or `RegisterStrategy` call.

### Facade
**Where:** `RobotArmFacade`, used through the interface `IRobotArm`.

**Why:** Commands, sensors and presenters need seven members, not the tree, the solvers and the matrices
behind them. Because they depend only on the interface, they are tested with a fake arm.

## Inverse kinematics

| Solver | How it works |
|---|---|
| CCD | Turns one joint at a time, from the tip to the base, so that the gripper points at the target. Repeats this until it arrives. |
| FABRIK | Moves the joint positions instead of the angles: first from the target back to the base, then from the base forward. The result is converted to joint values within the limits. |
| Fallback | Tries FABRIK and then CCD, first from the current pose and then from the home pose. Used by the demo. |

The solvers do not know the joint types. Each joint calculates its own best step in `TryGetStep`.

### Metric: IK accuracy and speed

**Definition:** the share of reachable targets that a solver reaches within 5 mm, the average remaining distance,
and the average number of iterations.

**Method:** 1,000 targets for the four-joint arm, with at most 100 iterations per attempt. Each target is the gripper position of a
random valid pose, so it is certainly reachable. The test `FallbackSolverTests` repeats the measurement and
prints the results.

| Solver | Start pose | Targets reached | Average error | Iterations |
|---|---|---|---|---|
| FABRIK | Home | 82.4 % | 48.1 mm | 9.8 |
| CCD | Home | 96.7 % | 4.2 mm | 21.9 |
| **Fallback** | Home | **100 %** | 2.8 mm | 12.2 |
| FABRIK | Random | 60.1 % | 307.8 mm | 20.7 |
| CCD | Random | 66.2 % | 336.5 mm | 24.3 |
| **Fallback** | Random | **100 %** | 2.8 mm | 32.8 |

**Assessment:** FABRIK needs fewer iterations but often gets stuck at a joint limit. Without limits, it reached all
targets from the home pose. CCD handles limits better but is slower. Both become unreliable when they start from an
unfavourable pose. Trying both and then starting again from the home pose solves this. All solvers need well
under 1 ms per target on average, so the extra attempts do not matter here.

## Extension cost

Number of existing source files that must be edited to add a new part, judged from the code structure.

| New part | New files | Existing files edited |
|---|---|---|
| Joint type | 1 | 1 (`JointFactory`, one registration) |
| Grip strategy | 1 | 1 (`GripperFactory`, one registration) |
| IK solver | 1 | 1 (`JsonArmSource`, to make it selectable) |
| Arm built from existing parts | 1 (JSON) | 0 |

`ExtensionTests` adds a joint type that the core does not know. It is loaded from JSON and works with both solvers.

## Known limitations

- IK only solves the position. The gripper's angle is whatever results from it, so a carried object can tilt.
- A grip checks the object's mass and size, not the direction from which the gripper approaches.
- The size of an object is entered by hand on its `Graspable` component.
