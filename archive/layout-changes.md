# How the state layout has changed

The layout itself is `method/layout.md`. Every role call opens that file, so it says only
how things are laid out now. This file keeps the record: each change to the layout, in
order, with what was seen in a run that led to it. Add to this file, not to that one, when
the layout changes.

The layout is at version 4, 2026-12-14. It has changed four times: to fit the
orchestration, to move each application's state out of Espalier and into the
application, to have the platform cataloged part by part, and to let the owner change
course.

## What the layout started from

1. Labeled lines in markdown, not JSON or YAML. The tested roles already write this
   form, and the local models produced it reliably.
2. An application keeps its state and its code together, in its own folder. Espalier
   is a separate folder that holds the method and the program. It is cloned
   once, any number of applications point at it, and no run writes to it.
3. Ids are `P` for points, `F` for flags, `R` for requests, `E` for evidence and `I` for
   issues. Pieces
   are named by path. A role writes a new one as `NEW-1`, `NEW-2`, and Espalier gives it
   its id. A flag and a point that were given the same number are two things, and each
   gets an id of its own kind.
4. STATE is stored in each spec and point, not worked out from other files.
5. `board.md` is generated.
6. The tree has no depth limit. A branch ends at the stop rule: a plan that is a short
   table of platform calls.
7. Owner actions are logged in the ledger.

## Changed from version 0

8. `app.md` and `description.md` are new. `app.md` is where an application says where
   its code goes.
9. The application has a spec of its own at the root of the tree, so assembling the
   systems is a build like any other.
10. Roles read the state and do not write into it. They leave their files where they
    work, and Espalier moves them into place, sets every STATE, and gives
    every id.
11. `roles.md` has a fixed form, with seats for audiences, a `builder small` seat, and a
    `hold` line.
12. A point carries its route and the rule in force. An answer carries a status.
13. Every role call leaves a folder under `calls/`.
14. `machine.md`, `run/` and `project/` are new at the top level.

## Changed from version 1

15. State moved out of Espalier and into each application, under `.espalier/`.
    Version 1 kept every application's state in `apps/` inside Espalier, so a run
    left Espalier changed.
16. Packs moved out of Espalier too, because the surveyor writes to them.
17. A command no longer names the application. It is the folder the command is run in.

## Changed from version 2

18. A pack lists the platform's parts, and its purpose index and vocabulary have one
    section per part. A new role, the cataloger, fills them before any application is
    framed. In version 2 the pack held only what some application's survey had found.
19. A role hands in a section or lines for the pack, and Espalier puts them in place, as
    it does for the state. Version 2 had the surveyor write each file again whole.
20. A part records the platform commit it was read at.
21. A request has a third kind, documents.
22. A part has a kind, library or examples. Added after the first run on a real platform
    read twelve parts of samples member by member, as if an application could call them.
23. A frame statement names the point that asks the owner about it, and a point can carry
    what is built on until it is answered. Added after the first framer run proposed 23
    statements and raised 2 points, so that nothing asked the owner about the other 21.
24. The frame is written again when an answer changes a point raised on it.
25. A collision is a point of its own. Before, each collision put a line on every point
    it named and opened them all again: the first run on real answers left 32 such
    lines across 10 points.
26. Only an objection sends an answer back. Before, one question from any pushback
    model did, and 7 of the first 10 real answers were sent back.
27. An answer can leave the choice open, and then what was proposed stands.
28. Every collision found is a point of its own, unless it repeats a raised question
    word for word. Before, a second finding between the same points became an `ALSO`
    line on the first. The first check under that rule made five findings: two were
    folded into another's point, and lost their case and choices. Points raised then
    may still carry `ALSO` lines, and the answering page shows them.
29. An answer can carry replies. Added after the first use of the answering page, which
    put an earlier answer back in its box: four of five were sent again unchanged, and
    what the models had asked about them went unanswered.

## Changed from version 3

After the second day of the first real run. Ten questions had become 33: 16 came from
collision checks and 7 from rewrites of the frame. The frame had grown to 10,949 words
from a description of about 80. Of 25 objections, 22 were to what a read-back had
added and not to the answer, and 10 of the owner's 24 replies were one word of
agreement. Four points went five or six rounds. When the owner wrote, in answer to one
point, that it had gone on too long and what they wanted instead, it was read as
leaving that point's choice open, and the rest was lost.

30. The description grows. What the owner says later about the whole application is
    added to it, and the frame is written again from it.
31. A point can be dropped, and brought back.
32. A point has a level. A detail is decided at what was proposed, and listed. It is
    not asked.
33. The frame has a length to aim for.
34. An objection says what it is against. One against the read-back goes to the answer
    writer and not to the person.
35. A person is asked once about an answer. After their reply, what the models still
    ask or object to is a doubt, listed beside the rule.
36. A question from a pushback model carries lettered choices, and a collision carries
    the choice its finder takes.
37. `oversee.md`, while the questions wait to be looked over together, and an
    `overseer` seat. In the first full run the collision check and a rewriting of the
    frame started in the same second and raised the same question twice, twice over.
38. A point the overseer decides carries `DECIDED`, and may have an owner's answer. A
    wider question carries `REPLACES`. A second kind of `READS BACK` point.
39. `SET ASIDE`, for what the owner answered before a change of course and the new
    frame does not rest on. After the first real change of course 15 earlier answers
    were still rules. The new frame named 6 of them. They held about 1,200 words of
    rules beside a frame of 685, and 8 of the next 10 collision questions arose from
    at least one of them.

After the first reading of a whole platform. It left 63 requests with 510 items. The
board gave each request one line, with no file in it. In the request files 194 of the
1,203 file names were shortened: a bare file name that 50 files share, a path from a
sample's own folder, and in one request a letter standing for a folder. No request said
who had raised it, or which commit its line numbers were read at.

40. `requests.md`, generated: every open request in full, in one file to hand over, with
    numbered items and shortened file names written in full where only one tracked file
    fits. A request carries `RAISED BY` and `PLATFORM AT`. An item names every file by
    its full path from the platform's folder, with its line and member.

After the first binding on a model. A request named the piece that waits on it as
`tree/label/apply`, the way the binder's task names the spec. The program compared
that with `label/apply`, so the piece was not held and its builder was listed as ready.

41. A piece on a request's `WAITING` line is read the same with or without `tree/`
    before it.

After the first binding, and the rewriting that followed it. Four pieces had come back
from the binder with a sentence or two changed in what they offer. That left five specs
stale. Each was written again in full, most of those rewritings reworded their own offer,
and 22 of 40 specs were then stale, 15 of them through one system. A rewritten spec also
lost its binding. The run was stopped by hand after eight rewritings.

42. A spec carries `STATE BEFORE` while it is stale, and may be left standing by a
    `STANDS` line in place of a rewriting. `REVISED` is kept by Espalier across a
    rewriting, where before it was kept only if the role copied the line.

After the first piece was built on a model. It came back in a language the platform does
not use, written against a form of its own for what a piece it used would hand it, and
never run.

43. `pack.md` says, under "Building on it", how an application on the platform is
    written and built. A piece is built after the pieces it uses. A flag and a point may
    share a `NEW-` number.

After the same build, and while the platform was being changed under 24 bindings. The
pack named a language only because the platform's samples use one, and nothing said what
this application takes from outside the platform. The catalog followed the platform to a
new commit. The bindings did not.

44. `outfit.md` holds what the application is built with, and `outfit-stale.md` the
    points whose rule changed since it was written. `roles.md` has an `outfitter` seat
    and a `tech-lead` seat. A spec may carry `USES: outside <library>` lines.
45. A spec carries `BOUND AT`, the platform's commit when it was bound, and
    `PLATFORM CHANGED` while it waits to be bound again. A binding names the files it
    was checked against by path. A binding made before this is read for the commit it
    names in its own words.

After the maintainer chose, for one request, to add a member beside the faulty one.

46. A request may carry `MAINTAINER SAID` lines, one for each time the maintainer said
    how it is to be met.

After the first build on models stopped at three pieces.

47. A spec carries `FAULTS`, the evidence of what was wrong with the versions the
    comparer set aside, and the next builder is given that evidence.

After the first build on models finished, with every piece chosen and the whole never run.

48. The application's spec carries `EXAMINED`: the assembled version the examiner tried,
    the evidence, and how many faults it named. The line is dropped when a version is
    chosen again. There is an `examiner` role and an `examiner` seat, which falls to the
    comparer's.
49. There is an `architecture.md`, written before the breakdown, and an
    `architecture-stale.md` while it waits to be written again. A system's spec carries
    `LAYER`. There is an `architect` role and an `architect` seat, which falls to the
    decomposer's.
50. A request carries `PLATFORM CHANGED` while it waits to be looked at again,
    `CHECKED AT`, `MET IN PART`, and `MET AT` with `MET BECAUSE` when the platform meets
    it in full. A spec carries `CHOSEN BY` where the owner chose its version by hand.
    There is a `follow-up` role and a `follow-up` seat, which falls to the cataloger's.
51. `architecture.md` begins with `## In short`, has `## Flows` with `EXTERNAL`, `STORE`
    and `FLOW` lines, and may end with `## Other shapes`. Espalier writes
    `architecture.html` from it.

After the first run with nobody answering, where answers to the examiner's and the
comparers' points never reached a spec, two calls wrote one spec at once, and a third of
one tool's versions were chosen without having been built.

52. `architecture.md` may have `## Parts`, with a `PART` line for each part that runs
    separately and that part's `LAYER` lines under it, and `## Traces`, with a line for
    each walk-through. The role's text asked for both before the layout named them.
53. A spec carries `WRITTEN IN`, the call whose reply last wrote it, and a call on a piece
    keeps `spec-given.txt`, so that a reply made from an older writing is set aside.
    `STALE BECAUSE` may hold several reasons.
54. A spec carries `STALE FOR` lines, one for each piece it uses whose changed offer has
    sent it back. The limit of three is on each of those, and no longer on `REVISED`. A
    guess Espalier holds for a spec it left as it was names the spec on an `ON` line.
55. A spec carries `QUESTIONED` while a fault a builder reported in its chosen version
    waits for the comparer, and `STOOD` for a version that was looked at and sent
    forward again. A builder's and a comparer's reply may hold `FAULT IN` lines.
56. A version's `RAN` line begins `NOT RUN` where its builder could not build or run it.

After the first run that built a whole application with nobody answering (`archive/runs.md`,
2026-12-17), where 398 of 489 versions were built again after the first assembly, a
builder was never shown the version it replaced, and every fault the examiner named sent
a piece back whoever had asked for the promise.

57. There is an `issues/` folder, with one file per issue and ids that begin `I`. The
    examiner's faults go there and no longer send a piece back themselves. There is a
    `triage` role and a `triage` seat, which falls to the framer's.
58. A system's spec carries `TRIED`: the version of it the examiner tried on its own. The
    examiner is called on a system as well as on the application.
59. A version's record carries `WAS CHOSEN` where it was the chosen one when it was set
    aside. An assembled version's record carries `KEPT`, and `ACCEPTED` where the owner
    accepted it.
60. A spec carries `WAITING CHANGE` lines while a rule change waits on a piece that is
    built and chosen.
61. `.stop` is there while a run has been asked to stop.

After the triage replay (`archive/runs.md`, 2026-12-18) showed how one guessed degree became a
contract. The framer was told to say how long a person will wait and wrote "within a
few seconds" on a point nobody was asked. The examiner was told that every sentence of
the frame is a promise, and 9 of the build's 22 faults were against that sentence. It
then raised a point whose three choices all kept a limit, and the answer ended as "up
to 30 seconds, measured in the published build".

62. A statement of the frame may be marked `AIM`, a degree to strive for, or
    `LEFT OPEN`, a degree nobody has asked for yet. Neither is a promise. The quality
    that asked how big and how fast now asks what happens when something is big or
    slow.
63. A point about a degree carries `IF NOT MET` lines: the options kept for when the
    degree cannot be met.
64. A version's record carries `MEASURED` and `SAW` lines, from the trial of it.
65. An issue carries `AIM` where it is an aim that was missed, and `OPTION` for the
    kept option that is taken.
66. `architecture.md` may have `## Options kept open`.

After the first run of changes 62 to 66 on a model (`archive/runs.md`, 2026-12-18). Espalier took
the time of a version's record file as when the version was built. A trial wrote one
`SAW` line on a record, and the 53 versions built on that version were set aside.

67. A version's record carries `BUILT AT`. Espalier adds it when it first writes a
    record, from the time the file had, and no longer reads the file's time where the
    line is there.

After counting what the local models had built (`archive/runs.md`, 2026-12-21): 21 of 27 builds
offered to one were longer than its context, and the code of the pieces a build uses
was the largest part that varied.

68. A version may have `surface.md` beside its record: what it has to be called, as its
    builder listed it.

After a run took up the issues kept for later (`archive/runs.md`, 2026-12-21): one that only a
change to the platform could mend was sent to be fixed twice, and everything above its
piece was built again and the whole application examined each time. It was still so.
Triage had written that the request should be listed as waited on by the issue, and
there was nowhere to say so.

69. An issue may carry `WAITS ON`: the open request to the platform whose change must
    come first. One whose request was declined carries `WAITED ON` instead.

After the trial application's run on 2026-12-21, where one issue took 160 minutes, most of
it building again four assemblies whose code changed little but the versions it referred
to (`archive/runs.md`): versions matter when a build is published, not while it is built (README,
tenet 23).

70. Each piece's code folder has `src`, which holds the version chosen now and which the
    code of the pieces that use it refers to. Numbered version folders are kept only
    while versions are compared, and a different spec's versions are built beside them
    as `alt-2-v1`, not in a folder of their own. The application's own code is in
    `code/_app/src`. A piece built again is changed in `src`. The spec carries `IN SRC`
    and `COMPARE AGAIN`. A version's record carries `REFERS TO`, `CALLERS SEE`, and on
    the application, `MADE OF` and `COMMIT`. The pack carries `BUILD OUTPUT`, and `code/`
    a `.gitignore` written from it. An issue may be found by Espalier, when a version was
    chosen. The owner's word: "We assume this is all merged in Git, so just overwriting
    the source code should be fine."

After a session of Claude stood in for the owner through the trial application's overnight
run, on 2026-12-21, answering 58 points as the owner would, 17 of them of shape, the
owner asked for that to be part of the method, with a setting from "ask me
nothing, just decide" to "only critical or architectural issues" to "all major decisions".

71. `roles.md` may carry `ask:` (`shape`, `critical` or `nothing`), `wait:` (such as `2h`)
    and a `stand-in` seat. An application may have `owner.md`, with `WHO`, `RECORD` and
    `STANDING` lines, written by the owner. A point may carry `ASKED` and `PUT TO OWNER`.
    An answer may be given `BY: stand-in (<model>)`, with `FROM`, `SURE` and `WHY`, and a
    `REPLY` line once it has replied to an objection. The owner's words on waiting: "System A
    shouldn't block System B in waiting for an answer about System A."

With the page's views in use, the list to check what was decided without the owner was
built as designed on 2026-12-21. Asked what leaving one as it is should record, the owner
chose "owner line": a line in ledger.md, like every other owner action.

72. The ledger may carry an owner line `left as <who> decided it: <rule>`, for a point
    the owner looked over and left as it is. Nothing is written on the point, and the
    rule on the line is how a change to it puts the point back on the list.

73. An issue may carry `ASKED`, `PUT TO OWNER`, `OWNER DECIDED`, `STAND-IN SAID` and
    `STAND-IN HAD SAID`. A spec may carry the same but for `OWNER DECIDED`, and
    `BUILD AGAIN`. A flag may carry `STAND-IN SAID` and `LOOKED OVER`, and a point
    `LOOKED OVER`. The stand-in decides issues that wait for the owner and pieces whose
    comparisons ran out, by the same `ask` and `wait` lines, and looks over what the roles
    decided. The owner chose, on 2026-12-22, that it does so at every setting and overturns
    only what goes against their record.

74. An application may hold `run.md`, which says what a persistent run is doing and is there
    only while it goes, and `run.log`, what such runs printed. The first line of the board
    says the same as `run.md`. `machine.md` may have a `NOTIFY` line. The owner chose, on
    2026-12-22, that notices go through a command they name.

With the pieces on the page, on 2026-12-22, choosing a version and having a piece built
again became buttons there, and the history showed neither.

75. The ledger carries an owner line for a version chosen by hand, `chose <version> by
    hand`, and for a piece the owner had built again, `to be built again: <their words>`.
    The commands `choose` and `stale` write the same lines.

After the first run on `src` folders, on 2026-12-22.

76. `IN SRC` stays on a spec that is written again, with `COMPARE AGAIN`, whichever role
    wrote it and whichever spec the call was for. Before this the line was lost with the
    old text, and came back when the next version was put in `src`. `CALLERS SEE:
    NOTHING` may be followed by why.

77. A spec may have `GATHERS: piece` lines, in place of `USES: piece`, for the pieces whose
    code is copied into what it puts out. A version built from such a spec has `MADE OF`
    lines, as the application's has. A spec written before this keeps its `USES` lines and
    works as it did until it is written again. A version with no `MADE OF` lines is
    measured by when it and the pieces it gathers were built.

After the first publishing of the trial application, on 2026-12-23.

78. A `MEASURED` line may say `measured in part`, from an examiner's `AIM: <number> PART`
    line, where only some of what the aim speaks of was measured. An older record says
    only `met` or `missed`.

After measuring where the time of a call goes, on 2026-12-23.

79. The evidence of a trial has `tried-with.txt` beside it, which Espalier writes. It says
    what the trial could reach, so that the next trial of the same system can be told what
    changed since. Evidence from before this has none, and the next trial then goes
    through everything. The `NOTE` of a call through Claude Code has `model_seconds`.

After making the page the start of everything, on 2026-12-23.

80. The record of a version of the whole application has `TO BUILD`, `TO START`, `TO TEST`
    and `OPENS` lines, which its builder gives, so that a person can start the build from
    the page. A record from before this has none, and the page then asks for them.
    `start.md` holds the ones a person gave, for every build. It stands before them.

81. `OWNER TRIED` lines on the same record say how each walk-through of the frame went when
    a person tried the build: one line for each, the last thing said of it. A walk-through
    that does not work is an issue as well, in the person's words.

82. A build that is tried is copied to a folder beside the code folder, `code-try-v3` for
    version 3. It has a `.gitignore` of its own that leaves all of it out, and a file
    `espalier-try.txt` that says what it was copied from. Only a folder with that file
    is removed, when another build is tried.

After an application on `main` was kept from being written to by a rule on the machine, on
2026-12-24.

83. `app.md` has a `BRANCH` line, the branch the work is on. An application from before this
    has none. It gets one the next time a call is to be started with the default branch
    checked out, and not before.

84. `tries.md` says from when tries are counted. Without it all are, as before.

85. `call.md` has a `REFUSED` line where the tool did not allow edits. `run.md` has
    `BESIDES` and `GAVE UP` lines, and `WAITING ON: you` now names only what is held up
    until the owner answers. Before this it named everything that was theirs to look at.

After a run in which `layout.md` was the file most read, on 2026-12-24.

86. Nothing in an application's state changed. `method/layout.md` now holds only what a role
    needs to read and write the files. How a change spreads, and the files that only Espalier
    and people read (`ledger.md`, `board.md`, `requests.md`, `run.md`, `run.log`, `tries.md`),
    are in `method/orchestration.md`. The two files a person writes, `roles.md` and
    `owner.md`, are in `REFERENCE.md`.

After an application with sparks and shaking in which nobody had seen anything move, on
2026-12-24.

87. An evidence folder may hold recordings: a folder whose name ends in `.frames`, with
    numbered pictures and a `frames.md` that has `SHOWS` and `EVERY` lines, or one file of
    moving pictures: `.webp`, `.gif`, `.webm` or `.mp4`. Nothing else changed, and evidence from before has none.

After the owner asked for a pause with a time to go on at, on 2026-12-24.

88. `.pause` is there while a persistent run is paused until a time. Nothing else changed.
    The `.gitignore` of an application from before this does not name it. It does no harm
    in a commit: a run takes away one that was left behind.

After the owner asked for a rubric, a side-by-side page and a verdict, on 2026-12-24.

89. `rubric.md` is there where the owner, or a framer's draft, has said how the application
    should look and feel. `verdicts.md`, beside a piece's spec, holds what the owner said
    when they looked at its versions, or a model in the `looks` seat in their place. A picture
    or a recording of one version ends its name
    in that version (`board-v1.png`, `burst-v2.frames`). An application from before has
    none of these: the owner writes the rubric on the page, and pictures named otherwise
    are shown as of no one version.

After the owner asked for the page to be used from elsewhere and by several people, on
2026-12-24.

90. An issue has a new state, `reported`, for one that someone who is not an owner wrote
    down: nothing waits on it and no role is given it. Its `FOUND BY` line names their seat,
    or `guest`, with their name. A `TAKEN UP` line says which owner took it up, and it is
    then `found`, `fix` or `later` like any other. A version's record may hold more than one
    `OWNER TRIED` line for the same walk-through: one for each person who tried it. A record
    from before has one for each walk-through, and is read as it is. Who is let in from
    elsewhere is kept on the owner's computer, beside the list of their applications, and
    not under `.espalier`. Nothing else changed.

After the first web application filled the disk, on 2026-12-25.

91. `calls/<call>/work/` is there only while the call runs. What a comparer and an examiner
    write to try code is in `compare/<call number>/` and `examine/<call number>/` under
    `code/`, and is removed with it. Their `_out/` is in there too, and no longer beside the
    versions or in `code/`. What lies in those places from before is removed when a run
    starts. The last line of a call's `command.txt` says which process the tool
    was and when it began. Nothing else changed, and an application from before is read as
    it is.

After the owner asked for a designer role, on 2026-12-30.

92. `design.md` is there where a model in the designer seat, or the owner, has written what
    has to look the same on every screen. `roles.md` may have a `designer:` line. The record
    of an assembled version may have a `DESIGNER SAW` line. An issue that is `reported` may
    be from the designer, as `FOUND BY: designer (<model>, <date>)`. Where the `designer:`
    line names several models there is a `designs/` folder with one design from each, and
    `design.md` comes only once one is chosen, with a `CHOSEN BY` line. The record of a
    version may have an `ON SCREEN` line, and a `BUILT TO` line that names the model whose
    design its builder was given. Nothing else changed, and an application from before is
    read as it is.

After the owner asked for questions about how it looks to go to the designer, on 2026-12-31.

93. An answer may be `BY: designer (<model>)`, with `FROM:`, `SURE:` and `WHY:` as the
    stand-in's has, on a point `FOR: designer` that only models hold the seat of. Such a
    point may have a `PUT TO OWNER` line, and a `DESIGNER LEFT IT` line where no model in
    the seat could answer it. Nothing else changed, and an application from before is read
    as it is.

After the owner asked for a design to be removed when its model leaves the seat, on 2026-12-31.

94. `designs/left/` holds the design of a model that `roles.md` no longer names on the
    `designer:` line. Espalier moves it there. Nothing else changed, and an application
    from before is read as it is.

After the owner read the code of an application and asked for a role that documents it, on 2026-12-31.

95. `roles.md` may have a `reviewer:` line and a `documenter:` line. A system's spec, and
    the record of an assembled version, may have a `REVIEWED` line. An issue may be
    `FOUND BY: reviewer on <piece>`. The record of a kept build may have a `DOCUMENTED`
    line and a `DOCUMENTS COMMIT` line, and the top of the code folder may hold
    `README.md` and `ARCHITECTURE.md`. `outfit.md` may say how the code is written and
    the one place that says where the platform is. Nothing else changed, and an
    application from before is read as it is: its last kept build is given its documents
    in the next run.

After the owner asked whether the page can show pictures, on 2026-12-31.

96. `pictures/` may hold pictures a person put there. A line `![what it shows](<place>)`
    in a document names a picture by its place in the state folder, and the page draws
    it. Nothing else changed, and an application from before is read as it is.

After the owner saw a build that was a week old and no word of why, on 2026-12-31.

97. `.build` is in the state while a person has asked for a new build of the whole
    application. It names the latest kept build of that moment, and who asked. A new
    application leaves it out of git. One from before does not, which does no harm: it
    is gone again once the new build is kept. Nothing else changed.

After the owner asked for whole builds to be made by themselves, on 2026-12-31.

98. `roles.md` may have a `new build:` line that says when the whole application is
    built again without being asked for. The record of a kept build may have a
    `NEW BUILD ASKED` line: when a new build was last asked for after it, and by whom.
    Nothing else changed, and an application without the line builds as before.

After the owner asked for an Espalier for Unity, on 2026-12-31.

99. A pack's `pack.md` may have a `REPOSITORIES` line: the folders inside the
    platform's folder that are the platform, each a repository of its own. A path in
    `FILES`, in `LEFT OUT`, in a binding and in a request then begins with its
    repository. `PARTS AT`, `READ AT`, `BOUND AT` and `PLATFORM AT` hold the commits
    of all of them, joined by `+`. A pack without the line is read as before.
