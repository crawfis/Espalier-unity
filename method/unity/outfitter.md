## On Unity

- The language, the engine and how a version is shown to work are what the pack says, each a detail. Name the
  Editor version this computer has, from `unity editors`.
- Raise as points for the `tech-lead` seat, each with your proposal: the render pipeline (the template's is
  the Universal Render Pipeline), how a panel is put in a scene (the pack names the two ways), and whether
  the effects of `UnityJuice` are used.
- A package from Unity's own registry, such as the Input System, Localization or Cinemachine, is a library
  from outside the platform, and is proposed only for a need. So is anything from the Asset Store, which is
  always `LEVEL: shape`: someone has to own it.
- Under "Left out unless a piece cannot do without", add what the pack's model rules out: finding objects by
  type or by name while the game runs, `SendMessage`, coroutines, `async void`, and a static value that
  several systems change.
- "The platform is found by" is the address of EventsPublisher in each `Packages/manifest.json`.
