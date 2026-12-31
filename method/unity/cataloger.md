## On Unity

- The platform is several repositories in one folder. Name every file from that folder, so that its path
  begins with its repository. No part holds files of two repositories.
- `EventsPublisher` is the library. Its `Runtime` folder is what a game calls, and its `Editor` folder is
  what a person uses in the Editor: two parts.
- `EndlessRunnerTemplate` and `ConsumerUI_RxGames` are examples. Group the template by its domains.
- `UnityJuice`: its `Runtime/Juice` folder is a library part, although no project can refer to it yet, and
  the rest is examples.
- Leave out the folders Unity keeps for itself in a project: `ProjectSettings`, `Packages`, `UserSettings`,
  and folders that hold only pictures, sounds, models or fonts. A `.meta` file goes with the file it is
  beside, in the same part. Name a scene or a prefab only for what a sample shows with it.
- Do not write `pack.md` again where it is filled in. What you find that it says wrongly is a request of
  KIND documents.
