# Espalier for Unity

This repository is Espalier, in an edition that builds Unity games. It was taken from
https://github.com/crawfis/Espalier-ai-dev (the remote `upstream`), and is kept close to
it so that a change there can be merged in.

It is a tool: a method for building applications on a platform library,
and the program that runs it. The method is set-based structured design: a breakdown
into systems, pieces and mini-specs, with several versions of each piece built and
narrowed by evidence. An application lives in its own folder and points here.
Nothing in this folder is written when an application runs.

When someone wants to use Espalier, and not to change it: everything is done from its
page, by the person. Read the first two parts of `START.md`, check what they list, and open
the page in a console window of its own (`Start-Process .\espalier.cmd` in PowerShell).
Do not set an application up, answer its questions or start its roles for them unless
they ask for that.

- `README.md`: what it is and its tenets. Short on purpose. Read it first.
- `START.md`: how to set it up and use it, for a person. Short on purpose.
- `REFERENCE.md`: what `START.md` leaves out. Open the part you need.
- `RUNS.md`: the main results of what has been run.
- `method/`: how the work is run (`orchestration.md`), where an application's state lives
  (`layout.md`), and one file per role (`roles/`).
- `run/`: the program, in C#, with no packages. `espalier.cmd` and `espalier.sh` build it
  on first use into `run/out`, which git ignores. After changing `run/*.cs`, delete
  `run/out`. Until then the program says, on every command, that it is older than its
  source.
- `unity/pack.md`: the text a new Unity pack is started from: how a game is divided, laid
  out, built, tried and looked at, and what the four repositories it is built on are
  for. It is copied when an application is set up, since a pack is written to.
- `method/unity/`: what a role has to know because the application is a Unity game, one
  file for a role. The program puts each after the role's text.
- `machine.md`: the models and how each is called, for a computer that has no file of its
  own. Where one was saved under **This computer** on the page, in
  `%LOCALAPPDATA%\Espalier\machine.md`, that one is read and this one is not.
- `project/`: running an application on a Claude Project.
- `archive/`: why things are as they are. Nobody needs it to use Espalier. Search it before
  you change a rule, and do not read it whole: `choices.md` has every choice by number, with
  its reason, `runs.md` every run in full, `layout-changes.md` how the state layout changed,
  and `role-notes.md` what was seen when the roles first ran. `unity-choices.md` and
  `unity-layout-changes.md` have what only this edition chose and changed.

When changing Espalier itself:

- Run `espalier selfcheck` after a change to `run/` or `method/`. It takes a made-up
  application from a description to an assembled build with scripted replies, and
  calls no model.
- The program works out what is ready from an application's state. It does not judge
  work: nothing in it passes or fails a piece.
- Say how things are now in `method/`, and why in `archive/choices.md`, as a new choice at the
  end. `method/orchestration.md` lists the choices by subject.
- After a run that shows something, add it to `archive/runs.md`, and to `RUNS.md` only where
  the picture changes.
- `method/layout.md` is opened by every role call. Keep it to how things are laid out
  now. Record a change to the layout, and why, in `archive/layout-changes.md`.
- This edition assumes Unity, and nothing else. What follows from Unity goes in
  `method/unity/` or `unity/pack.md`, and what is specific to a library goes in the pack,
  which lives outside this repository.
- Leave `method/roles/` and the rest of what came from `upstream` as it is wherever a
  file of `method/unity/` can say the same. Each change to a file that came from there
  is one more place where a merge can conflict. `git diff upstream/main` shows them.
- A choice made for this edition goes at the end of `archive/unity-choices.md`, and a
  change it makes to the layout in `archive/unity-layout-changes.md`, each numbered with a
  U. `archive/choices.md`, `archive/layout-changes.md` and the list of choices by subject
  in `method/orchestration.md` are Espalier's: they change only by a merge from `upstream`,
  which adds to the end of each. The self-checks for Unity are numbered the same way.
- To take over what changed in Espalier: `git fetch upstream`, then
  `git merge upstream/main` on a branch, then `espalier selfcheck`.
- Nothing is checked with `dotnet build` but Espalier's own program in `run/`. A game's
  code is compiled only by Unity, through the `unity` command line.
