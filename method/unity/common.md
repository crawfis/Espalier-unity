## On Unity

The application is a game made with the Unity engine, in C#. This holds for every role:

14. The pack's `pack.md` says how a game is divided, laid out, built, tried and looked at. Where it and what
    you know of Unity differ on how the work is done here, it holds.
15. Unity itself is not in the pack and is not searched. Use what you know of it, and state nothing about it
    that was not compiled or run in a Unity Editor. Rule 3 and rule 4 are about the repositories the pack
    names.
16. Parts of a game reach each other through events of EventsPublisher, and in no other way across the border
    of a system. That is the model the pack describes, and it is not chosen again for each piece.
17. A scene, a prefab and any other asset is made and changed through the Unity Editor, by its commands or by
    code the Editor runs. Never write or edit one as text.
18. Only Unity compiles the code. `dotnet build` shows nothing about it.
19. A Unity Editor that you start is yours to close, also when the work failed.
