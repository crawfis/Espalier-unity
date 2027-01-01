# How the state layout changed for Unity

The changes this edition of Espalier made to where an application's state lives. They are
numbered U1, U2 and so on, and Espalier's own, in `archive/layout-changes.md`, have numbers
without a letter. How things are laid out now is in `method/layout.md`.

After the owner asked for an Espalier for Unity, on 2026-12-31.

U1. A pack's `pack.md` may have a `REPOSITORIES` line: the folders inside the
    platform's folder that are the platform, each a repository of its own. A path in
    `FILES`, in `LEFT OUT`, in a binding and in a request then begins with its
    repository. `PARTS AT`, `READ AT`, `BOUND AT` and `PLATFORM AT` hold the commits
    of all of them, joined by `+`. A pack without the line is read as before.
