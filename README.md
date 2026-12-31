# Espalier for Unity

This is Espalier in an edition that builds Unity games. A game made with it talks
between its parts only through events
([EventsPublisher](https://github.com/crawfis/EventsPublisher)), is divided and started as
[EndlessRunnerTemplate](https://github.com/crawfis/EndlessRunnerTemplate) is, has its
screens made as [ConsumerUI_RxGames](https://github.com/crawfis/ConsumerUI_RxGames) makes
them, and may use the effects of [UnityJuice](https://github.com/crawfis/UnityJuice). The
models build, try and photograph it through Unity's own command line, with no window.
[What is different here](#what-is-different-in-this-edition) is at the end. The rest of
this file is Espalier's own, and holds for both.

Espalier builds an application from what you say you want. It uses AI models, and it
builds on a library or framework you already have. It asks you the questions that are
yours to answer, divides the work into small pieces, has several models build and check
them, and gives you a build to try. A program on your computer decides what runs next
and keeps every decision in files beside the code.

An espalier is a fruit tree trained to grow in flat tiers along a frame, and pruned as it
grows. An application grows here the same way: tier by tier, first systems and then
pieces, on the frame of your library. It is cut back and regrown whenever an answer
changes, because building again is cheap.

## Start

You need the .NET SDK (8 or later), git, Claude Code, signed in, a Unity 6 Editor with
the `unity` command line, and the four repositories above, cloned beside this folder.
`START.md` has the whole list. Then, in this folder:

```
.\espalier.cmd          on Linux: ./espalier.sh
```

A page opens in your browser, and everything is done from it: set up an application, say
what you want, answer questions, start the work, then start each build and try it.

**Or have Claude Code do the first part.** Open it in the folder you cloned, and paste:

> I want to build a new application with Espalier, which is this folder. Read README.md
> and the first two parts of START.md. Check that this computer has what they list, run
> `espalier selfcheck`, and tell me what is missing. Then open Espalier's page in a console
> window of its own, so that it stays open when you are done. I will set up the application
> and answer its questions on that page, so do neither for me, and change no files here.

`START.md` has a second prompt, for a project you already have.

## Tenets

The method rests on these. Under each is the trouble it answers: something today's models
do when they are left to build an application by themselves.

**The person**

1. **No answer is final, whoever gave it.** You need not be an expert, and an expert's
   answer is treated the same way. It is said back to you in other words, questioned where
   it conflicts with something, and can be changed at any time.  
   *The trouble:* a model agrees with what it is told, and builds on a misunderstanding
   without showing it. In our first run, 43 of 61 answers were said back with something
   added that the person had never said.
2. **A question must make sense by itself.** You have not seen the work it came from. So
   each one uses plain words, gives a concrete case, and offers lettered choices with what
   follows from each.  
   *The trouble:* a model asks from the middle of its own work, in names it made up.
3. **Your attention is the scarcest thing there is.** You are asked only what changes the
   shape of the application. Smaller things are decided, built on, and listed so that you
   can change them.  
   *The trouble:* a model asks about everything, or it asks nothing and does not say what
   it assumed.
4. **Each question goes to whoever can answer it.** An application has *seats*, such as
   owner, technical lead and database designer. A person or a model holds each one, and
   the page lists the questions by seat.  
   *The trouble:* a model asks whoever is typing, so the person who knows what the
   application is for is asked to pick a database.
5. **You may change course at any time.** What you said earlier then holds only where the
   new direction rests on it. The rest is set aside, not deleted.  
   *The trouble:* in a long conversation the old wishes and the new ones mix, and a model
   goes on following both.

**Cost**

6. **Treat writing code as free.** It is not yet, but it is getting there fast. So
   anything can be built again when an answer changes, and nothing is kept only because it
   exists.  
   *The trouble:* a model patches what is there, as people do when code is costly, even
   where building that part again would be better.
7. **After the first questions, nothing waits for a person.** The first questions are who
   uses the application, what goes in and out of it, and a few walk-throughs. After that,
   work goes on with a proposed answer, and is built again if yours is different.  
   *The trouble:* an assistant that stops at each question is only as fast as you are. One
   that never stops hides its guesses.
8. **A small model can build a small piece.** The strongest models are for understanding
   what is wanted and dividing it up. A piece that is small enough, and well described,
   can be written by a small model, even one on your own computer.  
   *The trouble:* the more a model has to keep in mind at once, the worse its work gets.

**Dividing the work**

9. **Divide into systems first, then into pieces.** The application becomes a few systems
   with clear borders between them. Each is divided further, down to a *mini-spec*: a
   short description of one piece that names the library functions it uses.  
   *The trouble:* a whole application is more than a model can keep in view. Built file by
   file, its overall shape is whatever comes out.
10. **Do not finish one feature through the whole application first.** That is called a
    vertical slice: one path from the screen to the data, complete before the next is
    begun. It fixes how all the parts talk to each other around the first feature, before
    any other way was looked at.  
    *The trouble:* this is what a model does when it is told to build an app, and every
    later feature is bent to fit the first.
11. **Do not start from a minimal product.** A minimal first version (an MVP) saves
    building, which is no longer the cost (6). It also fixes the design around the first
    thing that works. Here, a finished build has every system in it.  
    *The trouble:* the quick first version a model makes is seldom replaced. It becomes
    the design.
12. **Choose late, and from several.** Where there is a real choice, several versions are
    built, by different models, and run on the same inputs. What they did decides.  
    *The trouble:* a model gives you its first idea and defends it. Ask again and you get
    another first idea, with nothing to compare the two by.
13. **An interface says only what has to be the same.** All versions of a piece must be
    usable in the same way. They need not behave alike: an exact method and an
    approximate one are both allowed.  
    *The trouble:* a model writes the details of its first solution into the interface,
    and that rules out every other one.

**The platform:** the library, framework or engine your application is built on

14. **Know the platform before designing on it.** Espalier reads it through once and
    writes an index of what each part is for. Each need of your application is looked up
    there before anything is designed.  
    *The trouble:* a model does not know your library. It calls functions that do not
    exist, and never learns of the ones that do.
15. **Writing again what the platform already has is a fault,** even where it looks like
    the quicker way. Where a plan and the platform disagree, correct the plan first, then
    adapt the piece, and only then change the platform, in its own source.  
    *The trouble:* writing a function is easier for a model than finding one, so near
    copies pile up.
16. **A known fault is called a fault and fixed.** It is changed at the place where it is
    wrong, and not worked around.  
    *The trouble:* left alone, a model keeps the old behavior to be safe, adds a special
    case beside it, and mentions it in a comment at most.

**Staying in control**

17. **Small pieces, in place of a contract for every task.** One way to control models is
    to write down for each task what must be true, and the tests that must pass before it
    goes on. That takes thousands of files, and you would have to know what to test before
    the work is understood. Here control comes from how little each call has to do and what
    it is shown. The program that runs the models never passes or fails their work.  
    *The trouble:* a model that is given a test works to pass the test, which is not the
    same as doing what was wanted.
18. **No model's word is taken alone.** Models from different companies write, question
    and check each other's work. Where they disagree is what is worth asking a person.  
    *The trouble:* a model tends to find its own work right, and models of one family tend
    to make the same mistakes.
19. **Everything that is known is in files.** Decisions, descriptions and results are kept
    with the application and its code. Each call starts fresh and reads what it needs. A
    run never writes to Espalier's own folder.  
    *The trouble:* a model remembers nothing from one session to the next, and in a long
    one the early decisions are lost.
20. **Nothing here assumes your library or your language.** What is particular to a
    platform is kept in a folder of its own, called its *pack*, and every application on
    that platform shares it. This edition makes one exception, and says so: it assumes
    Unity. What is particular to the libraries a game is built on is still in the pack.  
    *The trouble:* instructions written for one project mislead a model in the next one.
21. **Espalier's own rules are treated like anything else it builds.** None of them is
    final (1). A rule is added or changed because a run on a real application showed that
    something went wrong. It is written down with that reason, and is replaced when a
    later run shows something better. For example, changing one sentence of a design once
    had a whole application built and tried again, 45 minutes for not one changed line of
    code. There is now a rule against that, number 162 in `archive\choices.md`. People
    make these changes. Espalier does not rewrite itself.  
    *The trouble:* advice on working with models is mostly opinion, and is out of date
    with the next model. A rule that has its reason beside it can be checked again, and
    dropped.
22. **How fast, how big and how many are aims, not promises.** Many are left open until
    someone cares. You are not asked for a number of seconds. You are asked what the
    application should do when something takes long, and that answer is kept until a
    measurement calls for it.  
    *The trouble:* a model turns "quick" into "within a few seconds", and everything is
    then tested against a limit that nobody set. In one build, 9 of 22 faults were against
    a sentence like that.
23. **Versions matter when a build is published, not while it is made.** Until then every
    piece uses the others as they are now. If a change in one breaks another, that is
    something to fix in the other, and no reason to keep the old one. When a build is
    kept, a git commit records exactly what is in it. Several versions built to be
    compared (12) are a choice, and something else.  
    *The trouble:* to break nothing, a model leaves the old version beside the new one,
    and soon nobody knows which is used.

The method behind this is set-based structured design. Dividing into systems, pieces and
mini-specs comes from Yourdon and DeMarco's structured analysis. Building several versions
and narrowing them by evidence comes from Toyota's set-based concurrent engineering. It is
not waterfall, since nothing is frozen and nothing waits on an answer. It is not agile,
since it works across all systems at once and not feature by feature.

**Where it stands.** Several applications have been taken from a description to a finished
build on real models, all with one owner and on one platform. One on a second platform is
being built. The last two finished had the same description. One had the owner answering, and
the other asked nobody, and each had a build ready in under three hours. Not yet done: a whole
application by someone new to Espalier, from the page's start to a build they tried. Choosing
from several versions (12) has so far been done only for the smallest pieces. `RUNS.md` has
the main results and what went wrong.

## How it works

Four things are kept apart: Espalier itself, which no run ever writes to; an application,
with its state and its code; a pack, which holds what one platform provides; and the
platform. An application goes through these steps:

| Step | Role | What it leaves |
|---|---|---|
| 1. Read the platform, once | cataloger | The pack: the platform's parts, an index of what each offers by purpose, and a vocabulary |
| 2. Say what is being built | framer | The frame: what it is and why, in about 600 words, and the first questions |
| 3. Settle the questions | answer-writer, pushback, collision, overseer | Each answer read back, questioned, and checked against the others |
| 4. Look up each need in the platform | surveyor | The survey: what the platform already provides |
| 5. Set the shape | architect | The targets, the layers, the systems, and what each offers the others |
| 6. Choose what it is built with | outfitter | The language, the tools and the outside libraries |
| 7. Break it down | decomposer | The spec tree, from systems down to mini-specs |
| 8. Check each piece against the platform | binder | Every named use checked. Where they disagree, the spec is fixed first |
| 9. Build each mini-spec, several times where there is a choice | builder | Versions of the piece, from different models |
| 10. Compare them | comparer | Evidence, and the version that is chosen |
| 11. Try each system, then the whole | examiner | For each promise of the frame: kept, broken or not tried |
| 12. Weigh what was found | triage | What does not work is fixed now, and the rest is kept for later. A build with nothing left to fix is kept, and you are told |

Five more roles come in when they are needed. The stand-in answers what is not put to you. The
question-writer prepares a question. Follow-up and repair look after changes to the platform,
and you start a repair yourself. `method\roles\README.md` lists every role.

Nothing in this order waits on a person. A step starts as soon as the state shows it is
ready, several calls side by side, and a later step is built on what is proposed until an
answer changes it. Then what rested on that answer is marked stale and built again.

The program decides what runs next from the state files, starts each role call as its own
process, and turns the reply into state. It is the only writer of state. It does not judge
work: nothing in it passes or fails a piece. Each role's text is in `method\roles\`.

## Where to read more

This file is kept short on purpose: it is what a person, or a model, reads first.
Everything longer is in a file of its own, to be opened when it is needed.

| To | Read |
|---|---|
| Set it up and use it, or find what a message means | `START.md` |
| Use the console, publish, change who answers, or look up any detail | `REFERENCE.md` |
| See what has been run, and what it showed | `RUNS.md` |
| Say which models this computer has | **This computer** on the page. `machine.md` says what each line of it means |
| Let other people answer and try it, or use the page when you are away | **People** on the page, and `START.md` |
| Run an application on a Claude Project | `project\README.md` |

## What is different in this edition

- **The platform is given.** A game is built on Unity and four repositories, read from one
  folder. Setting up an application asks for nothing about them, and starts the pack that
  describes them from `unity\pack.md`.
- **A system is an event domain.** What one system offers another is the events it can be
  asked with and the events it tells with. Nothing else crosses from one to the next.
- **A piece is a Unity package,** with a small Unity project beside it that tries it. The
  game itself is a Unity project that names every piece. So versions of a piece can be
  built and compared side by side, and the compiler keeps a layer from reaching up.
- **Only Unity compiles and runs the code,** through the `unity` command line. Scenes and
  prefabs are made through the Editor and never written as text. A picture and a
  recording are taken from the game as it plays, and a trial plays it by publishing the
  events a player's hands would.
- **The role texts are unchanged.** What a role has to know because of Unity is in
  `method\unity\`, one short file for a role, and is put after the role's own text.

**Where this edition stands.** The program's self-check passes, and the way a piece is laid
out, compiled, tested, played, photographed and built was tried by hand in Unity 6000.6.
No game has been built with it on models yet. `archive\choices.md` has the reasons, from
number 220.

To change Espalier itself, start with `CLAUDE.md`. It says what the rest is for: `method\`,
which has how the work is run and each role's text, `run\`, which is the program, and
`archive\`, which has every choice made, with its reason, and every run in full.
