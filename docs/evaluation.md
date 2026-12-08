# Evaluation

The architecture is evaluated with the five metrics from the lecture and two of our own.

| Metric | Main result | Assessment |
|---|---|---|
| Scalability | A new joint, grip strategy or sensor type needs one edit to existing code | Good, except for commands with their own button |
| Documentation | An architecture diagram, and UML for every pattern | Good |
| Testability | 95 unit tests cover 90.6 % of the core's lines | Good for the core, no automated tests for the Unity layer |
| Coupling | The arm and its control share only interfaces | Good, with one circular dependency |
| Cohesion | Median file length of 37 lines, longest 182 | Good |
| Own: IK accuracy and speed | 100 % of 1,000 reachable targets reached | Good, for positions only |
| Own: safety reaction | The arm stops in the frame in which contact is detected | Good, but precision depends on the frame rate |

## Scalability

**Measured by:** the number of existing source files that must be edited to add a new part.

| New part | Existing files edited | Made possible by |
|---|---|---|
| Arm built from existing parts | 0 | JSON files and Builder |
| Joint type, grip strategy | 1 | Factory, Strategy |
| IK solver | 1 | Strategy |
| Sensor | 1 | Factory, Observer |
| Reaction to an event | 1 | Observer |
| Command, without a button | 0 | Command |
| Command, with a button | 4 | - |

The single edit is usually one line that registers the new class. The sensor value was measured in a trial, and the
others follow from the code structure. Details are in the documents on the
[arm](arm-and-kinematics.md#extension-cost) and on [control](control-sensors-gui.md#metric-extension-cost).

**Assessment:** new parts mostly follow the Open-Closed Principle. A command with its own button does not, because
the view interface, its panel, the presenter and the command factory all have to know it.

## Documentation

**Measured by:** which patterns and processes are shown in UML, and whether the diagrams match the code.

- One [architecture diagram](design-patterns.md#high-level-architecture) shows the modules and their dependencies.
- One [overview class diagram](design-patterns.md#main-classes) shows how the main classes work together.
- [One class diagram for each use of a pattern](design-patterns.md#overview-of-the-patterns) shows which class has which role.
- Four larger class diagrams show the arm, the gripper, the construction and the control part.
- Two sequence diagrams show how a command is executed and how a collision leads to an emergency stop.
- Two state diagrams show the states of the arm and of the gripper.
- Each main pattern is described with its location and the reason for using it.

The classes, members and relations in the class diagrams were compared with the source code, mostly by a script.

**Assessment:** Command, State, Strategy and Composite are easy to recognise in a class diagram. Observer is not,
because publishers and subscribers only share the event bus. The collision sequence diagram fills this gap.

## Testability

**Measured by:** unit tests, code coverage, and what has to be replaced to test a class on its own.

| Core module | Lines covered |
|---|---|
| Control | 95.3 % |
| Sensors | 93.7 % |
| Construction | 93.4 % |
| Kinematics | 92.8 % |
| Model | 89.3 % |
| Events | 81.7 % |
| Facade | 80.3 % |
| Presentation | 72.2 % |
| **Total** | **90.6 %** (branches: 78.2 %) |

All 95 tests run without a scene, because the core does not use Unity. Interfaces make it possible to replace
neighbouring parts: commands are tested with a fake arm, sensors with fake measurements and presenters with fake
panels. Coverage was measured with Coverlet.

**Assessment:** the logic is easy to isolate. The Unity layer has no automated tests, so drawing, physics queries
and panels have to be checked by running the demo. This is why that layer contains as few decisions as possible.

## Coupling

**Measured by:** the dependencies between the modules, which are the folders in `Assets/Scripts`.

- The core never depends on the Unity layer. The compiler enforces this, because the core's assembly has no reference
  to Unity.
- `Control` and `Sensors` use no class from `Model`, `Kinematics`, `Construction` or `Facade`, or the other way round.
  Both sides only know the types in `Core/Interfaces`.
- `Sensors` and `Control` do not know each other. They communicate through events.
- Half of all source files use at most two or three project types from other files. `ArmSystem` uses the most, with 22.

**Assessment:** coupling is low where it matters, so the arm and its control could be developed separately.
`ArmSystem` is an intentional exception, because one place has to create and connect all parts. There is one circular
dependency: `Control` publishes events, and the event `ArmStateChanged` uses `ArmStateId` from `Control`. Moving
`ArmStateId` to `Core/Interfaces` would remove it.

## Cohesion

**Measured by:** file length and number of public methods, as signs of classes that do too much, and by whether a
class's task can be described in one sentence.

- The 96 source files have a median length of 37 lines. The longest, `FABRIKSolver` and `ArmVisualizer`, have 182.
- One of 98 classes has more than ten public methods: `ArmController`, with 11.

| Class | Its one task |
|---|---|
| `CommandScheduler` | Holds the queue and runs its first command |
| `ArmController` | Passes requests to the current state |
| `SafetyMonitor` | Reacts to dangerous sensor events |
| `ArmBuilder` | Assembles a valid arm |

**Assessment:** most classes have a single purpose. State and Command help most, because each state and each
action is its own class. `JsonArmSource` is the weakest example: it builds the arm and also carries the gripped
object. The second task could be moved to its own class.

## Own metric: IK accuracy and speed

**Why:** the arm is only useful if it reaches the positions it is sent to.

**Measured by:** the share of 1,000 reachable targets that are reached within 5 mm, and the iterations needed.

| Solver | From the home pose | From random poses |
|---|---|---|
| FABRIK | 82.4 % | 60.1 % |
| CCD | 96.7 % | 66.2 % |
| Both combined (`FallbackSolver`) | 100 % | 100 % |

**Assessment:** neither algorithm is reliable on its own when joints have limits. Because solvers are strategies, they
could be combined without changing either one. The method, average errors and iterations are
[described here](arm-and-kinematics.md#metric-ik-accuracy-and-speed).

## Own metric: safety reaction

**Why:** a robot arm must stop when it touches something. The signal passes through a sensor, the event bus,
`SafetyMonitor` and `ArmController`, so this also shows whether the loose coupling causes a delay.

**Measured by:** running the demo at fixed frame rates and comparing the frame of the first contact with the frame of
the emergency stop. Contact means that the pillar is within 12 cm of the gripper's centre. The overshoot is
how far the pillar is inside this zone when the arm stops.

| Frame rate | Delay | Overshoot | Movement per frame | Movement after the stop |
|---|---|---|---|---|
| 30 fps | 0 frames | 66 mm | 78 mm | 0 mm |
| 60 fps | 0 frames | 28 mm | 39 mm | 0 mm |
| 120 fps | 0 frames | 9 mm | 19 mm | 0 mm |

**Assessment:** the event bus adds no delay, because events are delivered in the same frame. The overshoot comes from
checking for contact only once per frame, so it is limited by the distance the gripper moves in one frame. Below about
20 fps, this distance is larger than the 12 cm zone, and the gripper's centre could enter an obstacle before the arm
stops. Checking several times per frame would solve this. Only the gripper detects contact, not the rest of the arm.
