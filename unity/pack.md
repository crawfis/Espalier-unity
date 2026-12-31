PACK: unity
PLATFORM: <the folder that holds the repositories below: filled in when the pack is started>
REPOSITORIES: EventsPublisher, EndlessRunnerTemplate, ConsumerUI_RxGames, UnityJuice
MAINTAINER: <filled in when the pack is started>
RULES: NONE
BUILD: NONE
BUILD OUTPUT: Library, Temp, Logs, UserSettings, obj, Build

## What the platform is
A game here is made with the Unity engine, in C#. Unity itself is not read: say what you need of it from what
you know, and check it by compiling. What is read is four repositories, each a folder of the platform's folder:

- `EventsPublisher` (https://github.com/crawfis/EventsPublisher.git): the library every part of a game talks
  through. The only one of the four that is a Unity package.
- `EndlessRunnerTemplate` (https://github.com/crawfis/EndlessRunnerTemplate.git): a whole game, and the model
  for how a game is divided and started. It is a sample: nothing in it can be called from another project.
- `ConsumerUI_RxGames` (https://github.com/crawfis/ConsumerUI_RxGames.git): a sample of menus, and the model for
  how a screen is drawn and worded. Nothing in it can be called either.
- `UnityJuice` (https://github.com/crawfis/UnityJuice.git): small effects that make a game feel alive. Its use
  is a choice, and it is not a package yet (see "Not in a package yet").

## Guides
- `EventsPublisher/README.md` and `EventsPublisher/Documentation~/`. Trust the source first.
- `EndlessRunnerTemplate/AGENTS.md` is the template's own rule file, and `EndlessRunnerTemplate/docs/` has
  `ARCHITECTURE.md`, `EVENTS.md`, `EVENT_BUS_PATTERNS_AND_PAYLOADS.md`, `ADDING_A_MECHANIC.md`,
  `KNOWN_ISSUES.md` and `UNITY_CLI_AND_PIPELINE_PACKAGE.md`. Its rules for events and for Unity hold for a
  game built here. Its rules for its own folders do not: a game here is laid out as "Building on it" says.
- `ConsumerUI_RxGames` and `UnityJuice` have a one-line `README.md` each. Read their source.
- A repair works in one repository, under that repository's own rule file where it has one.

## The model to follow
This is how `EndlessRunnerTemplate` is made, and a game here is made the same way.

- **Event domains.** The game is a few domains, such as the flow of the whole game (loading, menus, pause,
  quit), a ceremony before play, the play itself, and what the player does with their hands. Each domain has
  one enum of events, marked `[EventEnum]`, and a domain is a system of the architecture.
- **Only events cross a border.** No part calls another domain's code, finds its objects or reads its fields.
  What a system offers the others is its events: the ones it can be asked with (`...Requested`) and the ones
  it tells with (`...Started`, `...Ended`, `...Failed`, `...Changed`), each with the type of what it carries.
- **A ladder of names.** `XRequested`, then `XStarting`, `XStarted`, `XEnding`, `XEnded`, with `XFailed` and
  `XCancelled` beside them. A part that checks a request publishes the next rung itself. Nothing publishes two
  rungs in a row by hand.
- **The flow is a table.** Inside one domain, a table of (from, to) pairs says which event follows which.
  Between two domains a *bridge* does the same, and a bridge is the only code that names two domains. The
  template does both with `AutoEventFlowBase` and `EventChainDispatcher`. There is no state machine and no
  manager object.
- **Input is a domain.** What reads the keys, the touch or the stick only publishes events of the input
  domain. One bridge turns them into requests of the play. Nothing else listens to input, so a trial, or a
  player that is a program, publishes the same events.
- **Small parts.** A part is one small component with one concern. It subscribes in `Awake` and unsubscribes
  in `OnDestroy`, every subscription, since nothing is unsubscribed for it.
- **What is shown follows what happens.** Pictures, sound and effects subscribe to the events of the play. The
  play never knows of them, and runs the same with none of them there.
- **Scenes are added, never swapped.** A boot scene is first in the build and stays. The others are loaded on
  top of it and unloaded again. The scenes of the play come last in the build's list.
- **Numbers to tune are assets.** Each is a field of a ScriptableObject that is read and never written while
  the game runs. What changes during play is kept by the domain that owns it.
- **Waiting.** `Awaitable` with a cancellation token. No coroutine in new code and no `async void`.

## EventsPublisher, in short
The purpose index has every member. These are the ones a game is written with:

```csharp
using PlayBus = CrawfisSoftware.Events.EventsFor<MyGame.Play.PlayEvents>;   // the enum with its whole namespace

PlayBus.Subscribe(PlayEvents.JumpRequested, OnJumpRequested);       // in Awake
PlayBus.Unsubscribe(PlayEvents.JumpRequested, OnJumpRequested);     // in OnDestroy
PlayBus.Publish(PlayEvents.JumpStarting, this, null);               // event, sender, what it carries: all three, always
void OnJumpRequested(string eventName, object sender, object data) { }
```

- An enum member says what it carries with `[EventPayload(typeof(T))]`, and a handler casts to that type.
- An event is delivered at once, inside `Publish`, on the main thread. There is no queue, no delay, no reply
  value and no way to await one. A question and its answer are two events.
- `[EventDelivery(EventDelivery.Sticky)]` keeps the last one for a part that subscribes later, and is for an
  event that tells a state. That handler is then called inside `Subscribe`.
- Give each enum member a number, and never rename one that has been published: its name is kept in scenes.
- An assembly that uses it names `CrawfisSoftware.EventsPublisher` in its `.asmdef`.

## Building on it
- **Language:** C#, as Unity compiles it. **Engine:** the newest Unity 6 Editor this computer has. `unity editors`
  lists them: take the newest one with a location, and write that version in every `ProjectVersion.txt`.
  `EndlessRunnerTemplate` is on 6000.6, with the Universal Render Pipeline, the Input System and UI Toolkit.
- **Nothing is checked with `dotnet build`.** Only Unity compiles a game's code. What was not compiled by
  Unity, with no error in its console, was not built.
- **A piece that other pieces use is a Unity package,** laid out as `EventsPublisher` is. A piece's folder
  (a version's while versions are compared, then `src`) holds two folders:
  - `package/`: the piece. `package.json` (a `name` in small letters such as `mygame.play.jump`, a `version`,
    `displayName`, `unity`). `Runtime/` with one `.asmdef`, named as the piece's namespace, and its `.cs`
    files. `Editor/`, `Tests/Runtime/` and `Tests/Editor/`, each with its own `.asmdef`, where the piece has
    them. A test assembly names `UnityEngine.TestRunner` and `nunit.framework.dll`, and the one under `Editor`
    names `UnityEditor.TestRunner` as well and is for the Editor only. What the piece
    owns besides code, such as a scene, a prefab, a `.uxml`, a `.uss` or a ScriptableObject asset, is in the
    package too. An `.asmdef` names the assemblies it uses, and no other: that is what keeps a layer from
    reaching up.
  - `example/`: a small Unity project that tries the piece, and nothing another piece may use. It needs only
    `Packages/manifest.json`, `ProjectSettings/ProjectVersion.txt` (one line, `m_EditorVersion: <version>`) and
    an `Assets/` folder. Unity writes the rest.
- **The manifest of an example** names the piece as `"<its name>": "file:../../package"`. A path there starts at
  the `Packages` folder. It names each piece this one uses by the path to that piece's `src/package` folder,
  and every piece those use in turn: Unity does not follow one local package to the next. It names
  `"com.crawfissoftware.eventspublisher": "https://github.com/crawfis/EventsPublisher.git#v2.6.3"` (the tag of
  the release that was read, or a newer one the clone has), `"com.unity.test-framework"`, and the Unity
  modules the code needs. A package whose tests are to run is listed under `"testables"`.
- **The platform is never named by a path on this computer.** EventsPublisher comes by its address. The clone
  in the platform's folder is there to be read.
- **The files Unity writes beside yours are kept.** Each `.meta` file holds the id by which a scene or a
  prefab finds that file, so it goes wherever its file goes, and is never written by hand or deleted.
- **A scene, a prefab or an asset is never written or edited as text.** It is made and changed through the
  Editor: by the commands below, or by a C# file with a static method that the Editor runs. Keep that file
  with the piece, under `package/Editor/`, so that the scene can be made again.
- **The game itself** is the application's own piece, and is a Unity project, not a package: `Assets/`,
  `Packages/manifest.json` and `ProjectSettings/`. Its manifest names every piece by the path to its
  `src/package` folder. It holds the boot scene and the list of scenes in the build, and little else.
- **Shown to work by:** tests that publish the events the piece is asked with and check the events it tells
  with, run in its example; and for what is seen, pictures and a recording from play in the example. A test of
  a component is in `Tests/Runtime/` and is run with `--mode PlayMode`: it adds the component to a new
  `GameObject`, and Unity calls its `Awake` only in play. A test of code that is no component is in
  `Tests/Editor/`, run with `--mode EditMode`.

## Working with the Editor from a command line
Everything is done with the `unity` program. Give `--no-banner` to keep what it prints short. `unity command`
with no name lists what the Editor's own package offers in the version that is installed, by group, and
`unity command <group>` lists a group with every argument. Read that list. Do not go by names you remember.

```
unity test <project> --mode EditMode -o <file>.xml      run the tests with no window, and end. PlayMode likewise
unity open <project> --batchmode --until-ready          start an Editor with no window, and leave it running
unity pipeline install --project-path <project>         once in a project, before the first command to it
unity recompile <project>                               compile after a change, and print each error
unity command console get --level error --project-path <project>
unity command scene create --path Assets/<name>.unity --project-path <project>
unity command editor.playmode start --run-in-background true --project-path <project>
unity command script eval --code "<one line of C#>" --project-path <project>
unity command script run --file <file>.cs --entry <Type>.<Method> --project-path <project>
unity build <project> --target StandaloneWindows64 -o Build/<name>.exe
unity close <project>                                   always, when you are done with an Editor you opened
```

- Always say which project, with `--project-path` or the path: other calls have Editors open at the same time.
- Close every Editor you opened, also when something failed. One that is left holds its project's files.
- An exit code of 2 means the command line was wrong: correct it. 6 means the Editor failed or was not
  reached: read what it says, and do not send the same line again.
- A first start of an example takes about half a minute and leaves about 100 MB in `Library`. Later starts
  take seconds. `Library`, `Temp`, `Logs`, `UserSettings`, `obj` and `Build` are what a build writes: leave
  them where they are, and copy or name none of them.
- The Editor's commands write under `Assets` only. Leave that as it is.

## Looking at a screen, and recording
- A picture: `unity command capture game_view --output-path <file>.png --project-path <project>`, in play or
  not. `--source camera` draws one camera, without what lies over it. Give a path outside `Assets`.
- A recording, in an Editor with no window: start play, then with `script eval` set
  `UnityEditor.EditorApplication.isPaused = true`. Then, for each picture, take one with `capture game_view`
  and move the game on with `script eval --code "UnityEditor.EditorApplication.Step(); return
  UnityEngine.Time.time;"`. What comes back is the time in the game, so the steps are even: 20 milliseconds
  each where the project's time settings are as Unity makes them. Step several times between two pictures for
  a longer gap, and write the gap on the `EVERY` line.
- `ScreenCapture.CaptureScreenshot` saves nothing in an Editor with no window. Do not record with it.
- To make something happen while you record, publish the event that asks for it, with `script eval`. That is
  how a trial plays the game: it publishes what the player's hands would, in the input domain.
- Nothing records sound.

## Screens
`ConsumerUI_RxGames` is the model for how a screen is drawn and worded, and `EndlessRunnerTemplate` for how a
screen reaches the game.

- UI Toolkit only: a `.uxml` for what is on a screen and a `.uss` for how it looks. One shared panel settings
  asset, which scales with the screen from 1920 by 1080.
- Elements are named in small letters with hyphens (`play-button`), and found by name with `root.Q<Button>`.
- Every word a player reads comes from a string table of the Localization package, bound in the `.uxml` where
  it is fixed and in code where it changes. A language can be chosen, and the choice is kept.
- A button does not call the game. Its handler publishes an event that asks (`...Requested`), and the screen
  shows or hides itself when it is told (`...Shown`, `...Hidden`).
- The template puts a panel in a scene with `PanelRenderer`, and its `docs/KNOWN_ISSUES.md` says what that
  needs: a panel is never disabled, it is shown and hidden through `style.display`, and handlers are wired
  again whenever the panel is loaded again. The sample of menus uses `UIDocument`. Which of the two a game
  uses is a choice for whoever holds the technical seat.
- Neither sample has a screen manager, a stack of screens or a settings screen to call. Do not name one.
- Not to be copied from the sample of menus: it writes over what was saved each time it starts, and it
  subscribes to the same event again each time a card is shown.

## Effects
`UnityJuice` is small and its use is a choice. It has an effect as a ScriptableObject
(`JuiceScriptableAbstract`), played on a `GameObject` with
`JuicePlayer.InstantiateAndPlayJuice(target, effect, 1f, this)`: scale, turn and move along a curve, a delay,
switching on and off, spawning a prefab for a while, a sound, and several in a row or at once. It moves
objects only. It has no shake of the camera, no color, no flash, and nothing for a UI Toolkit element.
An effect is started from the handler of an event of the play, and the play never waits for it.

## Not in a package yet
Three things a game on this model needs are in a sample, or in a folder that no project can name, so no game
can refer to them as they are. Each is a request to whoever keeps the platform, and the cataloger writes it:

- `AutoEventFlowBase` and `EventChainDispatcher`, in `EndlessRunnerTemplate/Assets/_Common/Events/`.
- The game-flow domain of the template, `EndlessRunnerTemplate/Assets/GameFlow/`, which still names scenes of
  the template's own game.
- The effects, in `UnityJuice/Assets/CrawfisSoftware/Runtime/Juice/`, which have no `package.json`. In it,
  `EffectJuice.cs` holds a class of another name (`SpawnEffectJuice`), so Unity will not load that effect.

Until a request is met, a game has a piece of its own for what it needs of these, written to do what the
sample does and under the game's own names. Say on the piece's spec which sample it follows. This is the one
place where a game writes again what the platform holds, and only because the platform cannot yet be named.

## Checked on 2026-12-31
With Unity 6000.6.9f1 and the `unity` program 1.0.1, on Windows, by hand: a piece laid out as above, with one
event enum, one component and a test of each kind, compiled and passed both through `unity test`, the first
time in 29 seconds with 97 MB left in `Library`, then in 5 to 8 seconds. In an Editor with no window, a scene was made, the
component was added, play was started, an event published with `script eval` came back with the right
answer, pictures were taken, six were recorded by stepping, and `unity build` made a Windows program in 33
seconds. Not checked: a piece that uses another piece, UI Toolkit and the Localization package in an example,
the Universal Render Pipeline, and a build of a whole game.
