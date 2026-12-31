# Orchestration

How the work is run now: what a role call is, what is ready when, what waits, and how a
change spreads. It is for someone changing Espalier. Using it needs only `START.md`.

- Why it is this way, choice by choice, is in `archive/choices.md`. The numbers in
  brackets at the end of this file point there.
- What has been seen in runs is in `RUNS.md`.

## What it is

Orchestration is deciding which role runs next and on what, and turning its reply into
state. All of that follows from the state files, so a program does it: `espalier`, in
`run/`. A conversation does not. The program is run in the application's folder, works
on the state in its `.espalier/`, and writes nothing to Espalier's own folder. Two
things drive it:

- **The scheduler**, `espalier run`. It starts every role call itself, each as its own
  process, through Claude Code, Codex, the Antigravity CLI or Ollama.
- **A Claude Project.** Its threads do the role work, and call the same program to learn
  what is ready and to hand in replies.

Both share three things: the rules for what is ready, the way a role call is put
together, and one writer of state.

## A role call

Every call has a folder under `calls/`, and everything passes through files in it.

1. **The task.** `espalier begin <role> <target>` makes the folder and writes `role.md`
   (`common.md` and the role's file, each followed by what `method/unity/` has for it:
   what holds because the application is a Unity game) and `task.md`. The task names the files to read, by
   path, with a line on what each is. The first is always the method's `layout.md`, so a
   role does not go looking for the form of what it writes. The role opens them itself and
   may read anything else in the state and the pack. Only short things worked out for this
   call are written into the task: the rules in force, and what to write.
2. **The work.** The role writes its files under the `_out/` folder its task names, at
   the paths its role names. That is in its working folder, and for a comparer or an
   examiner in its numbered folder, since others work beside it. It never writes into
   the state, and never chooses an id: it writes `NEW-1` where an id would go. Its reply
   is only its labeled lines.
3. **The state.** `espalier apply --call <folder>` gives the real ids, moves each
   file the role is allowed to write into place, sets every STATE line, and adds a line
   to the ledger. A file the role may not write stays in the call folder, unused.

4. **What is left over.** The call's temporary folder, its working folder under `calls/`,
   the numbered folder a comparer or an examiner tried the code in, and the programs it
   left running all go, however the call ended. A Unity Editor a builder left open on
   its version's folder is ended as well, and that folder stays. A run that starts does the same for calls
   that were cut off.

The scheduler does all four for each call. A Project's thread runs the two commands,
of which the second does the last two steps, and a subagent does step 2.

A model with no file tools cannot work this way. Its task holds the files in full, and
its reply holds the files it writes, as blocks. The three roles that read one point and
reply with a few lines (pushback, collision, answer-writer) are always run like that.

A call ends one of six ways:

| Result | Means | What happens |
|---|---|---|
| ok | The state the role should produce is there | The next thing becomes ready |
| unusable | The reply lacked what the role must produce, or the call broke off after it was started, such as on a file it left that could not be read | Tried once more. After two, it stops and the board says how to try again |
| unfinished | The time limit ran out | The same |
| did not fit | The message is longer than a local model's context | Not tried again on that model. A build goes to the next model in the seat. Any other call is dropped, and the board says so |
| failed | The tool failed: signed out, not found, or over its limit, whether at the start or partway | Not counted against the call. Nothing it left is used. The scheduler leaves that tool alone for 30 minutes and says why |
| stopped | The run that launched the call ended before the call did: the page or the console was closed | Not counted against the call. It is ready again at the next run. A run that starts marks what an earlier one left as running |

## What is ready

Read from the state alone, every time. Nothing is remembered between runs.

| When the state shows | This runs | And leaves |
|---|---|---|
| A pack with no list of the platform's parts | cataloger on `pack` | `parts.md`, and a draft of what `pack.md` lacks |
| A part that has not been read | cataloger on that part | Its section of the purpose index and the vocabulary; one request for the documents that disagree with the source |
| The platform at a new commit, and a file of a part changed | cataloger on that part, as a refresh | Its section, written again |
| The platform at a new commit, and a changed file that belongs to no part | cataloger on `pack`, as a refresh | The list of parts, made again if it no longer holds |
| `description.md` written, no `frame.md` | framer | The frame, in about 600 words, and a point for each proposal the owner could want otherwise. A point of shape is asked. A detail is decided at what was proposed |
| The owner said something about the whole application, and no answer is still being read back | framer, to write the frame again from the description, before any collision check | The frame; the points that no longer arise, dropped; the earlier points the new frame does not rest on, set aside; and a point that reads back to the owner what their words were taken to mean |
| A point raised on the frame, or between answers, has a new rule, no answer is still being read back, and the collision check has read every answer so far | framer, to write the frame again | The frame with the answer in it, and any point the answer opens |
| A frame that is not waiting to be written again, no `survey.md`, and no part still to be read | surveyor | The survey; lines added to the pack's purpose index and vocabulary; one request for the documents that disagree with the source |
| A frame that is not waiting to be written again, a survey, and no `architecture.md`, on an application not yet broken down | architect, on the architect seat's first model or else the decomposer's | The architecture: the targets and the architecture of each, what is outside, the parts that run separately, the layers and systems, and a trace of each walk-through. A point for the targets, for the owner, and one for the architecture of each, for the `tech-lead` seat. `architecture.html` beside it |
| A point raised on the architecture has a new rule | architect, to write the architecture again | The architecture with the answer in it |
| An architecture, and no `outfit.md` | outfitter, on the outfitter seat's first model or else the framer's | The outfit: what the application is built with, starting from what the pack says and from the targets the architecture names, with the survey in hand, and a point for each choice, for the `tech-lead` seat |
| An outfit written before there was a survey, and now a survey | outfitter, with the survey | The outfit again, saying which needs the survey marks missing are met from outside the platform |
| A point raised on the outfit has a new rule | outfitter, to write the outfit again | The outfit with the answer in it. If it no longer names something it named, every piece that was built goes back to `bound` |
| A frame, a survey, an architecture, and an outfit written with the survey in hand, no tree | decomposer, first level | The application's spec and one per system, all `draft` |
| A `draft` node with no plan and no pieces | decomposer on that node | Its pieces, or its plan |
| A `draft` node that names platform members | binder | `binding.md`; the node is `bound`, and its spec records the platform's commit |
| The platform at a new commit, every part read again, and a binding that names a file that changed | no call | The node is `draft` again and its versions superseded. The binder is next, and is given the binding as it was made and the files that changed |
| A `draft` node that names none | no call | `bound` |
| A `bound` node, its pieces all `chosen`, every system below it settled, with fewer versions than SETS asks, and an outfit that is not waiting to be written again. Once a build of the application has been kept, not the application, except in a run with `--publish` | builder, one call per missing version. A piece whose code is in its `src` folder, and whose spec was not written again since, asks for one, which changes `src` in place, and not while a call that can reach the piece runs. It is given the version it replaces, where there is one, every issue being fixed in the piece, and the `src` folder of each piece it uses | The code, and `version.md`; the node is `building` |
| Every version in, and more than one | comparer | Evidence. Its first FORWARD version is `chosen`. A fault it pins on a piece below sends that piece back to its builders, twice at most, and this one is built again after it. Where nothing goes forward and it asked nobody, its versions are set aside and it is built again with the evidence, twice at most |
| Every version in, and only one, which its builder ran | no call | That version is `chosen` |
| Every version in, and only one, which its builder did not run: a model without tools, or a RAN line that begins NOT RUN or is empty | comparer | It builds and runs the version, which is chosen only if it is sent forward |
| A `chosen` node, and a builder of a piece that uses it has reported a fault in the chosen version | comparer, with the report | Evidence on whether the report holds. The version stays chosen meanwhile, and is not looked at again for a later report if it stood |
| A `stale` node, with no stale node above it | decomposer, to read it again | `draft`, or left standing; what was built from it is superseded. A piece of its own that it wrote again, and that has pieces, is `stale` in turn |
| A system `chosen` that has not been tried on its own, or whose own spec was written again since, or in which an issue was sent to be fixed | examiner, on that system | Evidence of what was tried of the promises the system has a part in. `TRIED` on its spec. Each fault is an issue, `found`. An issue that was sent to be fixed there is `gone` unless the examiner says it is still so |
| A system `chosen` and tried on its own, with no `REVIEWED` line on its spec, where `roles.md` gives a model the `reviewer` seat | reviewer, on that system, on the first model in the seat | At most five issues, `found`, each on the piece it names, about how the code is written. `REVIEWED` on the system's spec. No piece that uses the system is built until then, and triage weighs what was reported as it does any issue. The line goes when the system's spec is written again |
| An assembled version that was examined, or else the build kept last, with no `REVIEWED` line on its record, where a model holds the `reviewer` seat | reviewer, on the whole application | At most five issues, `found`, about what shows only across systems. `REVIEWED` on the version's record. Nothing waits for it |
| The application `chosen`, and that version not yet tried | examiner, on the examiner seat's first model or else the comparer's | Evidence of what was tried of the frame, and `EXAMINED`. Each fault is an issue, `found`, and the issues it was shown are still so or gone. What it measured of an aim, and what it saw where a degree is left open, is kept on the version's record. An aim that was missed is an issue too, with `AIM` |
| An issue that is `found` | triage, once for all that are, on the triage seat's first model or else the framer's | A weight for each. Blocking or serious, with a piece and a fix: `fix`, and the piece is built again or its spec read again. Minor or nice to have: `later`. The same as an open one: `merged`. No issue: `dropped`. The rule's fault: the rule is changed, or the issue waits for the owner where the rule is theirs. Anything else: `asked` |
| The application `chosen` and examined, and no issue `found`, `fix` or `asked` | no call | That assembled version is kept. The run says so and goes on |
| A `chosen` piece whose chosen code is not in its `src` folder, no running call that can reach it, and a `BUILD OUTPUT` line in `pack.md` | no call | The code is copied in, and its references to numbered versions are pointed at `src` folders. The versions not chosen are set aside, and the folders the piece's versions were built in are removed. Where another version was there: the system that holds the piece is to be tried again, and each piece in another system that uses it, or uses a piece it is part of, has an issue, `found`, unless its builder said a piece that uses it sees `NOTHING` |
| A kept build of the application with no `COMMIT` line, in a folder in git, and a `BUILD OUTPUT` line | no call | `code/.gitignore` is written where there is none: the folders `BUILD OUTPUT` names, `examine/` and `compare/`. The state, each `src` folder and `code/.gitignore` are committed, and the commit is written on the build's record |
| A kept build of the application with no `DOCUMENTED` line on its record | documenter, on the documenter seat's first model or else the architect's | `README.md` and `ARCHITECTURE.md` at the top of the code folder, written from the code for a programmer who did not build it, and `DOCUMENTED` on the build's record, with what the role could not check. It changes no code and nothing waits for it |
| A kept build with a `COMMIT` line and a `DOCUMENTED` line and no `DOCUMENTS COMMIT` line | no call | The two documents are committed by themselves, and that commit is written on the build's record |
| Nothing ready and nothing running, in a full run | no call | The changes that waited on built pieces are taken, all together. Where there are none, every issue kept for later in the system that holds the most serious one is sent to be fixed, and with them those of the next systems, each whole, up to 10 issues in all, but for one that waits on an open request to the platform. Where there are none either, in a run with `--publish`, and something was chosen since the published build: that build is set aside, and the application is assembled again, in place. Where a person has asked for a new build, any run does this, and before the issues kept for later |
| An open request that names a file the platform has changed since | follow-up, on the follow-up seat's first model or else the cataloger's | The items the platform now meets are taken off the request, which is closed when none is left |
| An open point with a brief missing | question-writer, once per model in the seat | A brief and its KIND |
| Every brief in | no call | The route: `settle` if the KINDs agree on defect or settled, or if only models hold the point's seat and it is not the designer's to answer. Otherwise `ask` |
| Route `settle` | pushback, by a model that wrote no brief on it | ACCEPT or NOTICE: answered, and listed for its owner. CLARIFY or OBJECT: the route becomes `ask` |
| A point waiting for a person that the `ask` line in `roles.md` does not put to them, or that has waited longer than its `wait` line | stand-in, on the stand-in seat's first model or else the framer's | An answer as the owner would give it, with where it came from and how sure it is. It goes through the rows below as a person's answer does |
| The stand-in's answer, sent back | stand-in, once more, with the objections | Its reply. Where a model still objects after it, or the stand-in was unsure, the point is put to the owner as well, unless `ask: nothing`. The answer is built on meanwhile |
| An issue that is `asked`, that the `ask` line does not put to the owner or that has waited longer than the `wait` line | stand-in | `fix`, `later` or `drop`, done as when the owner says it, or a new wording of a rule the owner did not give. What it may not decide is put to the owner |
| A chosen piece with pictures or recordings nobody gave a verdict on, where `roles.md` gives a model the `looks` seat | looks | A verdict marked as a model's: a version chosen as if by hand, and a piece with no parts built again, once |
| What the application is built with is chosen and there is no `design.md`, where `roles.md` gives a model the `designer` seat | designer, once on each model in the seat that has not handed one in | With one model: `design.md`, marked as a model's until the owner saves it, or a line that says nothing is shown on a screen. With several: `designs/<model>.md` from each, written apart, and the versions of one piece are then built to them in turn. Nothing is built while one of these calls can run and has not |
| Several designs and none chosen, and three pieces that have pictures and versions built to more than one of them, or one such piece once every piece is chosen, where a model in the `looks` seat wrote none of them | looks, on that model | `design.md`: the design it chose, with who chose it and why. A chosen piece whose version was built to another design takes its version built to this one, or is built again to it. One the owner chose by hand stays. The owner can choose first, on the page |
| An assembled version that was examined, or else the build kept last, that the designer has not looked at and whose trial left pictures, where a model holds the `designer` seat | designer, on the last model in the seat that did not write the design in force | At most five issues that are `reported`: an owner takes each up or drops it, and nothing is built from one until then. The version is marked as looked at |
| A point `FOR: designer` waiting for a person, where only models hold the `designer` seat | designer, on the model whose design is the one built to, or else the first in the seat | An answer as the owner would give it, from the design, the rubric, the owner's words and the briefs, with where it came from and how sure it is. It goes through the rows below as the stand-in's does, and another model pushes back. Where this call cannot run, the first brief's rule is taken, as for any seat only models hold |
| The designer's answer, sent back | designer, once more, with the objections | Its reply. Where a model still objects after it, or the designer was unsure, the point is put to the owner as well, unless `ask: nothing`. The answer is built on meanwhile |
| A piece no version of which went forward after it was built again twice, by the same two lines | stand-in | One of its versions, chosen as if by hand, or the piece built again, once, with what to do differently |
| Ten or more decided details and guesses the stand-in has not looked over, or any where nothing else is ready or running, and something on the owner's record | stand-in, one look at a time | Each one that goes against the record is overturned: a detail gets the stand-in's answer, and the piece a guess was made in has its spec read again. The rest are marked as looked over |
| A person's answer, just typed | answer-writer | The rule as read, what was added, and whether the person left the choice open. What the answer said about more than its point goes into the description |
| That answer, read back | pushback, by every model in the seat, on the rule as read | A verdict from each, and for an objection, whether it is against the answer or against the read-back |
| Every verdict in, and an objection to the read-back only | answer-writer, once more | The read-back, written again. The models that objected judge it again |
| Every verdict in, otherwise | no call | `sent back` if a model objected to the answer and the person has not replied about it yet. Otherwise `read back`, and built on: a question is shown beside it, and what the person is not asked is listed as a doubt |
| An answer that left the choice open | no call | What was proposed stands, and the point is answered |
| Rules in force that no collision check has read, when there are two or more and no answer is still being read back | collision, by the seat's models one after another | A point for each collision, with its case, its choices and the one its finder takes. One of shape is asked. A detail is decided at that choice. The answers it arises between stay in force |
| The owner asked for the questions to be looked over, and no answer is being read back, no collision check is still to run and the frame is not waiting to be written again | overseer, on the overseer seat's first model or else the framer's | Each open question dropped as the same as another, decided at what an answer already settles, decided as a detail, dropped as no longer arising, or kept; a wider question in place of several; and a point that reads back to the owner what was done |
| An open request | repair, unless `hold: repair` | The request is `sent` |

Models come from the seats in `roles.md`. Versions of one spec go to the builder seat's
models in turn. A leaf with a short plan goes to the `builder small` seat first. A
model whose tool cannot be called just now, because it is over its limit, signed out or
missing, holds nothing up: a version whose turn was its own goes to the next model in
the seat, and a brief or a pushback that only it could give is not waited for. The tool
is tried again after 30 minutes, in the same run. The
platform's parts are shared out among the cataloger seat's models, so they are read
side by side on more than one tool. An application with no cataloger seat uses its
surveyor's.

The cataloger needs no frame. It starts with the first run, beside the framer, and
before a description is written if `run` is started that early. Its commands treat
the pack as a part of the work of its own: `run --under pack`.

`espalier call cataloger pack --variant list` has the parts listed again when the
platform has not changed, for instance after the role's text has. A part that comes
back with the same name, kind and files is not read again.

## What waits, and what never does

Nothing waits on a person. A point with no answer is built on at what was proposed when
it was raised, or else at the first writer's rule. An answer is built on as soon as it
has been read back and no pushback sent it back. Confirming it comes after, and
overturning it later costs a rebuild.

A person is asked little, and once. Only a point of shape is put to them: one whose
answer changes what the application is for, who uses it, what goes in or comes out, or
its main parts. A detail is decided and listed, and they can overturn it. About an
answer they are asked one round of questions. After their reply it is read back a last
time and stands, with what the models still doubt listed beside it. What two models
disagree on about a read-back is settled between those models.

More than one person can answer. Each person `roles.md` names answers for the seat they
hold, and whatever a person records bears their name. Someone who is not at the computer
the page runs on is let in by its owner, by a link of their own. What they may do follows
from their seat: anyone let in reports an issue and says how a walk-through went, a seat's
holder answers its questions, and an owner directs the work. What types commands into that
computer, or says who holds a seat or who is let in, is done only at it. Who is let in is
kept on that computer, and is no part of the application's state.

What someone who is not an owner writes down in their own words is a report. Every role
works with tools on the owner's computer, so no role is given a report, and nothing waits
on one, until an owner takes it up. It then counts as the owner's own.

Questions are raised one at a time, by roles that do not see each other's, so the same
thing can be asked twice and a question can ask what an answer has already settled.
Two things work against that. The collision check and the rewriting of the frame run
one after the other, never side by side, and each is shown the questions that are open.
And the owner can have every question looked over together, with the button on the
answering page or `espalier oversee`: the overseer reads every answer and every open
question at once and leaves the owner the few that only they can settle. What it did is
read back to them, and they can say it is wrong.

The owner can change course at any time, by saying so in their own words: in the box
on the answering page, with `espalier say`, or in the middle of an answer. The words
go into the description, the frame is written again from it, the points that no
longer arise are dropped, and what was understood is read back to them. What they
answered before was answered about the application as it was then. It stays a rule
only where the new frame rests on it. The rest is set aside: kept, listed for them,
brought back by a click, and used to settle the same question if it comes up again.

A point raised on the frame can be answered before its briefs are written. The board
shows the framer's own question and choices as soon as the framer has finished, and the
two briefs add to it when they come.

Some things do wait, and none of them on an answer:

- The survey waits until the platform's parts have been read, because it starts from
  what they found. With `hold: cataloger` in `roles.md` nothing of the platform is read
  unless someone starts it, and the survey does not wait.
- An assembly waits for its parts to be built.
- A piece waits until every system below it has been tried on its own and what was
  found there has been weighed. The application's own assembly waits for every system.
  Where a model holds the `reviewer` seat, the system's code is read before that as
  well. A trial, a reading or a weighing that cannot run, because its model has no
  tools, its tool is down or it has failed twice, is not waited for.
- A rule that changes under a piece that is built and chosen waits on that piece's
  spec until the work in hand is done. The person who changed it is not waiting: the
  rule is in force at once, and every piece built from then on is given it.
- An issue kept for later waits until nothing more pressing is left. One that waits on
  a request to the platform waits until the request is decided.
- A piece named on a request's WAITING line waits for the maintainer to say `merged`
  or `declined`. Its siblings go on.
- A system is not broken down while a walk-through in the frame that its trace in
  the architecture passes through waits for a person unanswered. The other systems are.
- A role on the `hold` line waits for someone to start it. Repair is held by default,
  because it changes the platform.

## How a change spreads

| What changed | Search for | Then |
|---|---|---|
| An answer | `RESTS ON: <point id>` | Mark those specs stale; they are rebuilt |
| An answer to a point raised on a piece by its builder, its binder or its comparer | `RAISED BY: <role> on <piece>` | Mark that piece's spec stale. No RESTS ON line names such a point, since the spec was written first. Its rule is given to the piece's builders from the time it is raised. A point the decomposer raised is named in the specs it wrote, and reaches those |
| An answer to a point raised with `INTERRUPT: yes` | `RAISED BY: decomposer on <piece>` | Mark the spec above that piece stale as well. What a piece beside it offers must change, and only the spec above can write that piece's spec again |
| An answer to a point the examiner raised | `RAISED BY: examiner on <application>` | Mark the application's spec stale, also when the answer is what was proposed: what was examined does not do it yet |
| A point settled as proposed, on a piece whose comparison put nothing forward | `RAISED BY: comparer on <piece>` | Mark that piece's spec stale: it waited for this |
| A spec with pieces of its own, written again by the reading of the spec above it | The specs a reading wrote besides its own | Mark it stale in turn, so the change is carried down one level at a time |
| An answer to a point raised on the frame | `RAISED BY: framer` | The frame is written again |
| What the owner says about the whole application | `description.md` | The frame is written again from it, points that no longer arise are dropped, and what was understood is read back |
| A point dropped, or brought back | `RESTS ON: <point id>` | Mark those specs stale; they are rebuilt |
| What a system offers | `USES: piece <path>` | Mark stale; raise a point with `INTERRUPT: yes`. After the same piece has sent a spec back three times the spec is left as it is and Espalier holds a guess that it still fits; overturning the guess writes it again |
| A rule, under a piece that is built and chosen | `WAITING CHANGE` on its spec | The change waits there. When the work in hand is done, or as soon as the piece is set aside for another reason, the spec is read again once for every change that waited. A piece that is not chosen is read again at once |
| A fault the examiner names | `FAULT` in its reply | An issue, `found`. Nothing is built again until triage has weighed it |
| An issue weighed blocking or serious, with a piece and a fix | `ON` in the issue | A piece with no parts: its versions are set aside and its builder is given the issue. A piece with parts: its spec is read again with the issue in hand. Issues kept for later on the same pieces go with it |
| An issue triage says is the rule's fault | `NEW RULE` in its reply | A rule a role decided is changed, and what rests on it is read again. A rule the owner stated or answered is left, and the issue waits for them |
| A fault a comparer pins on a piece below the one it compared | `FAULT IN` in its reply | That piece's versions are set aside and it is built again with the evidence, twice at most |
| A fault a builder reports in a piece it uses | `FAULT IN` in its reply | The comparer builds and runs the chosen version of that piece, with the report. The version stays chosen meanwhile |
| A merged request | `WAITING: <piece>` in the request, `WAITS ON: <request>` in an issue | Release the pieces that were waiting. An issue kept for later that waited on it is taken up again like the rest |
| A declined request | `WAITS ON: <request>` in an issue | An issue kept for later that waited on it waits for the owner |
| The platform, to a new commit | The FILES lines in the pack's `parts.md` | Read again the parts whose files changed |
| The same, once those parts are read | The platform's files named in each `binding.md` | A piece whose binding names a changed file is bound again by the binder, which is told which files; what was built from it is built again. Any other binding is marked good for the new commit |
| A point raised on the outfit | `RAISED BY: outfitter` | The outfit is written again. If it no longer names something it named, everything built is built again |
| Another version chosen | `CHOSEN` against `IN SRC` on each spec | Once no running call can reach the piece, its code is copied into its `src` folder, its references to numbered versions are pointed at `src` folders, the versions not chosen are set aside, and the folders its versions were built in are removed. The system that holds it is tried again. Each piece in another system whose `USES: piece` names it, or an assembly it is part of, has an issue `found`, unless the version's `CALLERS SEE` is `NOTHING`. Nothing is built again |
| Something chosen since the published build | `MADE OF` on the application's chosen version | Nothing, until a run with `--publish`, or until a person asks for a new build on the page: then that version is set aside and the application is assembled again, in place |
| Code that a piece gathers, or that such code is built from | `MADE OF` on the gathering piece's chosen version | The board says how many pieces it is behind. Before the application is next assembled, the gathering piece is set aside, built again and its system tried |
| A build of the application kept, in a folder in git | No `COMMIT` on its record | The state, each `src` folder and `code/.gitignore` are committed, and the commit is written on the record |
| A spec, written again | Any different spec for the same piece | Mark it stale. The next build of the piece compares several versions |
| A piece that is no longer `chosen` | Each assembly above it whose versions refer to numbered versions | They are superseded, and it is built again when its parts are chosen. One that refers to `src` folders uses what is there, and the application waits to be published |
| A guess, overturned | `BY` in the flag | The spec of the piece that made it is read again |

A stale spec is read again by the decomposer, after any stale spec above it, which is
shown what changed: for each piece the spec uses, what that piece offered when the spec
was last written or read, and what it offers now. A spec that goes stale for one more
reason while it is being read is read again for that reason. If nothing in the spec
depends on the change, the spec is left standing: it is not written again, it keeps its
binding, and no spec that uses it is touched. What was built from it is built again. Only
a spec that is written again with a different OFFERS line makes the specs that use it
stale in turn.

A spec that has been written again three times for the same piece's changed offer is not
made stale by it a fourth time. A held guess records that instead, so that two pieces
cannot keep changing each other for ever.

## The two orchestrations

| | Scheduler | Claude Project |
|---|---|---|
| Decides what runs next | The program | The program: threads ask it |
| Does the role work | A process per call: Claude Code, Codex, the Antigravity CLI or Ollama | A subagent in a thread for a Claude model. The program's own call for any other model |
| Works in parallel | Up to the PARALLEL line in `machine.md` | One thread per system, several subagents in each |
| Talks to the owner | The answering page, `espalier ask`. Also `board.md`, and the `answer`, `reply`, `confirm`, `say` and `restore` commands | The project conversation; a desk thread runs those commands |
| Role calls load your Claude Code setup | Yes, unless `machine.md` turns safe mode on | Yes: a thread is a full session in the application's folder |
| Role calls load the application's `CLAUDE.md` | Yes | Yes |
| Role calls load the platform's skills and `CLAUDE.md` | Yes, when the call is given the platform's folder | No. A folder listed in settings gives a thread its files and nothing else |
| Runs when your computer is off | No | No. Its threads run on your computer, because Codex, Ollama and the state are there |
| Cost | One call per role, sized to the role | A full session per thread, plus the coordinator's turns |
| Has been run | Yes, on models, through whole applications. `RUNS.md` has them | Not at all |

## Files only Espalier and people read

`method/layout.md` has the files that roles read and write. These are the rest.

### ledger.md

Append-only, one line per event:

```
<time> | <role or owner> | <model or person> | <inputs> | <outputs> | <seconds> | <result>
```

Owner actions are logged too: when a batch was shown and when it was answered. That
gives attended time, which the pilot could not measure.

A point decided for the owner that they looked over and left as it is has a line of its
own, with the rule as it stood. Nothing is written on the point, and it is put on their
list to check again once its rule changes:

```
<time> | owner | <person> | P0009 |  | 0 | left as the overseer decided it: One unit.
```

The role that proposed a detail is named in place of the overseer. On an answer the
stand-in gave, leaving it as it is confirms it, and the line reads `left as the stand-in
answered it`.

A version the owner chose by hand, and a piece they had built again, have a line each,
with the piece in the place of the inputs: `chose walls/v1 by hand`, and `to be built
again: <their words>`. So has a verdict they gave after looking at a piece's versions,
`verdict 2: walls/v1, to be built again`, and the rubric when they write or change it.

### run.md and run.log

`run.md` is written by a persistent run, and is there only while it goes. A run that was
cut off leaves it behind: a reader checks that the process is still there.

```
RUN: going since <time>, until <a time, a build is kept, or it is stopped>
PROCESS: <its number>
STATE: working | resting since <time>
WHY: <why it rests>
WAITING ON: <a tool that cannot be called, a call in another console, or what is held up until the owner answers>
BESIDES: <what is the owner's to look at and holds nothing up>
GAVE UP: <role> <target> [<model>] | <why its last try came to nothing>
```

`run.log` is added to by each persistent run.

`.pause` pauses the persistent run that is going. `UNTIL: <time>` says until when, and `BY:`
who asked. Until then the run starts only the roles that deal with the owner's own answers.
It takes the file away when that time has come, when it ends, and when a new one begins.
Taken away sooner, the run goes on.

`.build` is there while a person has asked for a new build of the whole application.
`SINCE: <build>` names the build that was the latest kept one then, and `BY:` who asked and
when. While it is there every run assembles the application as a run with `--publish` does.
It is taken away when a later build is kept, when nothing is left that a new build would
change, and when the person takes the asking back.

A `new build` line in `roles.md` has a full run ask in the same way, as `the setting`:
`when quiet`, as soon as a piece has been built again since the kept build; `every <n>h`
or `every <n>m`, that long after the kept build was assembled; `at <hh:mm>`, when that
time of day has come since. The time is counted from the later of when the kept build was
assembled and when a new one was last asked for after it, which the kept build's record
says on its `NEW BUILD ASKED` line. A run that is paused, or that runs only some roles,
does not ask.

### tries.md

`COUNTED FROM: <time>`, `AFTER CALL: <number>` and `BECAUSE: <why>`. A call that came to
nothing twice is not started again by itself. Tries up to the call of that number are not
counted. It is written when a person asks for everything that gave up to be tried again,
and when the work goes to a branch of its own.

### board.md

Generated from the other files and never edited by hand. It leads with any change to what a
system offers that is still open, and then the build to try: the assembled version that was
kept or accepted last. Then it lists the issues that wait for the owner, the issues being weighed, fixed and kept for later,
points waiting on each role, held flags, requests waiting on the maintainer, and pieces
by state. A request has one line here, with where it applies; its items are in
`requests.md`. The Project's coordinator reads it. The scheduler's dashboard displays it.

### requests.md

Generated from `requests/` and never edited by hand: every open request in full, in one
file that can be handed to whoever makes the changes in the platform. Requests a piece
waits on come first, then those only an issue waits on, each with the issues named.
Then what documents and source disagree on, grouped by which of
the two is believed wrong. Last, the defects and missing things that were found while
the platform was read and that nothing waits on. Each item has a number,
`R0004.2` for the second item of `R0004`. Where an item shortened a file's name and only
one file the platform tracks fits, the full path is written in its place; where several
fit, a line under the item says which it was taken to be, or that it is not clear.

`roles.md` and `owner.md` are written by a person. `REFERENCE.md` says how.

## What is deliberately not here

- No pass or fail file per task. Evidence comes from comparing versions and from running
  the assembled application.
- No state that only a conversation knows.

## Where to find why

The choices in `archive/choices.md`, by subject. Read the ones on a subject before
changing it, and add a new one there with its reason.

| Subject | Choices |
|---|---|
| What a role call is, what it may write, tries, broken calls | 1, 6, 9-12, 22, 45, 50, 56, 67-70, 81, 97, 112, 159, 167 |
| What a call leaves behind, and what is removed | 199-202 |
| Tools, models, limits, effort, local models | 68, 71, 80, 85, 86, 88, 101, 122, 123, 164, 184, 188, 191 |
| The platform, its pack and requests to it | 8, 13-19, 49, 51, 61, 63-65, 77, 126, 161, 168, 182, 183 |
| The frame, what is asked, changing course | 20, 21, 28, 29, 32, 40-43, 47, 93, 95, 138 |
| Answers, pushback, collisions, the look-over | 2-5, 23, 24, 27, 30, 31, 34-39, 96, 113 |
| The stand-in, and what still reaches the owner | 132-137, 139-145, 160, 193 |
| Architecture and outfit | 57-60, 62, 73-76, 82-84, 87, 89, 91, 92, 94, 102, 119 |
| Specs, order of building, mending, versions, `src` | 7, 52-55, 66, 78, 79, 98-100, 103, 110, 120, 127-129, 131, 154, 157, 162, 192 |
| Trying, issues and triage | 72, 90, 104-106, 108, 109, 114, 121, 155, 165, 189, 192, 193, 194, 197, 202 |
| How fast, how big, how many | 115-118, 163, 166 |
| Keeping, publishing, git | 107, 130, 156, 158, 175, 177, 181, 218, 219 |
| Runs that go on by themselves | 25, 44, 111, 146-150, 153, 176, 178, 179, 190 |
| The documents themselves | 185, 186 |
| The page and the board | 26, 33, 38, 39, 46, 48, 124, 125, 151, 152, 169-174, 180, 187, 189, 192, 195, 196, 216, 217 |
| More than one person, and people elsewhere | 195-198, 209 |
| How it looks: the rubric, verdicts, the looks seat, the designer seat | 192-194, 203-208, 210 |
| How the code reads: what builders are told, the reviewer seat, the documents of a kept build | 211-215 |
| Unity: this edition, a platform of several repositories, the Unity pack, a piece as a package, Editors left open | 220-225 |
