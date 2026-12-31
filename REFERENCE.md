# Reference

What `START.md` leaves out. Open the part you need; none of it has to be read first.

| To | See |
|---|---|
| Know which folder holds what | [What lives where](#what-lives-where) |
| Say which model does what, and what still reaches you | [Who holds each seat](#who-holds-each-seat-rolesmd-and-ownermd) |
| Know more of how the page works | [More about the page](#more-about-the-page) |
| Let other people in, or use the page when you are away | [People elsewhere](#people-elsewhere) |
| Use the console | [The same from the console](#the-same-from-the-console) |
| Leave it to run, run one role, or publish | [How the building goes](#how-the-building-goes) |
| Decide an issue, or know what an aim is | [Issues and aims](#issues-and-aims) |
| Answer a guess, choose a version, or ask for a change to the platform | [What else comes back to you](#what-else-comes-back-to-you) |
| Use a platform for the first time | [A platform that is new to Espalier](#a-platform-that-is-new-to-espalier) |
| Merge what was built, or keep it on `main` | [Keeping it in git](#keeping-it-in-git) |
| Work on it with Claude Code | [Where to start Claude Code](#where-to-start-claude-code) |

## What lives where

| Thing | Holds | Written by a run |
|---|---|---|
| Espalier | The method and the program. This repository | Never |
| An application | Its state under `.espalier\`, and its code under `code\`. A folder of its own | Yes: everything a run produces |
| A pack | What one platform provides: where it is, how to work on it, its parts, an index of them by purpose, and its vocabulary. A folder of its own, shared by the applications built on that platform | By the cataloger and the surveyor |
| The platform | The library the applications are built on | Only by a repair you start |

Clone Espalier once. Any number of applications point at it, and no run writes to
it, so there is nothing in it to clean up and `git pull` brings it up to date. The one
thing made inside it is the built program, in `run\out`, which git ignores. The page
keeps its list of your applications in `%LOCALAPPDATA%\Espalier\applications.txt`, and
what you saved under **This computer** beside it, in `machine.md`.

That file has the same lines as Espalier's own `machine.md`, which says what each means,
and who holds each seat in a new application. Where it is there, it is read in place of
Espalier's own. A model that only Espalier's own lists can still be given a seat. Change it
by hand if you like. Saving it from the page keeps your lines, and puts the file as it was
beside it, in `machine.before.md`. Delete it to go back to Espalier's own. When Espalier's
own changes after that, as with a new model's name, every command says so. The variable
`ESPALIER_MACHINE` names another file to use.

`espalier computer` shows what was found. With `--save` it keeps the seats it suggests, or
the ones you saved before, and with `--try` it first sends each model one line.

What a role call makes on the way to its result is removed when the call ends:

- its temporary folder, `espalier\<application>-<call>\` in this computer's own temporary
  folder. `TMP`, `TEMP` and `TMPDIR` name it for everything the call runs
- its working folder, `.espalier\calls\<call>\work\`
- the folder a comparer or an examiner tries the code in, `compare\<call>\` beside a
  piece's versions or `examine\<call>\` under `code\`
- the programs it started and left running, such as a web server or a browser. A build
  server that other calls use as well is left, and ends by itself

The call's record stays: its task, reply, logs, and the files it wrote for its role. What
could not be removed, because a program held it, goes when a later call ends or the next
run starts. A run that starts also empties `examine\` and every `compare\` of what calls
that have ended left there, so keep nothing of your own in those. In an application from
before Espalier did this, the first run can take some minutes over it.

A builder works in the folder of the version it is building, under `code\`. A build you
try is copied to a folder beside `code\`, such as `code-try-v3\`, which git ignores. The
copy before it is removed.

## Who holds each seat: roles.md and owner.md

Who holds each seat here. A seat is a role, or an audience that points are sent to. A
holder is a model that **This computer** lists, or a person. A new application begins with
the seats you saved there.

```
owner: Roger
platform-maintainer: Roger
question-writer: claude-opus, codex
pushback: claude-sonnet, codex
collision: claude-sonnet, codex
builder: claude-sonnet, codex
builder small: claude-haiku
small plan: 5
overseer: claude-opus
outfitter: claude-opus
repair: claude-opus
hold: repair
tech-lead: Roger
database-designer: claude-opus
ask: critical
wait: 2h
stand-in: claude-opus
```

- Versions of one spec go to the builder seat's models in turn, starting at a different
  model for each piece, so two versions come from two models. A leaf whose plan has `small
  plan` steps or fewer goes to the `builder small` seat first.
- A point marked `FOR: <seat>` waits for the people in that seat and is built on
  meanwhile. If the seat holds only models, the point is settled without anyone, by the
  briefs and a pushback, or for the `designer` seat by an answer from one of its models. A
  seat that is not listed falls to the owner.
- A role listed after `hold:` is never started by an orchestration. Someone starts it.
- Where `overseer` is not listed, the framer seat's first model looks the questions over.
  The same holds for `outfitter`.
- Where `examiner` is not listed, the comparer seat's first model tries the assembled
  application. Where `architect` is not listed, the decomposer seat's first model sets
  the architecture. Where `follow-up` is not listed, the cataloger seat's first model
  looks at requests again.
- `tech-lead` answers how the application is built: its language, its tools and its
  libraries. Give it a model in place of a person where the owner should not be asked
  such things.
- `designer` answers how it looks and feels on a screen: sizes, colors, type, where things
  sit and what a part looks like. See "A model can design the screens", below.
- `reviewer` reads the code as the programmer who changes it next would. Nobody holds the
  seat unless you add a line such as `reviewer: claude-opus`. It needs a model with tools.
  Its first model then reads the code of each system once the system has been tried, and
  the whole application once that is assembled and examined. It reports five things at
  most each time: a type written twice, a name the platform already has, a piece nothing
  uses, code that builds on this computer only. Each is an issue, weighed and fixed or
  kept for later like any other. The pieces that use a system wait for its reading.
- `documenter` writes `README.md` and `ARCHITECTURE.md` at the top of the code folder for
  each build that is kept, from the code, for a programmer who did not build it. Where it
  is not listed, the architect's model writes them. It changes no code and nothing waits
  for it. The commands it gives are the ones the build's builder gave, and the build's
  record says what the documenter could not check. In git the two files are committed by
  themselves, after the build. `espalier call documenter app` has them written again.
- `ask` says which points still reach a person in a seat. `shape`, the default: every
  point of shape. `critical`: a point of shape from the framer or the architect, from
  the outfitter for the owner, from a collision check or the overseer, and one with
  `INTERRUPT: yes`. `nothing`: none. A detail never reaches a person. The stand-in
  answers every point that waits for a person and that the line does not put to them.
  An issue that waits for the owner reaches them at `shape` and `critical`. A piece whose
  comparisons ran out reaches them at `shape` only.
- `wait`, where it is given, is how long a point waits for a person before the stand-in
  answers it, such as `2h` or `90m`. With no line, it waits as long as it takes. It holds
  for an issue and for a piece whose comparisons ran out as well.
- `new build`, where it is given, has the whole application built again by itself once a
  build is kept: `when quiet`, whenever pieces have been built again and the work in hand
  is done; `every 3h`, after that long; `at 02:00`, each day at that time. With no line,
  or `when asked`, one is made only when you ask. See [Publishing](#how-the-building-goes).
- `stand-in` is the model that answers as the owner would. Where it is not listed, the
  framer seat's first model does. What reads back the owner's own words, or what the
  overseer did, stays theirs.

### owner.md

Written by the owner, and only read. The stand-in is given it, with the owner's record:
every answer a person gave in this application, and in each application a `RECORD` line
names.

```
WHO: <who the owner is, and how they decide, in their own words>
RECORD: <another application's folder>        words after two spaces are a note
STANDING: <a rule they hold to on every point, in their own words>
```

### What the stand-in does

The questions not put to you are answered by the stand-in, a model that answers as you
would. It is given your description, `owner.md` if you wrote one, and your record:
every answer you gave here, and in the other applications `owner.md` names on its
`RECORD:` lines. Its answer is read back and pushed back on as yours would be, and is
built on. A question it was unsure of, or whose answer a model still objects to after
the stand-in replied, is put to you as well, with the stand-in's answer shown as what
is built on until you answer. Every answer it gave is on the list To check, with where
it came from and how sure it was. To overturn one, answer the question yourself. To
leave one as it is, press **Leave as is**, or `.espalier\espalier confirm P0012`.

With `wait: 2h` in `roles.md`, a question that waits for you two hours is answered by the
stand-in as well, and listed the same way. Without it, a question waits as long as it
takes, and is built on meanwhile.

The same two lines cover two other things that wait for you. An issue with no good fix
goes to the stand-in at `nothing`. A piece that was built again twice, with no version
good enough to go forward, goes to it at `nothing` and `critical`. What it decided is
listed on the board, the ones it was unsure of first, each with the command to decide
otherwise. A few things come to you even at `nothing`: a fault that is still there after the
stand-in had it fixed once and would fix it again, a piece it had built again once and
would build again, an issue you raised that it would drop, and a rule of yours that it
would change. An issue the stand-in is deciding is under Issues to be dealt with, and you
can still decide it yourself.

At every setting, the stand-in also looks over the details that were decided and the
guesses builders made. It overturns only one that goes against something you said, and it
must name what. This takes a call now and then, and none until you have answered something.

A system is not broken down while a walk-through in the frame that passes through it
waits for your answer. The other systems are.

## More about the page

### Decisions

On the left is a list of everything, grouped by what is needed from you. Within a group
it is divided by **seat**: what is asked of the owner, of the technical lead, of the
platform's maintainer, and so on, with who holds it. The buttons above the list show
one seat's questions only, for when the person at the page answers for that seat. After
an answer, the page goes on to the next question for the same seat.

- **Questions for you.** A box to tick for every choice, and one box for your own
  words. You are asked only what changes the shape of the application: what it is for,
  who uses it, what goes in and comes out, and its main parts.
- **Asked about your answers.** Your answer has been read back, and a model asked
  something about it or objected to it. A question comes with choices to tick, and an
  objection can be agreed with by a tick. Where the read-back added something you did
  not say, each part has a Strike button. There is one box for anything else. You are
  asked once: after your reply the answer is read back a last time, and then it stands.
- **Read back to confirm.** Confirm it or correct it. What the models still doubt is
  listed there, and you are not asked about it.
- **To check.** What was decided without you: details that were not asked, questions
  decided when they were looked over together, the stand-in's answers, and guesses a
  builder made. Each is built on as listed, and nothing waits on it. Its own page lists
  them by how much rests on each. **Leave as is** takes one off the list, and it comes
  back if its rule changes; from the console, `.espalier\espalier leave P0009`. To
  overturn one, answer it. A guess is right, or wrong and its piece is built again.
- **Issues waiting on you.** A fault that is serious and has no good fix, or an aim of
  yours that was missed. It shows what was found, the evidence and the fix that was
  proposed, if there is one. Press **Fix it now**, **Keep it for later** or **Drop it**,
  with your own words in the box if you have any.
- **Issues to be dealt with**, and **Issues kept for later.** Nothing here waits on you.
  Any of them can be opened and decided otherwise.
- **Requests to the platform.** The ones that are open. Each can be started, marked
  merged or declined, or given a word on how it is to be met.
- **Looked over and left as is.** What you took off the list to check.
- **Set aside.** What you answered, or were asked, before you changed course, where
  what you now want does not rest on it. It is kept and is no longer a rule. Any of it
  can be brought back, and it is used to settle the same question if it comes up again.
- **Dropped.** Questions that no longer arise. Any of them can be brought back.

After each answer the page moves to the next of the same kind. While the page is open, an
answer is read back within about a minute, and the page shows what each model asks as
it comes in. Leave the console window open. Ctrl+C closes it. `ask --run none` opens a
page that only records.

The first time, the framer writes the frame from your description, which takes several
minutes, and its questions then appear. A strip under the header says what is running.
What the application is delivered as, and what it is built with, are chosen later, by
the architect and then the outfitter, and the choices that are yours to make appear as
questions too.

### Changing course

At the top of every page is **Say something about the whole thing**. Use it when the
questions are going the wrong way or are too detailed, or when what you want has
changed. Your words go into the description, the frame is written again from it,
questions that no longer arise are dropped, and what your words were taken to mean is
read back to you as the first question. Your earlier answers stay as rules only where
what you now want rests on them. The read-back lists the ones that still stand and the
ones that were set aside. Saying the same in the middle of an answer works too.

### Having the questions looked over

Beside it, when two or more questions wait, is **Have the questions looked over
together**. Questions are raised one at a time and can overlap. One model then reads
every answer you have given and every open question at once. A question that asks what
another asks is dropped, one that an answer of yours already settles is decided at that
answer, a detail is decided, and several narrow questions can become one wider one.
What was done is read back to you as the first question, a few minutes later. Tick
"That is fine", or say what is wrong and the questions are looked over again with your
words. Everything it dropped is under Dropped and everything it decided is under
To check, so each can be undone on its own.

### While it is working

While the frame is being written again from something you said, or the questions are
being looked over, a band at the top of the page says so, with how long it has been
running and how long it took the last time. The questions in the list are dimmed, each
is folded away on its own page, and the front page asks for nothing. Nothing needs an
answer then. When it has finished, the page goes to the read-back by itself. At any
other time, a strip under the header names each call that is running and for how long.
A read-back that waits for you is answered before the questions are looked over.
The Running view has the whole of it.

## People elsewhere

The page at its own address asks nobody who they are: whoever is at this computer is taken
to be its owner. So that address answers this computer only, and turns away a request that
a program passed on from somewhere else. For everyone who is not at this computer the page
has a second address, and nobody is answered there without a link of their own. It is the
page's own port plus a thousand, such as 9712 for a page at 8712. `espalier ask --door <n>`
gives it another port.

### Passing the second address on

The second address answers on this computer only as well. A program of your choosing makes
it reachable from elsewhere. Which one is yours to decide: Espalier needs none of them and
calls none of them. With the port as **People** shows it, here 9712:

| With | What to type | Who then reaches it | The address it gives |
|---|---|---|---|
| Tailscale | `tailscale serve --bg 9712` | Your own devices, and people in your Tailscale network | Stays the same |
| Tailscale Funnel | `tailscale funnel --bg 9712` | Anyone who has the address | Stays the same |
| A Cloudflare quick tunnel | `cloudflared tunnel --url http://127.0.0.1:9712` | Anyone who has the address. Needs no account | New each time it is started |
| Microsoft dev tunnels | `devtunnel host -p 9712 --allow-anonymous` | Anyone who has the address | New each time, unless the tunnel is made first with `devtunnel create` |
| Visual Studio Code | The Ports view: Forward a Port, 9712, then Port Visibility, Public | Anyone who has the address | Not said in its documentation |

Each line is as that program's own documentation gave it in December 2026. **None of them
has been tried with Espalier yet**: the second address was tried on this computer only.

- **Pass on the second address's port and no other.** The page's own port asks nobody who
  they are. It turns away what Tailscale, Cloudflare and dev tunnels pass on, because they
  mark what they pass. A program that passes a connection on unmarked, as an SSH forward
  does, cannot be told from a browser on this computer.
- "Anyone who has the address" still needs a link to be answered. Without one they are told
  that the page is for the people its owner let in, and nothing else, not even its name.
- Each of these programs gives the page an `https` address. The second address itself
  speaks plain `http`, which is why it answers on this computer only and is not opened to
  the local network.
- Whatever passes the address on carries everything that people elsewhere read and send.
  Choose a program, and a service behind it, that you trust with that.
- The second address is open while the page is, and while this computer is awake. Leave the
  page's console window open for as long as people are to come in. Building in a window of
  its own goes on without the page, but nobody elsewhere sees it meanwhile.
- Write the address the program gives into the box under **People**. The links are then
  written out with it. Where the address is new each time, write the new one there and send
  the links again: each person's own part of the link stays the same.

### A link for each person

**People** lists everyone `roles.md` names, and whoever else you let in. **Make a link**
gives a person an address that ends in 32 characters drawn at random. Opening it once makes
that browser theirs for 90 days. **Take it back** ends it at once, and so does making a new
one. **leave**, beside their name at the top of the page, ends it in that browser alone:
the link itself still works, and a browser keeps it in its history. Someone who used a
computer that is not theirs asks you for a new link afterwards, which ends the old one.

The link is all that says who someone is, so send it to that person and to nobody else.
Take it back when in doubt and make a new one.

To get a link onto a phone, open **Show it as a code to scan with a phone** under it, and
point the phone's camera at the screen. The code holds the whole link, so there is one only
once the address is written in the box above, and whoever scans it is taken to be that
person. The program draws it on this computer: the link is sent nowhere to be drawn.

The links are kept in `%LOCALAPPDATA%\Espalier\people\`, one file for each application, and
never with the application, whose folder goes into git. The variable `ESPALIER_PEOPLE`
names another folder. A list goes by the application's folder: links made for one
application let nobody into another that is made in the same folder later.

### What each may do from elsewhere

| Who | May |
|---|---|
| Anyone with a link | Read all of the application's page, with what each model was sent, how it was called and what it replied. Say how a walk-through went. Report an issue, which waits for an owner to take it up |
| Someone who holds a seat | Also answer the questions for that seat, and their answers are built on as an owner's are. The platform's maintainer decides requests to the platform. Whoever holds the `looks` seat says how a piece looks |
| An owner | Also answer any question, decide issues and guesses, choose versions, accept a build, start and pause building, and start a build to try |
| Nobody | Change the command lines a build is started with, who holds the seats, who is let in, or this computer's models, or open another application. That is done at this computer |

- The models work with a console on this computer, and they act on what an owner says and
  on what a seat's holder answers. So give a seat, or an owner's link, only to someone you
  would let direct the work at this computer.
- What someone who is not an owner reports waits for an owner. It is listed with what waits
  on you, and **Take it up** has it weighed like an issue of your own. Until then nothing
  is built from it, no model is given it, and nothing waits on it. From the console that is
  `espalier issue <issue> weigh`. To have someone's issues weighed without it, name them as
  an owner.
- What is not someone's to do is still shown to them, greyed out, and the page says once
  that it is.
- Whatever is recorded bears the name of whoever recorded it: an answer, a reply, an issue,
  a verdict, how a walk-through went. What several people say of the same walk-through is
  kept side by side.
- To give someone a seat, name them in `roles.md`, under **Files**. Several people can hold
  one seat: `owner: Roger, Ana`. A seat they are given, or lose, holds from the next thing
  they do.
- Only an owner says how much an issue matters. One that an owner took up is not dropped by
  a model: where a model sees no issue in it, an owner is asked.
- The top of the page tells each person what waits on the seats they hold. A notice that
  the `NOTIFY` line sends still goes to you alone. Where a thing waits for someone else, it
  says for whom, by name.

### A build that is used in a browser

A build you start runs on this computer, at an address such as `http://localhost:5000`.
Someone elsewhere reaches it only if you pass that port on as well, and write the address
it is given into the second box under **People**. They are then shown that address under
**Try it**. Whoever has it reaches the build without a link: what answers there is your
application, and it lets in whom it lets in.

An owner who is elsewhere can start a build. It starts on this computer, in a window there.

## The same from the console

Everything the page does can be done from the console, in the application's folder or
anywhere under it. `.espalier\espalier help` lists every command.

```
<espalier>\espalier init --pack <its folder>   set the folder you are in up as an application
                                             add --platform <folder> to start a new pack there
.espalier\espalier ask                       open the page. So does .espalier\espalier alone
.espalier\espalier board                     what is waiting on whom, and the framer's questions
.espalier\espalier answer P0003 your answer  it is read back, never taken as final
.espalier\espalier run                       reads it back, pushes back, rebuilds what rests on it
.espalier\espalier reply P0003 your reply    to what was asked about it; the answer is kept
.espalier\espalier confirm P0003             the read-back is right
.espalier\espalier say your words            about the whole application, to change course
.espalier\espalier restore P0003             bring back a question that was dropped
.espalier\espalier oversee                   have all the questions looked over together
```

### Useful to know

- `ready` says what would run and starts nothing.
- `run --only framer` runs one role and stops. Read what it wrote, then let the next
  role go.
- After moving Espalier, or on another machine, run `init` in the application again. It
  leaves the state alone and writes the two way-in files again.
- `call framer app` writes the frame again by hand. It keeps the points already raised.
- A call's log, `log.jsonl` in its folder under `.espalier\calls\`, can be read while
  the call is still running.
- `run --under tree/render` works one system only, and `run --under pack` only the
  reading of the platform.
- Ctrl+C ends the calls that are running. Nothing from them is applied, and the next
  run offers them again.
- Every call leaves a folder under `.espalier\calls\` with the task given, the reply,
  the files the role left, the command line and the tool's own log.

Local models: the run starts the Ollama server itself, with the context length in
`machine.md`, and stops it at the end. If a server is already running, quit it first.

## How the building goes

What **Start building** does can be done from the console:

```
.espalier\espalier ready                  what is ready now, without starting anything
.espalier\espalier call surveyor app      run one role call. The page may stay open
.espalier\espalier run --only surveyor    run every call of one role. Close the page first
.espalier\espalier run                    run everything that is ready, until nothing is
.espalier\espalier run --persist          the same, but rest when nothing is, and go on later
```

`run` reads what is ready from the state, starts those role calls side by side, turns each
reply into state, and goes round again. It prints one line when a call starts and one
when it ends, and stops when nothing is ready. It never stops to wait for you. One run
at a time works on an application, and the open page counts as one. While a run goes, the
page records what you say and that run takes it up. **Pause** on the page stops it, or,
with a time, holds it until then.

A single `call` is not a run, so it can go beside one, and several can go at once from
separate consoles. Whatever one console has running, no other starts again: a run leaves
it to finish there, and a second `call` for it says so and starts nothing.

**Leaving it to run.** With `--persist` the run does not end when nothing is ready. It
rests: it makes no call and uses no model, and goes on when you answer something, a tool
is back from its limit, or anything else becomes ready. This is what **Start building**
starts.

```
.espalier\espalier run --persist                  until it is stopped
.espalier\espalier run --persist --until 07:00    until the next 7:00
.espalier\espalier run --persist --until kept     until a build is kept
.espalier\espalier stop                           from another console: end it cleanly
.espalier\espalier pause --until 07:00            hold it until the next 7:00, when it goes on by itself
.espalier\espalier resume                         have it go on now
.espalier\espalier retry                          try again everything that gave up
```

`pause` also takes a day, as `--until "2026-12-26 07:00"`. The run stays in its window, lets
the running calls finish, and until then starts only what deals with your own answers. The
stand-in answers nothing meanwhile. A run that is to end before that time is not paused.

At a time, or at a kept build, it starts no new call and lets the running ones finish. The
first lines of `.espalier\board.md` say whether it is working or resting, since when, and
what it waits on. What it prints is also in `.espalier\run.log`, with times.

Before you leave it, set how much is to wait for you, with the `ask` and `wait` lines of
`.espalier\roles.md` (see [Who holds each
seat](#who-holds-each-seat-rolesmd-and-ownermd)). You can change them while it runs. To be
told when something waits for you, name a command on a `NOTIFY` line in `machine.md`,
which says how. Keep the computer from going to sleep: a run does nothing while it sleeps.
If the computer restarts, start the run again, and it goes on from the state. Once a first
build has been kept, add `--publish` to have the whole application assembled again.

To run one role over everything that is ready for it: `.espalier\espalier run --only
decomposer`. How many go at once through each tool is the `PARALLEL` line of `machine.md`.
The run goes on until nothing is ready for that role, which for the decomposer means down
to the smallest pieces, not one level. `Ctrl+C` stops it.

To look at each step before the next is taken, go one role at a time, in this order:
surveyor, architect, outfitter, decomposer, binder, then builder, comparer, examiner and
triage together. Those four go together because a system is tried on its own before
anything is built on it: `.espalier\espalier run --only builder,comparer,examiner,triage`.
Read what each one wrote before the next goes:

| After | Read |
|---|---|
| surveyor | `.espalier\survey.md` |
| architect | `.espalier\architecture.html` in a browser: the architecture in short, which system uses which, a diagram of the shape proposed and of each other shape it could take, and the questions on it. For the detail, `.espalier\architecture.md`: the layers, the systems, what each offers the others, and the questions it raised on interfaces that could take more than one form |
| outfitter | `.espalier\outfit.md`: the language, what each target is written with, how it is built and tested, and which needs the survey marks missing are met by a library from outside the platform |
| decomposer | The specs under `.espalier\tree\`: one `spec.md` for the application, one per system, one per piece |
| binder | The `binding.md` beside each spec |
| builder | The code under `code\`, one folder per version of a piece, each with its `version.md` |
| comparer | The comparisons under `.espalier\evidence\`, and the CHOSEN line of each spec |
| examiner | The EXAMINED line of `.espalier\tree\spec.md`, which names the evidence folder: what was tried of the frame, what broke, and what could not be tried. Each system has a TRIED line in its own spec, from being tried on its own before anything was built on it |
| triage | The files under `.espalier\issues\`, and the board, which lists each issue with its weight and what is being done with it |

How the application is delivered is chosen first, by the architect: which targets, and
which known architecture for each. Which targets is a question for you. What it is built
with is chosen next, before anything is broken down or built. The outfitter starts from
the targets and from what the pack says an application on the platform is written in,
and raises each choice as a question. Those questions go to the `tech-lead` seat in
`roles.md`. It is you until you put another name there, and it can be a model: then such
a question is settled without a person. A choice the platform settles is not asked. It
is built on and listed, and you overturn it by answering it. The breakdown waits for the
outfit, and when an answer replaces a language, a tool or a library, everything that was
built is built again.

When the platform moves to a new commit, a run first reads again the parts whose files
changed. Then each piece whose `binding.md` names a file that changed goes back to the
binder, which is shown its binding and those files, and the piece is built again. A
piece whose binding names no changed file keeps its binding and its code.

Pieces are built in order. A piece is built after the pieces it uses, against their
code, so at first only the pieces that use no other are ready, and the board says how
many come after. A piece that waits on a request holds back the pieces that use it. A
version from a model without tools was never run by its builder, so the comparer builds
and runs it before it can be chosen. Each system is tried on its own by the examiner as
soon as it is built, and nothing is built on a system until that is done and what was
found there has been weighed.

A piece that is built again is mended: its builder starts from the version it replaces
and changes what the reason touches. A rule you change under a piece that is already
built waits until the work in hand is done, and is then taken with the other changes,
so the piece is read and built again once. The rule itself is in force at once.

**Each piece's code is in one folder.** Under `code\`, each piece has a `src` folder
that holds the version chosen now, and a piece refers to the pieces it uses there. The
first build of a piece, and a build after its spec was written again, compares several
versions in numbered folders beside `src`. The one chosen is copied into `src`, and the
numbered folders are removed. Every other build changes `src` in place. When the code in
`src` changes, its system is tried again on its own, and nothing that uses it is built
again. Where its builder said that a piece using it would see something different, each
piece in another system that uses it gets an issue, which triage weighs. This needs a
`BUILD OUTPUT` line in the pack's `pack.md` that names the folders a build writes inside
a piece's folder, such as `BUILD OUTPUT: bin, obj`, or says `NONE`. Add any folder your
builders make to try their code. Without the line nothing goes in `src`, the numbered
folders stay, and a piece is built again whenever a piece it uses is.

**Publishing.** The whole application is assembled and examined once, for a first build
to try. After that a run works on the systems and leaves the application as it was, and
the board says how much has been chosen since. On the page, **Now** and **Try it** say
beside the build which pieces have been built again since, and **Make a new build** asks
for the application to be assembled again from what is chosen now, and examined. Whatever
is building then does it once the work in hand is done, before the issues kept for later.
Where nothing is building, building starts for it and pauses when the new build is kept.
**Do not make it** takes the asking back.

Below it, **New builds are made ...** says when one is made without your asking, and
changes it: only when you ask, whenever pieces have been built again and the work in
hand is done, every so many hours, or each day at a time. It is the `new build` line of
`roles.md`. One is made only where pieces have been built again since the last build, and
only while building is going. While the whole application is tried, which takes about an
hour, the issues kept for later wait. What you record is still taken up.

From a console, the same is:

```
.espalier\espalier run --publish
```

A piece that holds copies of other pieces' code, such as a package, is built again first
if any of that code has changed. The board says when one is behind.

From a console it goes through the issues kept for later first, so it can take hours, and
suits a run overnight. To start one at 1:00 each night from Windows Task Scheduler, in a console in
the application's folder:

```
schtasks /Create /TN "Espalier publish" /SC DAILY /ST 01:00 /TR "cmd /c cd /d %CD% && .espalier\espalier run --publish > .espalier\publish.log 2>&1"
```

It runs as you, with your tools signed in, while you are signed in to Windows. Where
the application's folder is a git repository, a build that is kept, because it was
examined and nothing is left to fix in it, or that you accept, is committed: the state,
each `src` folder, and a `code\.gitignore` that leaves out what `BUILD OUTPUT` names and
what the examiner and the comparer write to try the code. The build's record names the
commit, so what later runs change does not lose it.

### Pictures and drawings on the page

- **The architecture is drawn.** Under **Files**, **Architecture**, the systems stand in
  the bands of their layers, the highest at the top, with an arrow from each system to the
  ones it uses. It is drawn from the file each time, so it is never behind. Point at a
  system to see only its own arrows: solid to what it uses, dashed from what uses it. A
  system that is broken down leads to its page. What passes between the systems, and the
  application from outside, are on a page of their own, linked under the drawing.
- **A document can show a picture.** Put the file in `.espalier\pictures\`, and write a
  line in the document such as `![the board on a phone](pictures/board.png)`. The words in
  the brackets say what it shows. The page draws it wherever it shows that document: the
  design on the **Designer** tab, anything under **Files**, an issue, a spec. Pictures a
  trial left can be shown the same way, as `evidence/E0012/home.png`. Only a picture inside
  `.espalier\` is drawn, of 8 MB at most, as PNG, JPEG, GIF, WebP, BMP or SVG. A role
  that is given the document is told where such a file is. Whether a model then opens it
  has not been tried.

## Issues and aims

**What is found wrong is an issue.** The examiner names every promise it sees broken,
and each becomes a file under `.espalier\issues\`. Triage weighs them before anything is
built again:

| Weight | What it means | What happens |
|---|---|---|
| blocking | Something asked for does not work, or the application cannot be used | Fixed now |
| serious | A wrong result or lost work in a case that will be met | Fixed now |
| minor | It works, but is rough | Kept for later |
| nice to have | Polish, or something nobody asked for | Kept for later, last |

A blocking or serious issue with no good fix waits for you, and the rest of the work
goes on. When nothing more pressing is left, the run goes through the issues kept for
later, most serious first, about ten at a time.

**A degree is not a promise.** How fast, how big and how many are degrees. You are not
asked how fast something must be, and no role sets a time or a size. You are asked what
a person sees and can do while something takes long. A degree you give is an aim, kept
as softly as you said it, unless your own words make it a limit, such as "must" or
"never more than". A degree nobody gave is left open, and "I do not care yet" is an
answer: nothing is built for it and nothing is measured against it. The examiner
measures each aim, and writes down what it saw where a degree is left open. The board
lists both beside the build to try, and none of it is a fault.

An aim that is missed is one issue, and it keeps no build from being kept. With each aim
are kept the options for when it cannot be met: what the application would do instead,
or what could be tried. What is tried next is one of those, and not the same degree
again. Triage takes one where the aim is not yours. Where it is yours, the issue waits
for you with the options and the one triage would take:
`.espalier\espalier issue I0007 fix "<the option, in your words>"`, `later` or `drop`.
To change the aim itself, or to say you do not care about it yet, answer its point.

From the console:

- What you find: `.espalier\espalier issue "<what you saw>"`. Add `--on <piece>` if you
  know where, and `--weight "nice to have"` (or `blocking`, `serious`, `minor`) to give
  its weight yourself.
- To decide an issue: `.espalier\espalier issue I0007 fix`, `later` or `drop`, with your
  words after it in quotes if you have any.
- To mark a build: `.espalier\espalier accept "<your words>"`, or
  `accept v12 "<your words>"` for one that is not the latest.

**What moves is recorded, and how it looks is yours to say.** Where the application has
something that moves, such as an effect or a thing that follows a finger, the comparer
and the examiner record it: a short run of pictures, kept with the evidence. The page
plays each one with its evidence, and all of them at `/recordings`, which **Try it**
links to. A role says what moved and whether it did what was promised. It does not say
whether it looks or feels good. Sound is not recorded. How a screen is looked
at is the platform's matter: where the roles do not find a way themselves, say it in
the pack's `pack.md`, under "Building on it".

**How it looks** is a page of its own, `/looks`, which **Now**, **Pieces** and **Try it**
link to. It has three parts. The design of the screens is on the **Designer** tab, below.

- *What you want.* A few qualities, one on a line, with what you want and what you do
  not: `quick: an effect is over before the next move | it holds the game up`. This is
  the rubric, kept in `rubric.md`. Whatever is built afterwards is given it. On a new
  application the framer drafts one from your description, and the page says so until
  you save it. Nothing is ever marked as a fault for a quality.
- *Side by side.* For each piece that has pictures or recordings, its versions next to
  each other, a row for each thing shown. Recordings start together and loop.
- *Your verdict.* Pick a version, say what you think in your own words, and where you
  want, have the piece built again from the version you picked. Your words are kept
  beside the piece in `verdicts.md` and are given to whoever builds it next. Picking
  another version has what was built on the old one built again.

Nothing waits for a verdict. A piece is built on as it was chosen, and **Now** says how
many pieces have pictures you have not looked at.

**A model can look in your place.** No model gives a verdict unless you give one the
seat: add a line such as `looks: claude-opus` under **Files**, **Roles**. It needs a
model that opens pictures and has tools. It is then called once for each chosen piece
that has pictures nobody gave a verdict on, and again when new pictures are taken of the
piece. It says for each quality of your rubric what the pictures show, and picks a
version, which is chosen as if by hand. It can have a piece with no parts built again,
once. Anything more, and whatever it would change in the application as a whole, it
leaves to you in words. The page marks its verdicts as a model's, with a link to what
it saw, and lists those pieces apart from the ones you looked at. Your own verdict
stands above it. Take the line out to stop it.

**A model can design the screens.** The looks seat sees one piece at a time. Nobody sees a
whole screen, and builders that work apart each pick their own sizes and colors. To have a
model do both, and answer what is asked about how it looks, give one the `designer` seat: add a line such as `designer: claude-opus`
under **Files**, **Roles**. It needs a model that opens pictures and has tools.

- **Before anything is built** it writes `design.md`: what has to look the same on every
  screen, in sizes, type, colors and the parts that come back, using what the platform
  already has for that. Every builder of something a person sees is given it. It is on
  the **Designer** tab, marked as a model's until you change it and save: it is then yours,
  and no model writes over it. Nothing is built for the few minutes this takes.
- **After a build is assembled and tried** it looks at the pictures that trial left of
  whole screens, once for each build, and reports at most five things that are weak, each
  with what would mend it. A report is listed with the issues and waits for you: take it
  up and it is weighed and fixed like any issue, or drop it. Nothing is built from a
  report until then, and nothing waits for one.

**Questions about how it looks go to this seat.** A role that raises a question about how
something looks, moves or is laid out on a screen marks it `FOR: designer`.

- Where a person holds the seat, the question waits for that person, as one for the tech
  lead waits for theirs. Models in the seat beside them still write the design and look at
  whole screens.
- Where only models hold it, one of them answers in your place, from the design, your
  rubric and your words. Another model pushes back, the designer replies once, and the
  answer is listed for you, to leave or to overturn. It comes to you as well where the
  designer was unsure or a model still objects, unless you asked to be asked nothing. While
  several designs are compared, the model whose design is built to answers. Where the call
  cannot run, the question is settled by its briefs, as for any seat only models hold.
- With nobody in the seat it comes to you.

The **Designer** tab holds all of it: who has the seat, the questions about how it looks,
the design, and what the designer reported.

It sees only what the trial took pictures of, and says what it could not see. Where you
change the rubric after the design was written, the run says so, and
`espalier call designer app` has it written again.

**Several designs to choose from.** With two models on the line, such as
`designer: claude-opus, codex`, each writes a design, apart from the other. Neither is
the one yet. A piece that draws something is built in a version to each, so that you see
the same piece in both. Until one is chosen the first is the one to go by, and nothing
waits.

- **You choose** on the **Designer** tab, at any time: each design can be read there, with
  the pieces that were built to more than one, and a button under each.
- **Or a model does, in your place**: one in the `looks` seat that wrote neither, once
  three pieces show both. Its reason is kept in `design.md`. Without such a model the
  choice stays with you.

A piece whose chosen version was built to the other design then takes its version built
to the chosen one, or is built again to it. A version you chose by hand stays. The model
that did not write the chosen design is the one that looks at the whole screens. This
costs the pieces that draw something one more version each, and one more call to write a
design.

A design belongs to a model on the line. Take a model off the line and its design is no
longer compared: it is moved to `designs/left/` in the application's state, and a model
you put on the line writes its own. A design that was already chosen is in `design.md`
and stays, whoever wrote it.

## What else comes back to you

Three kinds of thing can come back to you while pieces are built:

- **A question.** It appears on the page like the others.
- **A guess.** A builder that could not wait made one and flagged it. It is built on,
  and the page lists it under To check. From the console:
  `.espalier\espalier flag F0001 confirmed` or `overturned`, and the piece is built again.
- To choose a version yourself, where the comparer chose another or chose none:
  `.espalier\espalier choose grid/cells v2`. What was built on the other is built again.
- **A request to change the platform.** It is for whoever maintains the platform, and
  nothing is changed until they start it: `.espalier\espalier call repair R0001`. When
  the change is merged or turned down: `.espalier\espalier request R0001 merged` or
  `declined`. Where a request can be met in more than one way, the maintainer says which
  before starting it: `.espalier\espalier request R0001 say "<their words>"`. Repair is
  given those words, and they come before its own rule, which is to change the member
  that is wrong and add none beside it. When the platform changes, an open request that
  names a file that changed is looked at again without being asked, by `follow-up`,
  which only reads, and it is closed if the platform now meets it. To start those
  yourself instead, put `follow-up` on the `hold:` line of `roles.md`.

  Reading the platform usually leaves many requests at once, most of them places where a
  document and the source disagree. The board gives each one line. `.espalier\requests.md`
  holds them all in full, each item with its number, its files and its lines, and is the
  file to give to a session working in the platform in place of one repair call per
  request. It is written again whenever the board is, and by `.espalier\espalier requests`.

To have a piece specified and built again: `.espalier\espalier stale <piece>`. Rebuilding
is the normal way to change something.

## The Unity pack

An application set up here is a Unity game, and its pack is `unity`, among the packs you
have or in a folder `packs` beside Espalier's. The first application starts it, from
`<espalier>\unity\pack.md`. Its `pack.md` is filled in from the start: how a game is
divided, laid out, built, tried and looked at. It is yours from then on. Correct it there,
and it holds for every game on this computer. Where the correction should hold for
everyone, make it in `<espalier>\unity\pack.md` as well.

Its platform is four repositories in one folder, named on its `REPOSITORIES` line, with
the folder on its `PLATFORM` line. From a console, in a new application's folder:

```
<espalier>\espalier init                              the repositories are beside Espalier's folder
<espalier>\espalier init --repositories D:\unity     they are in another folder
```

The cataloger reads the repositories into the pack once, when building starts. When one
of them moves to a new commit, only the parts whose files changed are read again.

A model's own Unity Editors have no window. Each call opens one on the small project of
the piece it works on, and it is ended with the call. To watch one, open the same project
in the Unity Hub after the call has ended: `<the application>\code\<system>\<piece>\src\example`.
The game itself is the project in `code\_app\src`.

## A platform that is new to Espalier

This is for an application that is no Unity game. From a console it is `espalier init
--pack <folder> --platform <folder>`, and on the page it is the box for another
platform's folder.

What is known of a platform is kept in its pack. When you set up an application on a
platform that has none, one is started beside the packs you have, or in a folder `packs`
beside Espalier's. It cannot be inside Espalier's folder.

It is filled in first, once you press **Start building**, or with
`.espalier\espalier run --only cataloger`. One call lists the platform's parts, and then
one call reads each part, several at a time. It needs no description, so it can go on
while you write one. On a platform of 43 parts it took 24 minutes. The catalog is made
once: later applications on the same pack start from it. When the platform is under git
and moves to a new commit, the next run reads again only the parts whose files changed.

It also drafts what the pack's `pack.md` lacks: the platform's rule file, its build
command and notes on its guides. Read that draft, correct it, and delete its `DRAFTED BY`
line. Check that the notes say, under "Building on it", how an application on the platform
is written and built: its language, what it targets, how it refers to the platform's
libraries, and how one piece is laid out so that it builds alone. A piece that others use
is laid out as the platform's own libraries are. Only what a person starts is a program.
Look at this where the platform's folder holds many sample programs: a model takes them as
the pattern, and pieces made that way cannot use each other. That is the platform's half
of the choice, and the same for every application on it. What this application is built
with is chosen from it later, and written in `.espalier\outfit.md`.

## Keeping it in git

- **Espalier** is one repository, and stays clean.
- **An application** is one repository. Commit `.espalier\` with the code: a decision
  and the code built on it then share a history. The `.gitignore` that `init` writes
  inside `.espalier\` leaves out each call's scratch, the tools' own logs, and the two
  way-in files, which name a folder on this machine.
- **The work goes on a branch of its own.** Where the application's folder has `main`,
  `master` or the repository's default branch checked out, Espalier makes the branch
  `espalier` and goes on there, before it starts a call. You do nothing for it. It is a
  branch in the same folder, so no file moves. On any other branch it stays where it is.
  - To take the work into `main`: `git switch main`, `git merge espalier`. Go back with
    `git switch espalier`, or leave it: Espalier goes back by itself when it next starts.
    The branch keeps its name, and goes on from `main`. After a squashed merge the work
    goes on in a new one, `espalier-2`, and the old one can be deleted.
    Pause the building first, because switching changes the files that calls are reading.
  - In a new repository with no commit yet there is no `main` to merge into. Once a build
    has been kept, `git branch main` makes one from the work so far.
  - `BRANCH:` in `.espalier\app.md` names the branch. Write `BRANCH: main` there to have
    the work stay on `main`.
- **A pack** goes with its platform, or in a repository of its own.

## Where to start Claude Code

The folder a session starts in decides which `CLAUDE.md`, hooks, MCP servers and
permission rules apply. A folder that is added afterward gives access to its files and
nothing else. So start in the folder whose own rules must hold.

| What you are doing | Start in | Why |
|---|---|---|
| Anything on an application: its state, its code, running Espalier | The application's folder | Its `CLAUDE.md` says how Espalier is used there. Its settings let the session read the platform, the pack and the method |
| Changing the platform | The platform's folder | Its own rules, hooks and MCP servers apply only to a session started there |
| Changing Espalier itself | Espalier's folder | Its `CLAUDE.md` says how |
| A role call the scheduler makes | You do not start it | It starts in its own working folder inside the application, and is given the folders it may read |

Source for the folder rules:
[Configure permissions](https://code.claude.com/docs/en/permissions.md), read on 2026-12-13.
