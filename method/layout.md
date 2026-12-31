# State layout

How each file of an application's state is laid out now, for the roles that read and
write them. Read the part for the file you need, not the whole. What Espalier does with
the state is in `method/orchestration.md`, and how the layout came to be this way is in
`archive/layout-changes.md`.

An application's state is plain files in its own folder, under `.espalier/`, beside its
code. A role keeps nothing in its conversation. It reads these files and never writes
here itself: it leaves its files where it works, and Espalier moves them into place.

Three rules hold everywhere:

1. **One thing per file, one folder per id.** A file is text: labeled lines at the top,
   free text below. Ids are `P` for points, `F` for flags, `R` for requests, `E` for
   evidence and `I` for issues. A piece is named by its path. A role writes a new id as
   `NEW-1`, `NEW-2`, and Espalier gives it its number.
2. **A recorded decision is never overwritten.** A new answer is appended and the older
   one is marked superseded.
3. **A spec names what it uses and which answers it rests on.** Those lines are the only
   record of what depends on what. When a named thing changes, every file that names it is
   stale.

A line marked "kept by Espalier" is never written by a role.

## A pack

A folder outside Espalier, named by the `PACK` line of each application that uses
it. It can live in the platform's own repository or in one of its own.

| File | Holds |
|---|---|
| `pack.md` | Labeled lines: `PACK`, `PLATFORM` (the library's folder), `REPOSITORIES` (only where the platform is several repositories: the folders inside the platform's folder that are the platform, such as `EventsPublisher, UnityJuice`), `MAINTAINER`, `RULES` (the library's own file on how to work in it), `BUILD`, `BUILD OUTPUT` (the folders a build writes inside a piece's folder, such as `bin, obj`, or `NONE`; without it no `src` folder is kept). Then notes: anything else a role should know. Under "Building on it" they say how an application on the platform is written and built: its language, what it targets, how it refers to the platform, and how a piece is laid out, one that other pieces use and one that a person starts. The builder and the comparer are given the file |
| `parts.md` | The platform's parts, one block each, and what was left out |
| `purpose-index.md` | Each capability as a purpose in plain words, then the member and where it is documented. One `## <part>` section per part |
| `vocabulary.md` | The library's word for a thing and what it means, our word for it where an application has one, and words that collide. One `## <part>` section per part |

`parts.md`:

```
PARTS AT: <commit>                       kept by Espalier
LEFT OUT: <folders and files that hold nothing an application would call>

PART: <name, one word>
KIND: library | examples
FILES: <its folders and files, relative to the platform's folder>
FOR: <what an application would use it for>
READ AT: <commit>                        kept by Espalier
```

- The cataloger lists the parts, then reads each one and writes its section of the
  purpose index and the vocabulary. A survey adds lines to a section.
- A `library` part is code an application calls, so every member it offers is opened and
  listed. An `examples` part is samples: each is listed once, for what it shows and
  which library members it calls, and none of its own types is listed as something to
  call. Its heading in the purpose index says so. A part with no KIND line is a library.
- A name in FILES or LEFT OUT that is not a folder or file of the platform is dropped
  when the list is taken in, and the call's result says which.
- No role writes a file of the pack. A role hands in one section, or the lines it adds,
  and Espalier puts them in place. A line that is there changes only when the cataloger
  reads that part again.
- READ AT and PARTS AT are commits of the platform. When it is at a new commit, a part is
  read again only if one of its FILES changed. Work that is not committed is not seen.
- Where `pack.md` has a `REPOSITORIES` line, a file of the platform is still named from
  the platform's folder, so its path begins with its repository:
  `EventsPublisher/Runtime/EventsFor.cs`. A commit of the platform is then the commits
  of the repositories, in the order they are named, joined by `+`. Nothing else in the
  platform's folder is the platform.
- `pack.md` belongs to the maintainer. The cataloger fills in RULES, BUILD, BUILD OUTPUT
  and the notes where they are blank, and nothing else. A `DRAFTED BY` line on it says
  that nobody has read the draft yet.

## An application: .espalier/

```
app.md          which pack it is built on, and where its code goes
description.md  what the owner wants, in the owner's words, with what they have said since
frame.md        what is being built and why
frame-stale.md  only while the frame waits to be written again: why it must be
outfit.md       what the application is built with: language, tools, libraries
outfit-stale.md only while the outfit waits to be written again: why it must be
architecture.md the layers, the systems in each, and what each system offers the others
architecture-stale.md only while the architecture waits to be written again: why it must be
architecture.html written by Espalier from architecture.md, for a person: in short, with a diagram of each shape
oversee.md      only while the questions wait to be looked over together: who asked
roles.md        who holds each seat for this application, what still reaches a person, and when new builds are made
start.md        only where a person gave them: how the application is built, started and checked, in place of what its builder said
owner.md        written by the owner, where they want: who they are, how they decide, and other applications whose answers count
rubric.md       where there is one: how the owner wants it to look and feel, as a few named qualities
design.md       where there is one: what has to look the same on every screen, written by a model in the designer seat or by the owner
designs/        only where the designer seat holds several models: one design from each, as <model>.md, to choose from
pictures/       only where a person put some there: pictures of their own, for a document to show
survey.md       what the platform already provides for each need
tree/           the spec tree
points/         open points, briefs, and answers with their history
flags/          guesses made instead of waiting
issues/         what was found wrong with what was built, weighed, and what is done with each
requests/       change requests to the platform
requests.md     generated: every open request in full, to hand to whoever changes the platform
evidence/       comparisons, round trips and runs
calls/          the record of every role call: task, reply, logs, result. Its working folder is there only while it runs
ledger.md       one line per role call and per owner action
board.md        generated: what is waiting on whom
run.md          while a persistent run goes: what it is doing, and what it waits on
run.log         what persistent runs printed, each line with its time
tries.md        only where everything that gave up was to be tried again: from when tries are counted
espalier.cmd     the application's way in to Espalier on this machine
espalier.sh      the same, for a Bash shell
.gitignore      keeps each call's scratch, the tools' logs and the two files above out of git
.stop           only while a run has been asked to stop and has not ended yet
.pause          only while a persistent run is paused until a time
.build          only while a person has asked for a new build of the whole application
```

Everything else here is meant to be committed with the code, so a decision and the
code built on it are in the same history.

### app.md

```
APP: graphapp
PACK: ../packs/pcgtools
CODE: code
BRANCH: espalier
```

PACK and CODE are folders. A path that is not absolute starts at the application's folder.
BRANCH is the branch the work is on. Each piece has a folder under CODE:

- `code/render/layout/v1` holds a version while it is built and compared with others, and
  `code/render/layout/alt-2-v1` one of a different spec for the piece.
- `code/render/layout/src` holds the code of the version that is chosen, put there by
  Espalier. A piece refers to the pieces it uses in their `src` folders, and a piece that
  is built again is changed in its own `src` folder.
- `code/_app/src` is the application's own.
- `code/README.md` and `code/ARCHITECTURE.md` describe the build that was kept last, for a
  programmer who did not build it. The documenter writes them, and Espalier puts them
  there. No other role writes them.

### description.md

What the owner wants, in their own words. Lines that start with `>` are ignored. What
the owner says later about the whole application, or about how the questions are going,
is added under it word for word, and nothing in the file is ever edited:

```
Said later by roger about the whole application (2026-12-14, in answer to P0032):
What I want is to expand a designer graph to a larger level ...
```

A later statement outweighs an earlier one, and every answer given before it. The frame is
then written again from the description.

### frame.md

Purpose, who uses it, inputs, outputs, and what is out of scope, as numbered
statements, in about 600 words. It says what the application is for and what its
main parts are. A detail lives in its point and not in the frame. Each statement is one
of these:

```
1. STATED: "<the owner's words>"
2. PROPOSED (P0003): <the framer's statement>      with its least obvious consequence
3. ANSWERED (P0003): <the rule in force>           once the owner has answered that point
4. AIM, ANSWERED (P0007): <a degree to strive for> or AIM, STATED
5. LEFT OPEN (P0009): <a degree nobody has asked for yet>
```

A statement is a promise unless it is marked `AIM` or `LEFT OPEN`. A degree is how
fast, how large or how many. A degree the owner gave is an aim, written as softly as
they said it, and is a promise only where their own words make it a limit. A degree
nobody gave is left open: nothing is built for it and nothing is measured against it.
No role sets one. The examiner measures an aim and names no fault for it, and writes
down what it saw where a degree is left open.

A PROPOSED statement the owner could want otherwise names the point that asks them. It
is built on until they answer. When the rule changes on a point raised on the frame, the
framer writes the frame again, and until it has, `frame-stale.md` lists those points.
It also holds, as a line that starts `OWNER SAID:`, anything the owner has said about
the whole application since the frame was written.

### outfit.md

What the application is built with: its language and what it runs on, what each target the
architecture names is written with, how it is built and run, how a version is shown to
work, and each library that comes from outside the platform, with the need it meets. One
line per choice, each naming the point it rests on:

```
OUTFIT: <application>
AFTER SURVEY: yes                        kept by Espalier, once it was written with the survey in hand

- Language: <the choice>. <why> (P0012)
- From outside the platform: <a library, the need it meets, what was checked>, or nothing
- Left open: <what a piece may choose, or be built both ways>, or nothing
```

It starts from what the pack says an application on the platform is built with, and is
written once the architecture says how the application is delivered. Every choice in it is
a point for the `tech-lead` seat. Where it and the pack differ, it is the one a builder
follows.

### architecture.md

```
ARCHITECTURE: <application>

## In short
<150 words or fewer, in plain language, for a person who reads nothing else>

## Flows
EXTERNAL: <name> : <who or what it is, outside the application>
STORE: <name> : <what is kept>
FLOW: <from> -> <to> : <what passes, in two or three words>

## Parts                                        only where more than one part runs separately
PART: <name> : <what it is, and where it runs>  each target is one, and so is what they share that runs on its own
LAYER: <name> : <what belongs in it>            a part's layers under its PART line, lowest first

## Layers                                       where the application is one program
LAYER: <name> : <what belongs in it>            lowest first

## Systems
SYSTEM: <name> : LAYER <layer> : <what it is for>
USES: <the systems it uses, or nothing>
MODEL: <the types it works on, and whose each is: the platform's or the application's own>
NAMESPACE: <its root namespace, or what the language has in its place>
OFFERS:
<in words, with no code: what another system can ask of it, what it gets back, what is promised and refused>
FORMS: <point> : (a) <one line> (b) <one line>   only where the interface is given in more than one form

## Traces
<walk-through number>: <the parts it passes through, in order>

## Words
<word> : <the one thing it names>

## Other shapes
SHAPE: <name> : <how it differs from the one proposed>
<a line or two: what it is better at, and worse>
LAYER, SYSTEM and FLOW lines of its own, with no interfaces

## Options kept open                            only where a point holds `IF NOT MET` lines
- <point id>, option <number>: open | ruled out by <what in this shape>
```

Espalier draws `architecture.html` from the PART, LAYER, SYSTEM, USES, EXTERNAL, STORE and
FLOW lines, for the shape proposed and for each other shape. A flow at the top level names
the application itself, or one of its parts. The page draws the same lines where it shows
`architecture.md`: the systems under their layers, and which uses which.

### A picture in a document

A line `![what it shows](pictures/board.png)` in any document of the state names a picture.
The place is given from the state folder, and the page draws the picture there wherever it
shows the document. Only a picture kept in the state is drawn: one a person put in
`pictures/`, or one a trial left in `evidence/`. A role that is given the document opens the
file at that place to see it.

The outfit and the breakdown both work inside it: the outfit takes the targets from it,
and the systems of the first level are the ones it names. The point on which targets the
application is delivered to is the owner's, and its other points, the choice between
shapes among them, are for the `tech-lead` seat. An interface in it is what the first
versions are built to, and is not final. One given in more than one form is a point, and
the system is built once for each form and compared.

### rubric.md

How the owner wants the application to look and feel, as a few named qualities, one on
a line:

```
<quality>: <what is wanted> | <what is not>
```

A quality is something to build toward. It is no promise: no role names a fault for
one, and only the owner says whether it is met. The owner writes the file on Espalier's
page. Where there is none, the framer drafts one, and it then begins with a `DRAFTED BY`
line until the owner saves it. A role that builds or tries something a person sees is
given it.

### design.md

What has to look the same on every screen, in at most 80 lines of everyday words, under
headings that each begin `## `: Sizes, Type, Color, Space and shape, Parts, Each screen,
Movement, Left open. Every size and color is a value. A line that rests on the owner's
words ends with `(the owner's)`. What need not be the same everywhere is named under Left
open, so that the versions of a piece may differ in it.

It is something to build to. It is no promise: no role names a fault from it. A model
writes it only where `roles.md` has a `designer:` line that names it, and the file then
begins with a `WRITTEN BY` line until the owner saves it on Espalier's page. From then on
it is the owner's and no model writes over it. Where the designer found that nothing is
shown on a screen, the file holds a `NOTHING TO DESIGN` line with the reason, and no
design. A role that builds or tries something a person sees is given it.

Where the `designer:` line names several models, each writes a design, and they are kept
as `designs/<model>.md`, each with its `WRITTEN BY` line. There is no `design.md` while
they are compared: the design of the model named first is the one to go by, and the
versions of one piece are built to the designs in turn. One is chosen from what was built,
by the owner on the page or by a model in the looks seat that wrote none of them. It is
then copied to `design.md`, with a second line that says who chose it:

```
CHOSEN BY: <who>, <date>, from <number> designs : <why, where a model chose>
```

The files in `designs/` stay as they were. A design there belongs to a model in the seat:
where `roles.md` no longer names its model on the `designer:` line, Espalier moves the file
to `designs/left/`, where it is not compared, built to or chosen.

### survey.md

Per need: EXISTS, PARTIAL or MISSING; the member; the types it takes; its limits. It is
written after the frame and before the architecture.

### tree/

The spec tree. Its root is the application. The first level is systems. Below a system
are pieces, as many levels deep as the work needs. Depth has no limit: a branch ends
where the stop rule below is met. Every node is a folder holding `spec.md`.

```
tree/spec.md                             the application: it uses each system
tree/<system>/spec.md
tree/<system>/<piece>/spec.md
tree/<system>/<piece>/binding.md         the binder's result for each named use
tree/<system>/<piece>/verdicts.md        what the owner said when they looked at its versions
tree/<system>/<piece>/alt-2/spec.md      a different mini-spec for the same piece
tree/<system>/<piece>/versions/v1/version.md
tree/<system>/<piece>/versions/v1/surface.md      what the version has to be called, as its builder listed it
```

`spec.md`:

```
PIECE: <system>/<piece>
STATE: draft | bound | building | compared | chosen | stale
PURPOSE: <one sentence: why the application needs this>
LAYER: <the layer the architecture puts it in>      on a system's spec
OFFERS: <what other pieces may rely on, in words>
USES: piece <path> : <what it relies on from that piece>
GATHERS: piece <path> : <what it takes>      in place of USES, where that piece's code is copied into what this one puts out
USES: platform <member> : <for what>
USES: outside <library> : <for what>     only a library that outfit.md names
RESTS ON: <point id> : <the rule it relies on>
LEAVES OPEN: <what versions are free to differ in>
SETS: <number> versions : <why>
CHOSEN: <version path>                   kept by Espalier
CHOSEN BY: <who>, <date>                 kept by Espalier, only where the owner chose it by hand, or the stand-in or the looks seat for them
ASKED: <time>                            kept by Espalier: when its comparisons ran out and it began to wait for a person
PUT TO OWNER: <why>                      the stand-in left it to the owner
STAND-IN SAID: <choose <version>, or build again> | <why> | <from> | <sure> | <who>, <date>
STAND-IN HAD SAID: <the same>            once the owner has chosen themselves
BUILD AGAIN: <what to do differently>    from the stand-in, for the next builder, until a version is chosen
IN SRC: <version path>                   kept by Espalier: the version whose code is in the piece's src folder
COMPARE AGAIN: <why>                     kept by Espalier: the spec was written again since, so the next build compares several versions
EVIDENCE: <evidence id>                  kept by Espalier
STALE BECAUSE: <what changed>            kept by Espalier, while the spec is stale; reasons that came one after another are set apart by "; "
STATE BEFORE: <its state before that>    kept by Espalier, while the spec is stale
REVISED: <times it was written again>    kept by Espalier
STALE FOR: <piece> : <times>             kept by Espalier, one line per piece it uses: how often that piece's changed offer has sent it back
WRITTEN IN: <call folder>                kept by Espalier: the call whose reply last wrote the spec
BOUND AT: <the platform's commit>        kept by Espalier, from the binder's call
FAULTS: <evidence id>                    kept by Espalier: what a comparer or the examiner found wrong in the versions set aside
QUESTIONED: <version> : <by which version> : <what>   kept by Espalier: a fault a builder reported in the chosen version, until the comparer has looked
STOOD: <version>                         kept by Espalier: a chosen version the comparer looked at after such a report, and sent forward again
EXAMINED: <version> <evidence id> faults <count>   kept by Espalier, on the application's spec: the assembled version the examiner tried
TRIED: <version> <evidence id> faults <count>      kept by Espalier, on a system's spec: the version of it the examiner tried on its own
REVIEWED: <version> <call> reports <count>         kept by Espalier, on a system's spec: the version whose code a model in the reviewer seat read. It goes when the spec is written again
WAITING CHANGE: <what its versions are set aside for> | <why it is read again>   kept by Espalier, one line per change that waits on a built and chosen piece
PLATFORM CHANGED: <files>                kept by Espalier, while the piece waits to be bound again
PLAN:
| step | call |
|---|---|
```

STATE, CHOSEN and EVIDENCE are kept by Espalier. A role leaves them out.

- A piece stops splitting when its PLAN is a short table of platform calls, or of calls
  to a library that `outfit.md` names. That is a leaf, and a leaf is a mini-spec.
- The binder checks the `USES: platform` lines. A `USES: outside` line is not checked
  against anything: the builder finds out whether the library does what the line says.
- A parent's `USES: piece` lines name its children, so assembling is the parent's job.
- A `GATHERS: piece` line counts as a `USES: piece` line for the order of building and for
  the code a builder is given. It differs when the named piece changes: this one is not
  given an issue or specified again, and is built again when the application is published.
- `binding.md` has one entry per `USES: platform` line: bound as written, rebound to
  another member, reshaped, asked (a point id), adapter (a piece path), or requested (a
  request id). It records what was tried, in that order. Each entry names the file of
  the platform it was checked against, by its path from the platform's root, with the
  line. Those paths are how a later change to the platform finds the binding.

`version.md`:

```
VERSION: <system>/<piece>/v1
BUILT BY: <model>
CODE: <where this version's code is: a repository and branch, or a folder>
USED: <platform members it called>
NOT USED: <members the spec names that it did not call, and why>
ASSUMES: <point id>=<answer taken>      one line per guess or per answer built
FLAGS: <flag ids>
RAN: <what was built and run, and the result>      or NOT RUN : <what stopped the builder>
CALLERS SEE: <what a piece that uses it sees differently from the version it replaces>      or NOTHING, with or without why, or not said
REFERS TO: src                          kept by Espalier: its code refers to the src folders of the pieces it uses. Without it, to numbered versions
MADE OF: <version path>                 kept by Espalier, on the application and on a piece that gathers others: one line per piece whose code went into it, with the version
COMMIT: <commit>                        kept by Espalier, on the application: the git commit made when this build was kept
DOCUMENTED: <time> : <call> : <the documents written> : not checked: <what>     kept by Espalier, on a kept build: the documenter wrote its documents. The last part only where the role said what it could not check
DOCUMENTS COMMIT: <commit>              kept by Espalier, on a kept build: the git commit its documents are in
TO BUILD: <command>                     on the application, from its builder: how a person builds it, in the folder of its code
TO START: <command>                     the same, to start it
TO TEST: <command>                      the same, to run its checks
OPENS: <address>                        the same: where it is used in a browser, on this machine
OWNER TRIED: <frame statement> | works or does not | <time> by <who>     kept by Espalier: how a walk-through went when a person tried it, one line for each person who did. One that does not work names its issue
SUPERSEDED: <why>                       once its spec has been written again, or a fault was found in it
WAS CHOSEN: yes                         kept by Espalier: it was the chosen version when it was set aside
BUILT AT: <time>                        kept by Espalier: when the version was built. Where it is missing, the time of this file stands in
KEPT: <time> : <why>                    kept by Espalier, on an assembled version: it was examined and nothing was left to fix
ACCEPTED: <time> : by <who> : <words>   on an assembled version the owner accepted
NEW BUILD ASKED: <time> : by <who>      on a kept build: when a new build was last asked for after it
DESIGNER SAW: <time> : <call> : <the issues it reported, or "nothing reported">     kept by Espalier, on an assembled version a model in the designer seat looked at
ON SCREEN: <what it draws for a person to see, or NOTHING>     as its builder said, where the builder was given a design
BUILT TO: <model>                       kept by Espalier, on a version that draws something: whose design its builder was given
REVIEWED: <version> <call> reports <count>     kept by Espalier, on an assembled version whose code a model in the reviewer seat read as a whole
MEASURED: <frame statement> | met, missed or measured in part | <what was measured> | <evidence id>     kept by Espalier, on a version that was tried: one line per aim
SAW: <frame statement> | <what was seen> | <evidence id>                             the same, where a degree is left open
```

Beside a version's record, `surface.md` is what the version has to be called, as its
builder listed it: one line for each type another piece may use, and under it one line
for each member, with its name, what it takes and what it gives back as the code writes
them. A builder that is given text and opens no files gets this in place of the code of
a piece it uses. A version built before this was kept has none, and then the code is
given.

A version's record is never deleted. When its spec changes it is marked superseded, and new
versions take the next numbers. A piece that is built again is mended: its builder starts
from the version it replaces and changes what the reason touches.

`verdicts.md`, beside a piece's spec, is append-only and written by Espalier. It holds
what the owner said after looking at the pictures and recordings of the piece's versions:

```
VERDICT 1
BY: Roger    ON: 2026-12-24 15:10          or looks (<model>), where a model holds the looks seat
CHOSE: stage/effects/v2                  the version chosen when they had said it, or NONE
BUILD AGAIN: yes                         only where they had the piece built again
SAW: E0121                               the evidence whose pictures they were shown
CALL: <call folder>                      on a model's verdict: the call that gave it
SURE: high | medium | low                on a model's verdict
AS TYPED: <their words>
```

The piece's next builder is given every verdict. Nothing waits for one. A model gives one
only where `roles.md` has a `looks:` line that names it. The owner's own stands above it.

### points/

A point is anything open that someone must settle. One folder per point.

`points/P0012/point.md`:

```
POINT: P0012
RAISED BY: <role> on <piece path>
ABOUT: <one sentence>
FOR: owner | <seat name>
INTERRUPT: yes | no
PROPOSED: <what the role that raised it builds on until it is answered>      where it has one
IF NOT MET: <an option>                       on a point about a degree, one line each: what to do, or what could be tried, when the degree cannot be met
LEVEL: shape | detail                         from the role that raised it
KIND: <writer> defect | settled | choice      one line per question writer
ROUTE: settle | ask | decided                 kept by Espalier
RULE NOW: <the rule being built on>           kept by Espalier
TOUCHES: <point ids>                          on a question the collision check raised
FOUND BY: <model>, <model>                    the same: each model that reported it
READS BACK: <what>                            on a point that reads back what the owner said, or what the overseer did
REPLACES: <point ids>                         on a wider question the overseer asked in place of these
DECIDED: <why> (<model>, <date>)              on a point the overseer decided
DROPPED: <why> (<date>)                       on a dropped point
SET ASIDE: <date>                             on a dropped point that was set aside at a change of course
ASKED: <time>                                 kept by Espalier: when it began to wait for a person
PUT TO OWNER: <why>                           on a point the stand-in or the designer answered that goes to the person all the same
DESIGNER LEFT IT: <why>                       kept by Espalier: no model in the designer seat could answer it
LOOKED OVER: <rule> <time>                    on a decided detail the stand-in has looked over, with a name for the rule it saw
STATE: open | answered | dropped | closed
```

- A point is of `shape` when its answer changes what the application is for, who uses
  it, what goes in or comes out, or what its main parts are. Only those are put to a
  person. Everything else is a `detail`. A detail that carries a proposal is not asked:
  its route is `decided`, the proposal is built on, and the point is listed for its
  owner, who overturns it by answering it. A point with no LEVEL line is asked.
- The `IF NOT MET` lines are options that are kept. None is chosen when the point is
  written, and nothing is built for them. When an aim is measured and missed, what is
  tried next is one of them, and not the same degree again.
- A point is `dropped` when its question no longer arises. Nothing is built on it, and
  every spec that rested on it is read again.
- A dropped point with a `SET ASIDE` line was answered or asked before the owner changed
  course, and the new frame does not rest on it. It keeps its answers and is no rule. The
  same question, if it comes up again, is settled at that answer and not asked twice.
- A point that `READS BACK` something asks the owner whether they were understood. It
  states no rule of the application.
- `INTERRUPT: yes` only when a system's OFFERS must change and another system uses it.
- ROUTE `settle`: the question writers agree that it is a defect or already settled, and a
  model that wrote neither brief checks their rule. `ask`: it goes to its seat as a
  question. `decided`: it is built on as proposed and listed.
- RULE NOW is what pieces are built on. Until there is an answer it is what the point's
  PROPOSED line says, or the first writer's rule where the point has no such line. Then
  it is the answer as read back.
- Below the labeled lines is the text of the role that raised the point. For a point on
  the frame it is the question for the owner, with lettered choices, and the board shows
  it before any brief is written.

`points/P0012/brief-<writer>.md`: that writer's brief, as the role wrote it.

`points/P0012/answers.md` is append-only. Example, from the pilot:

```
ANSWER 1
BY: Roger    ON: 2026-12-12
AS TYPED: throw
RULE AS READ: A source that is not a node of the graph throws.
PUSHBACK: none recorded
STATUS: superseded by 2

ANSWER 2
BY: Roger    ON: 2026-12-12
AS TYPED: Ok, skip
RULE AS READ: A source outside the id range throws. A source that Restrict removed is skipped.
WHY IT CHANGED: nine real inputs failed after the build.
STATUS: superseded by 3

ANSWER 3
BY: Roger    ON: 2026-12-13
AS TYPED: R5 should throw
RULE AS READ: A source that is not a node throws, removed or out of range. Callers that pass one are corrected.
WHY IT CHANGED: answer 2 argued from keeping old results.
PUSHBACK: opus NOTICE | changes: ...          one line per model
STATUS: current
```

STATUS runs: `new` (just typed), then `read back` (restated, pushed back on, and being
built on) or `sent back`, then `current` once confirmed. A PUSHBACK line holds one
model's verdict and what came with it:

```
PUSHBACK: codex CLARIFY | changes: ... | follow-up: Which grey? | choices: (a) The floor's grey. (b) A lighter grey.
PUSHBACK: codex OBJECT | objects to: read-back | changes: ...
```

An objection to the read-back is between the models: the answer writer writes it again,
once, and the answer is marked `REREAD: yes`, with the first verdict kept as an `EARLIER
PUSHBACK` line. An objection to the answer itself sends it back to the person, once. What a
model still doubts after that is listed beside the rule, and the rule is built on.
`BEYOND:` holds what the answer said about more than its point.

The person replies to what was asked, or to what a read-back added, without giving the
answer again. A reply makes a new answer. Its AS TYPED is carried over word for word,
and under it is one line for each reply, the earlier ones included, so that every
answer can be read by itself:

```
REPLY: codex asked: Which grey, for example the grey of the floor? | (a) The floor's grey.
REPLY: the read-back added: (1) Doors are grey too. (2) ... | Strike (1).
REPLY: in their own words | Corners are drawn once.
```

An answer the stand-in gave says so on its BY line, `BY: stand-in (claude-opus)`, and
carries `FROM:` (where it came from: a point in the owner's record, the description, a
tenet, or its own judgment), `SURE:` (high, medium or low) and `WHY:`. A `PUT TO OWNER` line
on its point says that the owner is asked as well. The owner's own answer replaces it.

An answer a model in the designer seat gave, to a point `FOR: designer` that no person
holds the seat for, says so the same way, `BY: designer (claude-opus)`, with the same
lines. Its `FROM:` is the owner's words, the design, a quality of the rubric, or its own
judgment.

An answer with `DEFERS: yes` left the
choice open: what was proposed stands, it is `current` at once, and nobody pushes back
on it. A rule taken from the briefs is `proposed`, then `current`. An older answer is
`superseded by <n>`.

`points/collisions/<batch>-<model>.md`: one collision model's reply over all the rules
in force. Each collision it finds becomes a point of its own, raised by `collision`,
with the question, one concrete case, lettered choices, its level, and the choice its
finder would build on, which becomes the point's PROPOSED line. A collision that is a
detail is decided at that choice and not asked. Its TOUCHES line names the points
whose answers collide. Those answers stay in force, and when the point is answered
every spec that rests on any of them is written again. `covered.txt` lists the
answers a collision check has already read.

### flags/

A flag is a guess a builder made instead of waiting.

```
FLAG: F0031
BY: <version path>                       or Espalier, for a spec it left as it was
ON: <piece>                              only on one by Espalier: the piece it left as it was
ASSUMED: <what was assumed>
POINT: <the point opened for it>
LOOKED OVER: <time>                      the stand-in looked at it and left it
STAND-IN SAID: overturned: <what it should be> | <why> | <from> | <sure> | <who>, <date>
STATE: held | confirmed | overturned | superseded
```

Held flags are shown to the owner with the assembled application. One the stand-in
overturned can still be confirmed by the owner.

### issues/

An issue is something found wrong with what was built. Every fault the examiner names
becomes one, and so does what the owner writes down with `espalier issue`. Nothing is
built again from an issue until triage has weighed it. What someone who is not an owner
writes down on the page is kept here as a report, and no role is given it until an owner
takes it up.

```
ISSUE: I0007
ABOUT: <what is wrong, in one sentence>
FOUND BY: examiner on <piece>            or reviewer on <piece>, from reading the code, or owner (<who>, <date>), or Espalier, when <version path> was chosen. From someone who is not an owner: <their seat> or guest (<who>, <date>)
NAMED: <what its finder named: a piece, BETWEEN two pieces, or UNKNOWN>
ON: <pieces>                             the pieces whose code or spec must change: its finder's at first, then triage's
SEEN ON: <version>                       the version that was tried
EVIDENCE: <evidence id>
STATE: reported | found | fix | later | asked | gone | merged | dropped
WEIGHT: blocking | serious | minor | nice to have      from triage, or from the owner
OWNER WEIGHS: <weight>                   only where the owner gave the weight. It stands
TO FIX: <what to change>                 from triage
BECAUSE: <why this weight, or why it waits>
RANK: <its place among those kept for later>           from triage's LATER ORDER line
ROUNDS: <times it was sent to be fixed>
CHECKED: <version> <evidence id> still so | gone       what the next trial said of it
ALSO SEEN: <version> <evidence id> : <words> (<issue>) one line per finding merged into it
MERGED INTO: <issue>                     on one that an open issue already covered
NEW RULE: <point id> : <wording>         where triage says the rule is wrong and the rule is the owner's
AIM: <frame statement>                   where it is an aim that was missed, and not a broken promise
OPTION: <which kept option>              on such an issue: the option triage takes, or would take where the aim is the owner's
WAITS ON: <request>                      from triage: the open request to the platform whose change must come first
WAITED ON: <request> declined            kept by Espalier, on one whose request was declined
OWNER SAID: <words> (<who>, <date>)
OWNER DECIDED: fix | later | drop | weigh (<who>, <date>)
TAKEN UP: <who>, <date>                  the owner who took up what someone else reported
OWNER WANTS: fixed now                   until triage has said where the change goes
STAND-IN SAID: <fix, later, drop or rule <point>> | <why> | <from> | <sure> | <who>, <date>
STAND-IN HAD SAID: <the same>            once the owner has decided it themselves
ASKED: <time>                            kept by Espalier: when it began to wait for a person
PUT TO OWNER: <why>                      the stand-in left it to the owner
```

- `reported`: someone who is not an owner wrote it down, or a model in the designer seat
  did, as `FOUND BY: designer (<model>, <date>)`. Nothing waits on it, it keeps no
  build from being kept, and no role is given it or decides it. An owner takes it up, and
  it is then `found`, `fix` or `later` and counts as the owner's own. Or an owner drops it.
- `found`: not weighed yet.
- `fix`: blocking or serious, with a piece and a fix, or taken up from those kept for
  later. A piece with no parts is mended by its builder, who is given every issue being
  fixed in it together. A piece with parts has its spec read again with the issue in hand.
- `later`: minor or nice to have. Nothing is built on it, and no builder is shown it, until
  the work in hand is done.
- `asked`: it waits for the owner. It is blocking or serious and no good fix is known, or it
  names no piece, or it was sent to be fixed twice and is still so.
- `gone`: it was sent to be fixed, and the next trial that covered it did not say it was
  still so. Or a trial said that one kept for later is gone.
- `merged`: an open issue already covered it. `dropped`: it was no issue, the rule was
  changed instead, or the owner dropped it.
- One with an `AIM` line is an aim that was missed, one for each aim however often it is
  measured. It never keeps a build from being kept.
- One with a `WAITS ON` line is not taken up until its request is merged.

### requests/

A change request to the platform.

```
REQUEST: R0004
KIND: defect | missing | documents
WHAT: <the change, in one or two sentences>
WHERE: <file and member>
WHY: <which piece needs it, and for what>
TRIED FIRST: <the rebind and reshape that did not work>
BREAKS: <existing callers or results that change>
WAITING: <the pieces that wait on it, each by its path, such as label/apply; or NONE>
STATE: open | sent | merged | declined
RAISED BY: <role> on <its target>
PLATFORM AT: <the commit the platform was at when its files and lines were read>
MAINTAINER SAID: <their words> (<who>, <date>)      one line each time; repair is given them
PLATFORM CHANGED: <files it names that changed>     kept by Espalier, while the request waits to be looked at again
CHECKED AT: <the commit it was last looked at, or left standing at>     kept by Espalier
MET IN PART: <count> of <count> at <commit>         kept by Espalier: items the platform now meets were taken off it
MET AT: <commit>                                    kept by Espalier, with MET BECAUSE, on a request the platform now meets in full
```

A piece on the WAITING line is not built until the request is merged or declined. It is
named by its path below `tree/`; `tree/label/apply` is read as `label/apply`. Below the
labeled lines a request holds a list, one item for each thing asked. Each item names every
file by its full path from the platform's folder, with the line and the member, every
time: an item is read on its own by someone who has not seen the rest. No path is
shortened, and no letter stands in for a folder.

A defect always becomes a request. It is never worked around in the application.

Reading an examples part can leave two more requests: one of KIND missing, for logic an
application would need that only a sample holds, and one of KIND defect, for what a
sample builds again although a library provides it. Neither holds a piece.

A request of KIND documents lists the places where a document and the source disagree,
one line each, with which of the two is believed wrong. Guides written for agents count
as documents. The cataloger writes one such request per part and the surveyor one per
survey. It holds no piece, so its WAITING line is NONE. Where repair finds that the
source is what is wrong, it leaves the source alone and adds a `SOURCE WRONG` line.

### evidence/

One folder per comparison, round trip or run. `evidence.md` says what was run, on which
versions and inputs, and lists the differences sorted three ways: a bug, a measured
trade-off, or a point for someone to settle. Raw output sits beside it. Specs and
points cite evidence by id. Beside the evidence of a trial, Espalier keeps
`tried-with.txt`: the platform's commit, the sentences of the frame, and the version of
each piece the trial could reach.

A recording shows something that moves, which no single picture does. It is a folder in
the evidence whose name ends in `.frames`. It holds pictures of one size, taken at even
steps and numbered in order (`0001.png`), and a file `frames.md`:

```
SHOWS: <what is seen, in one sentence>
EVERY: <milliseconds from one picture to the next>
```

Keep it to what moves and a moment on each side: 60 pictures at most, none wider than
640 pixels. Espalier's page plays it, and a person judges from it. One file of moving
pictures (`.webp`, `.gif`, `.webm` or `.mp4`, 8 MB at most) is played too, where a tool
that is already on the machine writes one. Install nothing for it.

A picture or a recording of one version of a piece ends its name in that version:
`board-v1.png`, `burst-v2.frames`. Espalier's page then puts the versions side by side,
one row for each thing shown, and the owner gives a verdict from them.

### calls/

One folder per role call, numbered in order: `0007-builder-tree-render-layout-codex/`. It
holds `call.md` (role, target, model, result, seconds, and for a cataloger the platform
commit it began at), the role text and the task given, the reply, the files the role left,
the tool's own log, and the role's working folder unless it worked in the code folder. A
call on a piece also holds `spec-given.txt`: which writing of the spec it was given, and
why the spec was stale then. `REFUSED` in `call.md` says how many edits the tool did not
allow, and why. Calls run side by side, so a reply made from a writing that another call
has since replaced is set aside.
