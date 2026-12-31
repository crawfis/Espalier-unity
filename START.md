# Using Espalier

How to set Espalier up and take an application through it, on its page. `README.md` says
what Espalier is and what it rests on. Read the first two parts here, then open the others
when you need them. Everything in more detail, and the same from the console, is in
`REFERENCE.md`.

## What you need

- Windows, where it has been used. The program also builds and passes its self-check on
  Linux. There the page cannot open a console window, and gives you the line to type
  instead.
- The .NET SDK, version 8 or later. The program uses no packages.
- git.
- Claude Code, signed in with a claude.ai plan.
- A browser.
- A Unity 6 Editor, and Unity's command line, `unity`. `unity editors` lists the Editors
  it finds, and `unity license` says whether one may be used. The game's projects name
  the newest Editor that is installed.
- The four repositories a game is built on, each cloned into the same folder: the one
  Espalier's own folder is in, unless you say another.
  `git clone https://github.com/crawfis/EventsPublisher`, and the same for
  `EndlessRunnerTemplate`, `ConsumerUI_RxGames` and `UnityJuice`. They are read, and
  changed only by a repair you start yourself.
- Better with: the Codex CLI, signed in with ChatGPT, the Antigravity CLI, signed in
  with a personal Google account, and Ollama with local models. The questioning of your
  answers is meant to come from more than one company's models. `machine.md` says what has
  been run on each.
- Nothing else for the *platform*, which is what an application is built on: here it is
  Unity and those four repositories. An application can still be built on another
  platform, as `REFERENCE.md` says, and is then no Unity game.

No call uses a paid API. The variables named on the STRIP line of `machine.md`, such as
`ANTHROPIC_API_KEY`, are removed from the environment of every call.

## Start

### By hand

1. **Have it in a folder of its own,** beside the four repositories. Below, `<espalier>`
   is that folder.
2. **Open the page.** Run `<espalier>\espalier.cmd`, or double-click it. The first time, it
   builds the program. The page then opens in your browser. Leave the console window
   open: closing it closes the page. Ctrl+C in it ends it.
3. **Look at this computer,** once. The page finds which tools are installed and signed in,
   and suggests which model does what. Change what you like and save it. It calls no model
   unless you press the button that tries them.
4. **Set up an application.** The page asks for its folder and your name. What it is built
   on is already chosen: Unity, with EventsPublisher. The first time, the pack that
   describes them is started, and you are told what to clone if a repository is missing.
   No model is called yet.
5. **Say what you want built,** in your own words. What it is for and who will use it
   matter most.
6. **Answer what it asks you.** The first questions come after several minutes. While you
   answer, press **Start building**, at the top right of every page, and say who decides
   while you are away. It then reads the platform and goes on to the building, whether or
   not the page is open. **Pause**, in the same place, ends that.
7. **Try the build** under **Try it**, when the page tells you that one is ready.

After that, start the page in the same way from anywhere. It lists the applications you
have. In an application's own folder, `.espalier\espalier` opens its page at once.

### With Claude Code

Open Claude Code in Espalier's folder and paste this, for a new application:

> I want to build a new application with Espalier, which is this folder. Read README.md
> and the first two parts of START.md. Check that this computer has what they list, run
> `espalier selfcheck`, and tell me what is missing. Then open Espalier's page in a console
> window of its own, so that it stays open when you are done. I will set up the application
> and answer its questions on that page, so do neither for me, and change no files here.

For a project you already have, open Claude Code in that project's folder and paste this,
with Espalier's folder filled in:

> I want to use Espalier, which is in `<espalier>`, with this project. Read its README.md,
> and in its START.md the first two parts and "In a project you already have". Look at
> this project and tell me which of the two cases there fits, and why. Check that this
> computer has what START.md lists, and run Espalier's self-check. Then open Espalier's
> page in a console window of its own, started in the folder that the case calls for, so
> that it stays open when you are done. I will set up the application and answer its
> questions on that page, so do neither for me, and change nothing in this project.

The window of its own matters. A page that Claude Code runs itself ends with that
session. In PowerShell it is:

```
Start-Process <espalier>\espalier.cmd -WorkingDirectory <the folder to start in>
```

### In a project you already have

Espalier writes new code. It does not take over code that is there: it has no way to read
an existing application into its description, its pieces and its questions. An existing
project can come into it in two ways:

| The project is | Set it up like this | What happens to its code |
|---|---|---|
| What the new application is built **on**: a library, a framework, an engine, or code whose parts you want to use | Give the project's folder as the platform, and a new folder for the application | It is read. It is changed only by a repair that you start yourself |
| Only where the new application is **kept** | Start the page in the project's folder, and leave that folder as the application's | It is left alone. Espalier adds `.espalier\`, a folder for the code it writes (`code\`, or `espalier-code\` where there is a `code\` already), and a part at the end of `CLAUDE.md` |

In the second case, where the project is in git, the work goes on a branch of its own,
`espalier`, and each build that is kept is committed there (see
["Keeping it in git" in `REFERENCE.md`](REFERENCE.md#keeping-it-in-git)). Only Espalier's
own files go in: what you have changed or staged yourself is left as it is. Not tried yet: an
application kept in the same repository as the platform it is built on. Give that one a
repository of its own.

### Once on a machine

- **Say which models this computer has.** Open **This computer**, from the start page or
  from **other applications** at the top of any page. It shows each tool, whether it is
  signed in, what is left of its quota where it says so, and who would hold each seat in a
  new application. **Save for this computer** keeps that in a file of its own, outside
  Espalier's folder. Applications you have keep the seats they have, and each one's page can
  take the new ones over. `<espalier>\espalier computer` shows the same in a console.
- **Check the program.** `<espalier>\espalier selfcheck` runs a made-up application from a
  description to an assembled build, with scripted replies in place of models. Its last
  lines say how many checks passed; all should. It takes about a minute.
- **Try the models.** The button there, or `<espalier>\espalier models --try`, sends each
  model one line and shows whether it answered. It uses that much of your plans, and it is
  the only way to know that a plan has a model. Where one does not answer, a folder is
  named with the command that was run and what came back. For a local model it starts the
  Ollama server as a run does, and stops it when the check ends.

In Git Bash, and in Claude Code's Bash tool, the program is `<espalier>/espalier.sh`.

## The page, view by view

The page is served from this computer only. Other people, and you when you are away, come
in at a second address, each by a link of their own: see
[People elsewhere](#people-elsewhere). It keeps the same address for each
application, so a bookmark to it holds. When something changes, the page changes in place:
a section you opened stays open, what you are writing stays, and the lists stay where you
scrolled them.

- **Start.** A box for what you want built. It is there while nothing is written yet. What
  you write is the description, as if you had written it in `.espalier\description.md`, and
  the framer starts from it.
- **Now.** What waits on you, the build to try, what is running, the issues, and the
  last things that happened. The page opens on it when nothing waits to be answered.
- **Decisions.** Each question and what was decided, one at a time. See below.
- **Try it.** The build to try, started from here. See [Trying a build](#trying-a-build).
- **Designer.** How it looks on a screen: who holds the designer seat, the questions about
  it, the design, and what the designer reported.
- **Running.** Each call that is running, what is ready next, why the rest waits, and the
  last calls. A call opens on a page of its own, with its log, its task and its files.
- **Files.** The description, the frame, the architecture and the rest of what has been
  written. The architecture is drawn there: the systems in their layers, and which uses
  which. Who holds each **seat**, and how much reaches you, is changed here too, under
  **Roles**.
- **Pieces.** Every piece, where it stands, and what holds it back. From there you can
  choose another version, have the piece built again, or report an issue in it.
  **How it looks**, linked from there, is where you say how you want it to look, see
  the versions of a piece side by side, and give your verdict.
- **History.** Everything that happened, newest first, for everyone, for people, or for
  one role, piece or id. By each day is about how long people spent.
- **People.** Who is let in from elsewhere, and how they reach this computer. See
  [People elsewhere](#people-elsewhere).

**Other applications**, at the top, opens another one you have in a window of its own, or
sets up a new one.

When a build is ready to try, or something new waits on you, a notice appears at the bottom
of the page and stays until you open it or put it away. On **Now** is a button to be told by
the browser as well. The **search** box finds an id, such as `P0012`, the name of a piece, or
any words.

### Decisions

On the left is a list of everything, grouped by what is needed from you, and within a
group by *seat*: owner, technical lead, and so on. The buttons above it show one seat's
questions only.

- **Questions for you.** Tick a choice, or answer in your own words. You are asked only
  what changes the shape of the application: what it is for, who uses it, what goes in and
  comes out, and its main parts.
- **Asked about your answers.** Your answer was read back, and a model asked something
  about it or objected to it. Where the read-back added something you did not say, press
  Strike beside it. You are asked once.
- **Read back to confirm.** Confirm it or correct it.
- **To check.** What was decided without you. It is built on as listed and nothing waits
  on it. To overturn one, answer it. **Leave as is** takes it off the list.
- **Issues waiting on you.** A fault with no good fix, or an aim of yours that was missed.
  Press **Fix it now**, **Keep it for later** or **Drop it**.
- The rest needs nothing from you: other issues, requests to the platform, and what was
  set aside or dropped, any of which can be brought back.

Two buttons at the top are for more than one question:

- **Say something about the whole thing**, when what you want has changed, or the
  questions are going the wrong way or are too detailed. The application is framed again
  from your words, and what they were taken to mean is read back to you.
- **Have the questions looked over together**, when several wait and they overlap. One
  model reads them all, and drops or decides those that need nothing from you.

While either is being done, a band at the top says so, and nothing needs an answer.

### Who decides while you are away

**Start building** asks this, and **Running** changes it later, under **Change who
decides**. The choice is kept on the `ask:` line of `roles.md`:

| On the page | `ask:` | What reaches you |
|---|---|---|
| **Decide for me** | `nothing` | Nothing has to be answered. A model answers in your place, and nothing waits for you |
| **Ask me only about the big things** | `critical` | The frame, the targets and architecture, the kind of program and its language, what a collision check or the look-over raises, and a change to what one system offers another |
| **Wait for me** | `shape` | Every question that changes what the application is |

Until you have chosen, the page has **Decide for me** ticked, and a new application's
`roles.md` says `shape`. A detail is never put to you.

A question not put to you is answered by a model in your place, the *stand-in*, from your
description and what you have answered before. Its answers are on the list To check. To give
it more to go on, write `owner.md`, as
[`REFERENCE.md` says](REFERENCE.md#who-holds-each-seat-rolesmd-and-ownermd).

### People elsewhere

Other people can answer and say what they see from their own computers and phones, and so
can you when you are away. Both steps are under **People**:

1. **Pass the second address on.** The page has a second address on this computer, which
   lets nobody in without a link. A program of your choosing makes it reachable: Tailscale,
   a Cloudflare tunnel, Microsoft dev tunnels or Visual Studio Code. The view has what to
   type for each. Write the address that program prints into the box.
2. **Give each person a link.** A link says who its holder is, so send it to that person
   and to nobody else. It works until you take it back.

What a person may do follows from the seat they hold in `roles.md`. Anyone with a link
reads everything, says how a walk-through went, and reports an issue, which waits for you
to take it up. Someone who holds a seat also answers the questions for that seat. An owner
does everything that directs the work. What types commands into this computer is done only
at this computer. Whatever is recorded bears the name of whoever recorded it.

The models act on what an owner says and on what a seat's holder answers, and they work
with a console on this computer. So give a seat, or an owner's link, only to someone you
would let direct the work here.

The second address is open while the page is, so leave its console window open for as long
as people are to come in. [`REFERENCE.md`](REFERENCE.md#people-elsewhere) has the rest.

### Stopping the page

To stop, press Ctrl+C in the console. That is safe at any time. No new call starts,
and the calls that are running are ended, marked as stopped, and started again at the
next run, so what is lost is the time they had run. A result that is being written is
written in full first. Your answers were recorded when you gave them. The console then
asks whether to terminate the batch job. Espalier has ended by then, and either answer
is fine. Closing the browser tab stops nothing: the roles go on, and the same address
opens the page again. Do not close the console window itself while a call is running.
That ends the program without warning, possibly in the middle of writing a result. The
top of the page shows what is running.

## Going on to the building

Nothing here waits for the last question to be answered. The top right of every page says
whether the application is being built, with one button:

| It says | What goes on | The button |
|---|---|---|
| Not building | Your questions and answers are worked on while the page is open, and nothing else | **Start building** |
| Building | Everything that is ready: reading the platform, planning, building, trying | **Pause** |
| Building waits for you | Nothing, and no model is used, until you answer what it names under **Running** | **Pause** |
| Building, with nothing ready now | Nothing, and no model is used, until a tool is back or something else becomes ready. Your questions hold nothing up | **Pause** |
| Paused until a time | Your own answers are dealt with, and nothing else. Building goes on by itself at that time | **Resume now** |
| Building is stuck | Nothing. Work came to nothing twice and was given up, and the rest waits on it | **Pause**, and **Try it all again** below |

**Start building** opens on two questions: who decides while you are away
([above](#who-decides-while-you-are-away)), and whether to go on until you pause it, until
a time, or until there is a build to try.

When work gives up, a band under the header says how much and why, on every page. Put right
what it names, if anything, and press **Try it all again**. Starting to build tries it again
as well.

Something is said to be worked on only while a call is running on it. What is next in line
is "not started yet", "to be weighed" or "to be fixed".

Building does not depend on the page. On Windows it goes on in a console window of its
own, which opens minimized: close the page whenever you like, and leave that window. The
next page you open shows how it stands. On other systems building goes on until you pause
it or close the page.

**Pause** starts nothing new and lets the running calls finish. It asks for how long: until
you start it again, or until a day and time, when building goes on by itself. Your answers
are dealt with in either case. During a pause with a time, leave the same console window
open. **Resume now** ends the pause early, and **Running** has the time to change.

**Running** says more: since when, what it waits on, what is ready and what gave up. While it
is not building, **Start now** beside a call that is ready starts that one call and nothing
else.

Keep the computer from going to sleep: nothing is built while it sleeps, and a pause that
ends meanwhile is over when it wakes. If it restarts, open the page and press **Start
building**, also where building was paused until a time. It goes on from where it was.

**What is found wrong** is weighed before anything is built again for it. What does not work,
or gives a wrong result, is fixed at once. What is only rough is kept for later, and is taken
up when nothing more pressing is left. A build is kept, and you are told, when nothing is left
to fix in it at once.

## Trying a build

When every system is built, the application is assembled and examined. When nothing is
left to fix in it, that version is *kept*: the page tells you, the run prints `KEPT`, the
board leads with it, and the work goes on. Open **Try it** whenever you like.

After that the pieces are mended one by one, and the build stays as it was. **Now** and
**Try it** say which pieces have been built again since. To have them in a build, press
**Make a new build** there. Below it you can have one made by itself: whenever pieces have
changed, every few hours, or at a time each night.

- **Start it** runs the build in a console window of its own. **Run its checks** runs its
  tests there. Where the build is used in a browser, a link to it appears once it is up.
- **It is started from a copy,** made from the git commit of that build, so that what runs
  meanwhile does not change it under you. A build that was not committed is copied from
  the pieces as they are now, and the page says so.
- **The commands come from its builder,** which says how the application is built, started
  and checked. They are shown before you press anything, and are run on this computer as
  you. Where one is wrong or missing, as in a build from before builders were asked,
  give it once under the buttons and it is used from then on.
- **Go through it.** The walk-throughs of the frame are listed: what you can do with the
  application and what you then see. Say of each whether it works. One that does not
  becomes an issue, in your words.
- **Accept this build** marks one you are content with. Nothing stops, and nothing is
  frozen.
- **Report an issue you found** takes anything else. It is weighed like what the examiner
  finds.

## Keep Espalier up to date

Run `git pull` in Espalier's folder. An application needs nothing done to it.

The program is built once, into `run\out`. After a change to its source in `run\`,
delete the folder `run\out`, and the next command builds it again. That includes a
`git pull` that changes `run\`. Until then every command, and the answering page, says
that the build is older than its source. Close the page before deleting the folder: an
open page holds the program. Then run `<espalier>\espalier selfcheck`.

## When something looks wrong

| You see | It means | Do |
|---|---|---|
| The page says a build's folder is in use | The window the build was started in is still open | Close that window, and start it again |
| "This is an older build of Espalier" on a command, or a banner on the page | The source under `run\` has changed since the program was built, and the roles already use their newer texts | Close the page, delete `<espalier>\run\out`, run the command again |
| "A run is already going in this application" | One run at a time works on an application. Another `run` is going, or the page is open | Stop that one, or use `call` for a single role call, or open the page with `ask --run none` |
| "Building is stuck", or "Stopped after two tries" | A call's reply could not be used twice, it ran out of time twice, or it was not allowed to write its files | Read why, on the page or in the call's folder under `.espalier\calls\`: `task.md`, `reply.md` and the tool's log. Then press **Try it all again**, or run `.espalier\espalier retry` |
| "git would not make a branch for the work" | The application is on `main`, and git refused to leave it. The work goes on there | `git switch -c espalier` in the application's folder, and read what git says |
| "The application here is kept on the branch espalier" | `main` was checked out, and the application's files are on its own branch | Nothing, where it says that branch was checked out again. Otherwise commit or set aside what it names, then `git switch espalier` |
| "Calls through claude cannot run", or codex, agy or ollama | The tool is signed out, over its limit or not found. The run goes on without it: another model in the same seat takes its builds, and its brief or pushback is not waited for. It is tried again after 30 minutes | Nothing, for a usage limit. Otherwise fix the tool and check it with `espalier models --try` |
| "Stopped early: what is left needs ..." | Everything still ready needs a tool that cannot be called, and no other model holds those seats | Run again when the tool is back, or put another model in the seat |
| "No model holds the ... seat in roles.md" | A role has nobody to run it | Add the seat to `.espalier\roles.md` with a model that **This computer** lists |
| "... has no tools and ... needs them" | A model that can only reply holds a role that must read the platform or run code | Give that seat a model with tools |
| "Espalier's own machine.md has changed since this computer's file was saved" | A newer Espalier lists other models or settings, and this computer's file is the one that is read | Open **This computer**, see what differs, and save it again |
| "A Unity game is built on 4 repositories ... missing" | A repository the pack is started from is not in the folder they are read from | Clone what it names, and set the application up again |
| A version's folder cannot be removed, or a Unity project says it is open already | A Unity Editor is still open on it. One a call started is ended with the call, and one you opened is not | `unity status` lists them, and `unity close <project>` closes one |
| "The pack names no platform folder that exists" | The PLATFORM line of the pack's `pack.md` is wrong on this machine | Correct it |
| "The survey starts when the platform's parts have been read" | The catalog is not finished | `run --only cataloger`, or put `hold: cataloger` in `roles.md` to go on without it |
| A band saying the questions are being rethought, and the list dimmed | The frame is being written again from what you said, or the questions are being looked over | Nothing. The page moves on by itself |
| A call recorded as "stopped" | The run that launched it was closed before it finished | Nothing. It is ready again at the next run |
| A local model answers as if it had not read its whole task | An Ollama server was already running, with its own shorter context, and the task was cut short without an error | Quit that server. The run starts its own |

## Where to read more

`REFERENCE.md` has the rest, each in a part of its own: what lives where, who holds each
seat, every console command, how the building goes step by step, publishing, a platform that
is new to Espalier, git, and where to start Claude Code.
