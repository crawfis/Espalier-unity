# The choices made for Unity

Each choice that only this edition of Espalier made, in the order it was made, with its
reason. How things are now is in `method/unity/`, in `unity/pack.md` and in
`method/orchestration.md`.

- These are numbered U1, U2 and so on. The numbers without a letter are Espalier's own,
  in `archive/choices.md`, and a change taken over from Espalier adds to those. A choice
  made here never takes one of them, so the two lists cannot meet.
- A choice named below by a number alone, such as "choice 199", is one of Espalier's.
- Add a new choice at the end, with its reason.

U1. This edition of Espalier builds Unity games. It was taken from Espalier at commit
    3477bb1 on 2026-12-31, after the owner asked for a Unity-specific one that uses
    EventsPublisher, follows the model of EndlessRunnerTemplate, includes the Unity
    pipeline and its command line, follows the screens of ConsumerUI_RxGames, and
    perhaps uses UnityJuice. Tenet 20 does not hold here for the engine: an
    application is a Unity game, and the roles are told so. What is particular to the
    libraries is still in a pack. The role texts in `method/roles/` are left exactly
    as they were, and what a role must know because of Unity is in `method/unity/`,
    one file for a role, put after its text in every call. So a change to a role in
    the Espalier this was taken from can be taken over as it is. Nothing here has
    been run on a model yet: what is in these six choices was tried by hand, and the
    first game built with it is what will show which of them are wrong (tenet 21).

U2. A platform may be several repositories in one folder. The pack's `REPOSITORIES`
    line names them. The four that a Unity game is built on are each a repository of
    their own, kept by the owner, and two of them are changed often. A copy of them
    in one folder would go out of date, and a repair has to work in the repository
    itself. The platform's commit is then the commits of all of them, joined by `+`
    in the order they are named, a file is named from the folder that holds them, so
    its path begins with its repository, and what changed is asked of each repository
    that moved. A role is let into each repository and not into the folder that holds
    them: on the owner's computer that folder holds every other project as well, the
    application among them. A repair works in the repository its request names first.

U3. The Unity pack is started from a text kept with Espalier, `unity/pack.md`, and
    not drafted by the cataloger. A pack's `pack.md` says how an application on the
    platform is laid out and built, and here that is the same for every game and
    follows from choices made in this edition, which no reading of the repositories
    would arrive at. It is copied, since a pack is written to and cannot live in
    Espalier's folder, and the cataloger then reads the repositories into it as for
    any pack. An application that names neither a pack nor a platform gets it. Setting
    up stops, with what to clone, while a repository is missing: a survey of half the
    platform would be built on.

U4. A piece is a Unity package, with a small Unity project beside it that tries it,
    and the game is a Unity project that names every piece. The template is one
    project with no assembly definitions, and a game could have been laid out so. It
    was not, because versions of a piece are compared side by side (tenet 12), and
    two versions cannot be in one Unity project: they have the same assembly name and
    the same ids. Several calls at once in one open Editor also break each other's
    compiling. A project for each piece was thought too slow, and measured: a first
    start with one test took 29 seconds and left 97 MB, and later ones 5 to 8
    seconds, on the owner's computer with Unity 6000.6.9f1. An assembly for each
    piece also has the compiler keep a layer from reaching up, which the template's
    own guide says it cannot check. What the template's guide says of events and of
    Unity holds for a game here. What it says of its folders does not.
    Only Unity compiles a game's code, as that guide says: nothing is checked with
    `dotnet build`.

U5. A Unity Editor that a call left open is ended when the call ends. An Editor
    started with no window goes on by itself and holds its project's files, so a
    version's folder could be neither copied to `src` nor removed. Choice 199 ends
    the programs that name one of a call's own folders. A builder works in its
    version's folder, which is not one of those since it stays, so that folder is
    now among the ones looked for, and is not removed.

U6. Three things the model needs are in no package: the table of which event follows
    which (`AutoEventFlowBase`), the template's game-flow domain, and the effects of
    UnityJuice. No project can refer to them, so the pack tells a game to have a
    piece of its own for each, written to do what the sample does. That is against
    tenet 15, knowingly, and the pack says so. The cataloger writes a request for
    each, and whether they become packages is for whoever keeps those repositories.
    The other way was to put copies of them in this edition as packages. That would
    be a second home for code its owner changes elsewhere.
