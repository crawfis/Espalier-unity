# The choices made in how the work is run

Each choice made in how Espalier runs the work, in the order it was made, with what was
seen in a run that led to it. How the work is run now is in `method/orchestration.md`.
Look here for why something is as it is, and before changing it: a rule whose reason no
longer holds can be dropped.

- Other files cite these by number, such as "rule 162". A number is never used again.
- Where a later choice replaces an earlier one, the later one says so and the earlier one
  stays as it was.
- Add a new choice at the end, with its reason. Do not add it to `method/orchestration.md`
  as well: change what that file says instead.

1. A role writes its files where it works, and the program moves them into the state.
   The program alone gives ids, sets STATE lines and decides what a role may write.
2. A point with no answer is built on at what the role that raised it proposed. Where it
   proposed nothing, it is built on at the first question writer's rule, and the order of
   the question-writer seat decides which is first.
3. An owner's answer is built on once read back, before it is confirmed.
4. A rule the two writers agree on needs one pushback, from a model that wrote neither
   brief. An owner's answer gets a pushback from every model in the seat, after it has
   been read back, on the rule as read. Only an objection sends it back.
5. The collision check reads rules that are only being built on, not just answers.
6. Two tries, then the call stops and waits for someone to start it again.
7. When there is one version, it is chosen with no comparison. When there are several,
   the comparer's first FORWARD is chosen and nobody is asked.
8. Repair is held by default.
9. A Claude Code role call loads your setup, and the skills and `CLAUDE.md` of the
   platform. It still has no Serena: PCGTools starts Serena from its own folder, and a
   role call does not start there.
10. A tool run is kept off the platform and the state by an edit rule only. A shell
    command could still write there. Native Windows has no sandbox for Claude Code to
    use.
11. On a Project, every thread starts in the application's folder, except a repair.
12. Each role call works in a folder of its own inside the application,
    `.espalier/calls/<call>/work/`, which git ignores. A builder works in the version's
    folder under the code. Neither is in Espalier or in the platform.
13. The cataloger runs from whichever application is run first on a pack, and the record
    of its calls is kept in that application. A pack keeps no call records of its own.
14. One request about documents per part read and per survey, not one per disagreement.
    It is kept in the application that found it. A second application on the same pack
    can find the same disagreement again until the first request is merged.
15. When the platform changes, the pack is brought up to date and nothing else. A spec
    that uses a member that changed is not marked stale.
16. The survey waits for the catalog. `hold: cataloger` turns that off.
17. A pack's `pack.md` is drafted by a model where it is blank, and built on at once.
    The board shows the draft as unread until someone deletes its `DRAFTED BY` line.
18. Samples are listed for what they show and are never offered as members to call.
    Logic that only a sample holds becomes a request to move it into a library.
19. What a list of parts leaves undone is said in the call's result: names that are not
    paths, and how many tracked files it placed nowhere. Nothing is held up for it.
20. The framer raises a point for each proposal the owner could want otherwise. Its
    proposal stays the rule when the briefs come in, and gives way only to an answer.
21. A frame that is written again does not have the survey made again. The board says
    the frame is the newer of the two, and someone starts the surveyor.
22. Every task for a role with file tools names `method/layout.md`.
23. The collision check and the rewriting of the frame wait until every answer given so
    far has been read back, so that each runs once for a batch of answers.
24. The collision models run one after another, not side by side, so that the second
    is shown what the first raised.
25. One scheduler at a time in an application. The answering page runs the roles that
    deal with an answer while it is open, and a second `espalier run` is refused. A page
    opened while a run is going records only, and the run takes up what it records.
26. The answering page shows one point at a time and leads with what is asked of the
    person now. Once they have answered, that is what a model asked about the answer,
    with a box for each reply; the question and the read-back are beside it or folded
    away. No box is filled in beforehand.
27. A reply is kept with the answer it is about, and the two are read back together.
    The person can reply as soon as a model has asked, before the others are done.
28. Only a point of shape is asked. The role that raises a point says which it is, and
    a detail is decided at what that role proposed. The first real run asked
    everything: 10 questions became 33, and by the fourth round the owner could not
    follow them.
29. The owner can say something about the whole application at any time, and that
    outweighs the frame and the answers before it. Only then may the framer drop a
    point. Before, there was no way to change course short of a new application.
30. An objection to a read-back goes to the answer writer, once, and not to the
    person. 22 of the first 25 objections were of that kind.
31. A person is asked once about an answer. What the models still ask or object to
    after the reply is listed as a doubt and built on.
32. Answering the read-back of what the owner said takes no model: yes settles it, and
    anything else is taken as said again.
33. On the page, a choice is a box to tick and a strike is a button, so the two cannot
    be mistaken for each other. There is one box to type in.
34. The collision check and the rewriting of the frame run one after the other. In the
    first full run they started in the same second on the same answers, and raised two
    pairs of questions that asked the same thing. The collision check goes first,
    except when the owner has said something about the whole application: then the
    frame goes first, because it may drop the answers a check would read. Nothing waits
    for a check whose tool cannot run.
35. The overseer runs when the owner asks, not on its own. It may drop a question or
    decide one, including one the owner has answered and a model sent back. It does
    not ask the owner anything except by one wider question in place of several.
36. What the overseer did is read back as one point. Yes takes no model. Anything else
    starts a second look with the owner's words, which can undo the first. The words
    are not taken as said about the whole application: there is a box for that.
37. A rule the overseer changes makes the frame stale like any other change of rule,
    so a look can be followed by a rewriting of the frame.
38. While the frame is written again for what the owner said, or the questions are
    looked over, the page asks for no answers. The questions that wait are on hold:
    dimmed, folded away, and not led to. So is a read-back that the same work will
    replace. An answer given anyway is kept. In the first run of a change of course
    the page went on showing the open questions for the eight minutes it took.
39. A read-back that waits for the owner comes before a look over the questions. The
    page offers the look once it is answered.
40. On a change of course the default is turned round. Before, an earlier answer stayed
    a rule unless the framer dropped it. Now it is set aside unless the framer keeps
    it, by naming it in the new frame or on its KEEP line. A point the framer forgets
    is then one rule fewer, shown to the owner in the read-back, and not one rule more
    that nobody sees.
41. What was set aside is not thrown away and is not asked again. The framer may bring
    it back in any rewriting, the collision check takes it as its choice, and the
    overseer settles an open question at it.
42. What the owner now wants replaces what they wanted before, even where they had
    said yes to the earlier read-back. Two such statements were otherwise both rules.
43. An answer the framer brings back does not make the frame stale: the frame was just
    written with it.
44. While calls are running, the scheduler looks every two seconds for what has become
    ready. It used to look only when a call ended, so two answers given during a
    twelve-minute rewriting of the frame were not read back until it was over.
45. A call that its run left as running is marked as stopped by the next run. Without
    that the record said "running" for good, and the page would have gone on counting
    its minutes. A call opened with `espalier begin` for someone else to hand in is
    not a call a run launched, and is left as it is.
46. The program says when it is older than its own source, on every command and on
    the page. The launcher builds it once, and the role texts are read at each call,
    so after a change to both an open page ran the newer roles on the older program:
    the framer was told of a line of its reply that the program did not read.
47. A length given in a role's text is a goal, not a limit. Nothing checks it, and a
    role is not to spend effort cutting to it. In one rewriting of the frame, which ran
    for twelve minutes, the framer had a draft of 1,036 words and was cutting it to fit
    600.
48. What is read first is kept short. `README.md` holds what Espalier is and its tenets.
    The steps for using it are in `START.md` and the record of runs in `RUNS.md`, each
    opened when it is needed, so that neither a person nor a model has to take in all
    of it to begin. For the same reason `method/layout.md`, which every role call
    opens, holds only the layout as it is, and the record of its changes is in
    `archive/layout-changes.md`.
49. Requests are handed over in one file. The board gives each request one line, and
    `requests.md` holds every open one in full, ordered by what is waited on. The
    program does not judge a request. It only writes a shortened file name in full
    where one tracked file fits, and says so where that is not clear. Sixty-three
    requests would otherwise have been sixty-three repair calls, each started by hand.
50. A call that another process has running is not started a second time. Its record
    names the process that launched it, so a run, the page and a call by hand can each
    see it, and the check is made under the application's lock when the call is opened.
    A run used to know only its own calls: with one system's breakdown started by hand,
    a run started beside it would have started that system again.
51. A piece waits on a request however the request names it: by its path, or with
    `tree/` before it. The first binder to raise a request that a piece waits on wrote
    the second form, the program read only the first, and the piece's builder was
    listed as ready.
52. A stale spec is read before it is written. Its task shows, for each piece it uses,
    what that piece offered when the spec was last written and what it offers now, taken
    from the record of calls. If nothing in the spec depends on the change the
    decomposer says that it stands, and the spec keeps its text and its binding. The
    task used to say only that an offer had changed and to write the spec again, so
    every change of a sentence in one offer cost a rewriting of each spec that used it,
    and each rewriting was likely to change another offer. The cap of three rewritings
    was the only thing that would have ended it.
53. The pack says how an application on the platform is written and built, and the
    builder and the comparer are given it. The first piece built on a model came back in
    a language the platform does not use: nothing the builder was given named one.
54. A piece is built after the pieces it uses, against their code. A builder without
    tools is given that code in its task. The first piece built made up its own form for
    what a piece it used would hand it, because that piece was not built, and half the
    pieces use that one. Building is mostly one layer at a time as a result. Writing
    each piece's signatures first, so that everything could be built side by side, was
    the other way, and was left for when the order proves too slow.
55. A version from a model without tools is built and run by the comparer before it can
    be chosen. Such a model writes code it cannot run, and a piece that asked for one
    version was marked chosen with code nobody had run.
56. A flag and a point may be given the same number. The builder's text showed `NEW-1`
    for both, a model did as it showed, and the point was refused.
57. What the application is built with is chosen at framing, by a role of its own, and
    written in `outfit.md`: its language, its tools and what it takes from outside the
    platform. It starts from what the pack says and is written again once the survey
    shows what the platform lacks. The pack can only say what the platform's own
    samples use. It cannot say what this application should use, and it was the only
    place a language was named.
58. Each choice in the outfit is a point for a `tech-lead` seat, which falls to the
    owner where nobody holds it and can be given to a model. An owner who is not a
    programmer is then not asked which test tool to use. A choice the platform settles
    is a detail, built on as proposed.
59. The breakdown waits for the outfit to be written with the survey in hand, and
    nothing is built before it. A piece that a library from outside will meet is
    specified as using it, and is not planned as something to write.
60. A rewritten outfit rebuilds what was built only when it no longer names something it
    named, and the role says so on a `REPLACED` line. Comparing the two texts would
    rebuild everything whenever a sentence was reworded.
61. A binding records the commit it was checked at and names the platform's files it
    read. When the platform moves and the catalog has caught up, a piece is bound again
    only if its binding names a file that changed, and the binder is told which. The
    catalog was brought up to date at a new commit and no spec was touched, so a piece
    could stay bound to a member that had since changed under it.
62. The outfit adds nothing to the pack and the frame without asking. What it proposes
    beyond them is a question, never a detail, and it proposes no test tool the pack
    does not name. On its first run the role added a test project to every version of
    every piece, where the pack asks for an example that is run, and decided it as a
    detail because the platform settles which test tool is used. Its form for the
    outfit had a line for a test tool, which asked for one.
63. The maintainer can say how a request is to be met, and repair is given their words:
    `espalier request <request> say "<words>"`. A request could only be merged or
    declined. One request asked for a new member beside a faulty one, because changing
    the faulty one would change every seeded result that rests on it. The maintainer
    agreed, and repair's own text says to change the existing member and add none.
64. A task that names the platform says that the platform is what its version control
    tracks, and that a folder it ignores is not. The first repair kept its branch in a
    checkout inside the platform's folder, as the platform's rules have it, so the
    folder held a second copy of the source with a member not yet in the platform.
65. Repair stops at a commit on its branch where the platform's rules let it push only
    when asked, and says what is left for the maintainer. Its text had told it to open
    the change for review, and the platform's rules had told it not to without asking.
66. When the comparer sends no version forward and raises no question, every version
    had a fault: they are set aside and the piece is built again by the next model in
    turn, which is given the evidence. After two such rounds it waits for the owner. A
    piece whose only version did not compile had been left compared, with nothing chosen
    and nothing to do next, and everything that used it waited.
67. A FORWARD line is read whether it names a version or the folder its code is in, and
    a comparison left with nothing chosen is read again from its reply. The first real
    comparison named the folder, and its choice was lost.
68. A version that a model twice gives nothing usable for goes to the next model in the
    seat. The local model returned an empty reply twice for one leaf, after nine minutes
    each time, and the leaf stopped there.
69. A reply that lacks what its role must end with is not applied in part: no file it
    wrote is kept. A comparison came back without its last lines after a command it ran
    never ended. The question it had written stayed in the state, and the second try
    wrote the same question again.
70. A point written without its `ABOUT` line is given its first sentence as the
    question. Both of those points had none, so the page had a question to show for
    neither.
71. The models of the builder seat take turns from a different place for each piece.
    A piece that asks for one version always went to the model the seat lists first: in
    the first build on models that was 31 builds to 2.
72. Once the application is assembled, an examiner tries it as a whole against the
    frame, once for each assembled version, and says which piece a fault is in. Nothing
    is built again from what it finds and nothing waits on it: the evidence and the
    questions it raises are for the owner. In the first build on models every piece was
    chosen, each on its own example, and nothing had run the whole against what was
    asked for.
73. When the pack's notes are newer than the outfit, a note says the two may disagree
    and how to choose again. A line added to the pack on how an example is run
    contradicted the outfit written before it, and a builder was given both.
74. An architect sets the layers, the systems in each and what each system offers the
    others, after the survey and the outfit and before the breakdown, which then works
    inside them. In the first build on models the decomposer named the systems in one
    call and was told to keep what they offer loose, in words. No layer was named, no
    interface was written down before the builders wrote one, and the builders'
    guesses about each other's pieces were 73 held flags.
75. An interface that could take more than one form is a question, and the system is
    built once for each form and the versions compared, as versions of a leaf are. What
    uses the system is built once one is chosen. No new mechanism: the system's spec
    asks for a version of each form. Alternative specs for a whole system were not
    used, because an alternative spec has only ever been a different mini-spec for one
    piece.
76. An application broken down before it had an architecture is not given one unasked,
    since every spec at its top would be read again. Someone starts it, and then they
    are.
77. When the platform moves, an open request that names a file that changed is looked at
    again, by a role that only reads. Items the platform now meets are taken off it, and
    a request met in full is closed as a merged one is, with the commit. A request none
    of whose files changed is left standing, with no call. One with no commit on record
    is looked at once. In the first build on models 100 requests stayed open while the
    platform was changed twice to meet them, and reading the catalog again raised 33
    more and closed none.
78. The owner can choose a version by hand: `espalier choose <piece> <version>`. The
    piece above it and every piece that uses it are built again, since they were built
    on the other. A piece the comparer had left with nothing chosen could only wait.
79. The comparer is given the versions from a different place for each piece, and is
    told the order means nothing. Where two versions both went forward it had named the
    first one first, five times of five.
80. A note says when a model on a builder seat has been given three builds or more and
    none of them is in use. Taking it off the seat is the owner's to do. A local model
    was given four builds in one run, and nothing it wrote was kept.
81. A task for a model with tools says that nothing is typed to a command it runs. A
    comparison ran a command that waited for input, and waited 771 seconds.
82. The architecture is also written for a person, as one page: what it says in short,
    and a diagram drawn by the program from the architecture's own lines, in the manner
    of a data flow diagram. The first architecture written was 5,465 words of signatures,
    which the roles need and a person will not read.
83. The architect gives the other shapes the application could take, each with its own
    diagram, and the choice between them is a question. The first architecture gave one
    shape and no interface in more than one form.
84. A version is built again when a piece it uses, or a piece under it, has a chosen
    version written after it. Its spec and its binding are left as they are. After an
    architecture was written for an application already built, the pieces whose specs
    changed were rebuilt and the pieces that used them were left standing, with code
    that still referred to the versions set aside. All 40 pieces were chosen and the
    application did not build, which the examiner found. The rule goes by the time
    each version's file was written. Since rule 127 it holds only for a version that
    refers to numbered versions, as every version built before then does, until its
    piece's code is put in `src`.
85. A Claude model is asked for an effort where `machine.md` gives one, for all of them
    or by name. With none given, two models at the same default effort did very
    different amounts of work on the same framing: one thought nine times as long.
86. Choices a model letters A. and B., or a) and b), are written (a) and (b). One model
    lettered every choice of ten questions that way, and the answering page would have
    shown no boxes to tick.
87. The diagram is leveled. From outside, the application is one circle with what
    stands around it. Inside, only what passes between systems is drawn, one arrow for
    each pair and direction, and what crosses the edge is listed under it. With 31
    flows on one picture nothing could be read.
88. An effort may also be given for a role, and what is given for a role comes before
    what is given for its model. The roles that plan, the framer, the architect and the
    decomposer, are asked for more than the model's default on this machine.
89. A layer, a system, a piece and a main thing are each named in two or three whole
    words that say what it is in this application, and a word that would fit any
    application is not a name by itself. The first architectures named their layers
    form and tools, and an earlier breakdown named a piece form, which its owner read
    as a kind of window. A system or piece already built is not renamed without asking,
    since its folder would move.
90. A fault the examiner pins on a piece goes back to that piece's builders: its
    versions are set aside and it is built again with the evidence, for two
    examinations at most. A fault between two pieces, or with no piece named, is built
    again by no one and is for a person. Nothing waits on the examiner: this is what a
    builder is told, not a condition a piece must meet. In three examinations every
    fault it named was real and was placed, and with only a report nothing would have
    built the four pieces of a screen whose buttons did nothing.
91. The architect writes no code. What a system offers is said in words, and its exact
    form is whatever its chosen version has: the systems that use it are built on that
    version. The first architectures gave each interface as signatures, 42 to 92 lines
    for a system, which fixed first what the method says is loosely designed, and which
    the owner did not expect to find there.
92. The kind of program is never a detail. The outfitter gives each kind the platform
    has examples of as a choice for the owner. The first outfit made the application a
    page in a browser as a detail nobody was asked about, on a line of the pack.
93. Requirements are gathered in two steps before anything else: what the application
    must do, as walk-throughs the owner reads back, and then what it must be like, as
    six qualities. The first application was framed, broken down and built with no
    question about how work is saved. This replaces 92.
94. How the application is delivered and which architecture it follows are chosen
    after the requirements, from candidates named by their recognized names, which are
    a vocabulary and not a catalog kept here. The parts at the top come from the
    architecture chosen, and every walk-through is traced through them. The first
    outfit made the application a page in a browser as a detail. This replaces the ten
    steps of the architect, and with them 89 and 91. The same pass below the systems,
    and drawing parts that run separately, are designed and not built.
95. Tenet 7 now says that nothing waits on a person once the first requirements are
    gathered. The program does not yet hold the breakdown back for the owner's reading
    of the frame.

After the first run with nobody answering: one application taken from its description
to four examinations in a night, by a model standing in for the owner (`archive/runs.md`).

96. A settled point reaches the spec it was raised on. A spec was read again only where
    its RESTS ON line named the point, and no spec names a point raised after it was
    written. Four examinations found the same answers unbuilt, and the stand-in marked
    pieces stale by hand 21 times. A point raised on a piece is now among the rules its
    builders are given, its spec is read again when the rule changes, and what the
    examiner raised is read in from the application's spec and carried down one level
    at a time. A settled interrupt has the spec above the piece that raised it read
    again, since only that spec can write the piece whose offer must change. A detail
    decided where it was raised, and never answered, moves nothing. On that run's state,
    66 rules in force on 26 pieces were named by no spec of the piece they were raised
    on.
97. A reply is applied only if what it was given still stands. Two calls wrote one
    spec at once and a version built from the older writing was chosen; an answer read
    back while its piece was being read again was lost. A stale spec now waits for the
    stale spec above it, a version or a binding made from a spec another call has
    written since is set aside, and a reason that arrives during a reading is kept.
98. A fault found from above goes back to the piece. A comparer named a piece below as
    the one at fault and the run stopped to wait for the owner; builders reported four
    chosen pieces as broken and built round them, and one failed the first examination.
    The comparer ran the code, so its finding sends the piece back, as the examiner's
    does. A builder did not run the other piece alone, so its report sets nothing
    aside: the comparer looks at the chosen version with the report in hand.
99. The limit of three rewrites is counted for each piece that sends a spec back, not
    for the life of the spec, and overturning the guess Espalier holds writes the spec
    again. Counted for life, the limit kept a confirmed answer out of the system a
    level generator calls, and overturning its guess did nothing.
100. A version its builder did not run is not chosen unchecked. A builder that could not
     build or run says NOT RUN, and the comparer runs the version first, as it does for
     a model without tools. Of one tool's 101 versions, 29 were never built, and the
     program counted them as run because the tool has file tools.
101. A tool that cannot be called holds nothing up, and is tried again after 30
     minutes. A usage limit stopped two runs, which stood idle 4.8 of 12.2 hours.
102. The architect runs before the outfitter, which takes the targets from the
     architecture. The outfitter ran first and asked what the application is delivered
     as, so the choice of targets and of architecture did not reach anyone as the
     architect's text intends. A point the architect names the owner on stays the
     owner's. This replaces the order given in 57 and in 74.
103. A piece that is built again is mended. Its builder is given the version it
     replaces, where that code is and why it was set aside, and changes what the
     reason touches. Until now a builder was given the spec and the rules and nothing
     of what stood before, so every rebuild was a rewrite: in the first whole build
     with nobody answering, a version shared 30% of its lines with the one before it,
     and 187 of 415 replaced versions were replaced only because a piece below was
     built again with the same offer. A first build is still written from the spec, so
     the versions a spec asks for still differ. This is not run on a model yet.
104. A fault the examiner names is an issue, and sends no piece back by itself. This
     replaces 90. In that build the examiner named 22 faults. At least 9 were against
     one promise that a role had proposed and nobody had asked for, and those sent
     back the five pieces that were built most often.
105. Triage weighs every issue before anything is built again from it, on four levels:
     blocking, serious, minor, nice to have. The first two are fixed now, where a piece
     and a fix are named. The other two are kept for later. It is the place where
     issues are brought together: a finding an open issue covers is merged into it,
     issues on one piece go to its builder together, and an issue that names a piece
     with parts has that piece's spec read again. The program does not weigh anything.
     It reads what triage said. Not run on a model.
106. A blocking or serious issue with no good fix, or with no piece, waits for the
     owner, and so does one that was sent twice and is still so. The rest of the work
     goes on. This is the one thing a broken rule asks of a person, and it is asked
     with three answers: fix, later, drop. Where triage says the rule is wrong and the
     rule is the owner's, changing the rule is the fourth.
107. An assembled version is kept when it has been examined and nothing is left to fix.
     The run says so, the board leads with it, and the work goes on. The owner can
     accept a version in their own words, which marks it and stops nothing. In that
     build the first examination with no fault came at hour 27.6 of 38.1, and nothing
     said so.
108. When the work in hand is done, a run goes on through the issues kept for later,
     most serious first, a system at a time. It ends when none is left that names a
     piece and has been sent fewer than two times.
109. Each system is tried on its own by the examiner before anything is built on it,
     and a piece is built only when every system below it is settled. In that build 11
     versions in the layer of the two steps were replaced on the examiner's word, each
     after the layers above had been built on them. A system is tried again on its own
     only after its own spec is written again or an issue in it was sent to be fixed.
     What changes in it for any other reason is tried with the whole application.
110. A rule that changes under a piece that is built and chosen waits, and the changes
     that wait are taken together when the work in hand is done. In that build a spec
     was written more than once between two assemblies in 52 cases, one of them nine
     times, and 179 of 474 builds were replaced before any assembly used them.
111. `espalier stop` ends a run cleanly: it starts no new call and ends when the calls
     that are running have finished and been taken. Ctrl+C still ends the running
     calls at once.
112. A call that cannot be started at all counts as a try. Its result began "failed",
     which is how a tool that cannot be called is told, so it was started again at
     once and for ever. Found while this was built, when a role had no text yet.
113. What a pushback names on its CHANGES line is shown to the owner whatever its
     verdict, and the verdict stays as the model gave it. In that build 11 of the 70
     pushbacks that accepted an answer named a change, and the board and the page
     showed none of them.
114. A piece that triage names by the path of its spec is that piece. In the triage
     replay one issue named two specs that way, the program took neither as a piece,
     and the issue was left waiting for the owner with six faults merged into it.
115. A degree is not a promise. How fast, how large and how many are degrees. The framer
     no longer asks how fast something must be. It asks what a person sees and can do
     while something takes long, and what is done with an input larger than works
     well, which can be built and tried without a stopwatch. No role sets a time, a
     size or a count. In the two-day build the framer wrote "within a few seconds" on a
     point nobody was asked, and 9 of the 22 faults were against that sentence.
116. A degree nobody gave is left open, and "I do not care yet" is an answer. Nothing is
     built for it and nothing is measured against it. The examiner writes down what it
     saw, so the owner learns it without anyone having promised otherwise.
117. A degree the owner gave is an aim, as soft as they said it, unless their own words
     make it a limit. The examiner measures an aim and names no fault for it. A missed
     aim is one issue however often it is measured, and it keeps no build from being
     kept.
118. A point about a degree keeps its options for when the degree cannot be met, and
     none is chosen until a measure says so. Then what is tried is an option, and not
     the same degree again: triage takes one for an aim a role set, and an aim the
     owner set waits for the owner with the option triage would take beside it. Where
     two are each worth a version, the spec that decides between them is read again
     and can ask for a version of each, as in rule 75.
119. The architect is shown the options that are kept and says which ones its shape
     would rule out. Nothing is built for them. In that build, progress and a stop for
     long jobs ran through five systems, so a first build can close an option unseen.
120. When a version was built is a line on its record, and not the time of the record's
     file. Espalier writes on a record again when the version is set aside, kept,
     accepted or tried, and none of that is the version being built again. In the first
     run of rules 115 to 119 on a model, one line of what a trial saw was written on a
     system's record, and the 53 versions built on that system were set aside and
     built again for nothing.
121. When nothing more pressing is left, the most serious issue kept for later is taken
     up whatever it names, and with it the others whose pieces lie in the systems it
     names. In that run the most serious one named pieces in three systems, so it was
     never taken, and the two behind it were held back with it.
122. A builder that is given text and opens no files gets the part of the architecture
     its piece needs: its own system, the systems it may use, the layers and the
     words. 21 of the 22 builds offered to a local model in the trial application were
     longer than its context, and the whole architecture was 29 KB of a limit of 64.
123. Every builder lists what its version has to be called: its types and members, as
     the code writes them. A builder that opens no files is given that list in place
     of the code of a piece it uses, and one with tools is told where it is. A version
     with no list is given as code, as before. In those 21 builds the code of the
     pieces used was 15 to 133 KB.
124. The page has views beside the decisions: what waits on the person and what is
     going on now, what is running and what is ready, and the application's files. They
     only read. The page opens on what waits to be answered, and on what is going on when
     nothing does. In the trial application the board was 848 lines, and what came
     after the questions could be seen only there or in the files (tenet 3). While
     nothing is written of what the application is to be, the page opens on a box for
     it, and what is written there is the description, as if written in the file. Before
     this, the page of an application with no description said that nothing waited on
     the person, and why nothing ran was only on Running.
125. The page can start work. A switch has it run every role, as `espalier run` would,
     and it is off each time the page opens, so no model is called until the person
     turns it on. One ready call can be started from it, as `espalier call` starts it,
     and a run in another console can be asked to stop. Before this, going from the
     questions to the build meant closing the page, since only one scheduler runs in an
     application (rule 25).
126. Triage is shown the open requests to the platform, and an issue that nothing built
     can mend until the platform changes waits on the request that asks for the
     change. No run takes it up until the request is decided. A blocking or serious one
     waits for the owner, and so does one whose request is declined. In the first run of
     rule 121 on a model, an issue whose fix said the platform had to change first was
     sent twice: 23 calls and 160 minutes, and it was still so.
127. Each piece's chosen code is in its `src` folder, and a piece refers to the `src`
     folder of each piece it uses, not to a numbered version. When a version built beside
     `src` is chosen, Espalier copies it in once no running call can reach the piece, and
     points its references to numbered versions at `src` folders. The versions not chosen
     are set aside and the folders the piece's versions were built in are removed: git
     keeps what was committed. Rule 84 is kept for versions that refer to numbered
     versions. In the trial application one issue took 23 calls and 160 minutes: its
     piece was built twice, and then four assemblies above it were built again, which
     changed little but the versions they referred to. Its code folder held about 2,000
     numbered folders.
128. Several versions of a piece are built and compared on its first build, after its
     spec was written again, and where `src` holds a version of a different spec for it.
     Every other build is one builder changing `src` in place, which starts only when no
     running call can reach the piece, and no call that can reach it starts until it is
     done. The owner's word: overwrite the code, since git keeps it, and keep working
     until all the fixes and changes are in.
129. When a new version is put in `src`, nothing that uses it is built again. The system
     that holds it is tried again, and a piece in another system that uses it, or uses
     an assembly it is part of, is given an issue that triage weighs as any other. The
     builder says on its `CALLERS SEE` line what a piece that uses it would see
     differently. `NOTHING` raises no issue. A change raises issues in the layer above
     it in place of building that layer again.
130. Once a build of the whole application has been kept, a run does not assemble it
     again. A run with `--publish` does, after the issues kept for later, in place from
     what is in each `src` then, and examines it. Its record lists the version in each
     `src` it was made of. The board says how much has been chosen since. Where the
     application's folder is in git, a kept build is committed: the state, each `src`
     folder and `code/.gitignore`, which leaves out what a build writes and what the
     examiner and the comparer write to try the code. Tenet 23.
131. Nothing goes in `src` until `pack.md` says on its `BUILD OUTPUT` line what a build
     writes inside a piece's folder, or says `NONE`. Without it, versions stay in their
     numbered folders and pieces are built again as rule 84 says. A copy of the trial
     application that left out only `bin`, `obj` and `artifacts` filled the disk: its
     version folders held 9 GB besides those, nearly all of it written by builders
     checking their code, against tens of megabytes of source.
132. The `ask` line in `roles.md` says what still reaches a person: every point of
     shape (`shape`, the default), only the critical ones (`critical`), or none
     (`nothing`). A detail never does. Critical means a point of shape on the frame, the
     architecture, or the kind of program and its language, one a collision check or the
     overseer raised, and one with `INTERRUPT: yes`. In the trial application's overnight
     run, a session stood in for the owner on 58 points: 17 were of shape, and about 14
     would be critical.
133. The stand-in answers every point that waits for a person and that the `ask` line
     does not put to them, as the owner would. It is given `owner.md` and the owner's
     record: every answer a person gave here and in the applications `owner.md` names,
     and what they did with its own earlier answers. It says where its answer came from
     and how sure it is.
134. The stand-in's answer is read back and pushed back on as a person's is. An objection
     to it goes back to it once. Where a model still objects after its reply, or it was
     unsure, the point is put to the owner as well, unless `ask: nothing`. Its answer is
     built on meanwhile. Tenet 18: disagreement between models is what is worth a person's
     time.
135. What the stand-in says about more than its point is not taken into the description.
     Only the owner's own words are.
136. The owner's own answer replaces the stand-in's, and the point is no longer put to
     them. Confirming the stand-in's answer leaves it as theirs. Both go into the record
     the stand-in is given next time. They cannot reply to its answer, since it is not
     their own.
137. A point that waits for a person is stamped `ASKED` when it begins to. With a `wait`
     line, the stand-in answers it once it has waited that long. Without one, it waits as
     long as it takes, and is built on meanwhile.
138. A system's own breakdown waits while a walk-through traced through it waits for a
     person unanswered. The other systems go on. The owner's words: "System A shouldn't
     block System B in waiting for an answer about System A."
139. What was decided without the owner is a list for them to check: a detail decided at
     what was proposed, what the overseer decided, the stand-in's answers, and the
     guesses held. Nothing on it waits, a guess included, and it is in order of how much
     rests on each: the specs and versions that name a point, and the pieces that use
     the piece a guess was made on. Leaving one as it is is a line in the ledger with the
     rule as it stood. It decides nothing, and the point is on the list again once its
     rule changes. On the stand-in's answer it is confirming it (rule 136). In the trial
     application 220 points had been decided without the owner and 73 guesses were held.
     Specs rested on 140 of those points, and on 80 nothing did (tenets 3 and 7).
140. The stand-in decides an issue that waits for the owner where `ask: nothing` is set, or
     once it has waited longer than the `wait` line. An issue that stops work is among what
     is critical, so at `critical` and `shape` it is the owner's. A piece whose comparisons
     ran out is the owner's only at `shape`.
141. Three things are put to the owner at every setting, `nothing` too: an issue the stand-in
     had fixed once, that is still so, and that it would have fixed again; an issue the owner
     found that it would drop; and a rule the owner gave that it would change. So is a piece
     it had built again once and would build again. Without this, a fault no builder can mend
     would go round for ever with nobody told.
142. The stand-in looks over what was decided with nobody asked, at every setting: the decided
     details, and the guesses no point was opened for. It overturns one only where it goes
     against something on the owner's record, and the program checks that its FROM line names
     an entry that is there. Its own judgment overturns nothing. In the trial application's
     overnight run, a session standing in for the owner overturned about 25 details, some on
     its own judgment, and that is a choice for the owner.
143. A look is given at most 60 at a time, and none is made while nothing is on the owner's
     record. What was looked over is not looked over again until its rule changes. What the
     owner looked over and left as it is (rule 139) is theirs, and is not looked over.
144. A question the comparer raised holds its piece only until someone has answered it, and
     the stand-in's answer counts, since it is built on.
145. What the owner decides about an issue, a guess or a piece goes into the record the
     stand-in is given, beside what the stand-in had said.
     Rules 140 to 145 have been run with scripted replies only, not on a model.
146. A persistent run (`run --persist`) rests when nothing is ready, in place of ending. A
     rest makes no call and uses no model. It ends when it is asked to stop, or at the time
     or the kept build that `--until` names. In the trial application's overnight run, a
     session had started the run again nine times.
147. While it rests, a run looks every two seconds at the times of the few files that change
     when a person says something, and reads the whole state every thirty seconds, or at
     once when one of them changed. Reading a state the size of the trial application's
     every two seconds kept nearly half a processor core busy.
148. Every run reads `roles.md` again when it is saved, so that a change to who holds a
     role, or to the `ask` or `wait` line, holds from its next look. Before this it held
     from the next run, and a persistent run may go on for days.
149. A state file that cannot be read for a moment, because another program holds it, does
     not end a persistent run. It says so once and looks again.
150. A persistent run sends a notice, through the command on the `NOTIFY` line of
     `machine.md`, when something begins to wait for a person, when a build is kept, when
     nothing can run because a tool cannot be called, and when it ends on an error. Notices
     of what waits are a minute apart at the least, and what waited when it began sends
     none. The text is cut to letters, digits and plain marks, since a model wrote part of
     it and it goes on a command line. With no such line, nothing is sent.
     Rules 146 and 150 have been run on a model: a rest, an end at a time, and the notices
     of what waits and of a kept build. The rest of rules 146 to 150 has been run with
     scripted replies only.

151. The page has the pieces, the history and a search beside its other views, and whatever
     a text names that has a page is a link. They only read. A piece says where it stands
     and what holds it back, in words, and nothing there passes or fails it. The trial
     application had 64 specs, 175 folders of evidence, 1,639 calls and a ledger of 1,789
     lines, and a person could follow one from another only by opening files (tenet 3).
152. An issue that waits for the owner is on the page like a question: it is counted, led
     to, and shown with its evidence and the fix proposed. One that the stand-in decides
     (rule 140) is not counted, and the owner can still decide it. The build to try, a
     request to the platform, and the choice of a version are decided there too. Each
     button does what the command does and nothing more, and the page after it says what
     the command would have printed. Before this an issue that waited was only on the
     board, with the command to type.
153. A persistent run can be started from the page, and goes on after the page is closed.
     One run goes in an application, so the page's own run makes way: it starts no new
     call, waits for the ones it has running, and ends. When the other does not begin, the
     page says so and goes on as before. The page says what a persistent run is doing, in
     the words the board has. It has been tried on Windows with an application that had
     nothing ready, not on a model.
154. A spec written again keeps the line that says which version is in its `src` folder,
     so the version built from it is chosen in place of that one and rule 129 holds for
     it. In the first run on `src` folders the line was lost with the old spec, the next
     version passed for a first build, and three changes that callers could see raised no
     issue. A builder that says `NOTHING` and adds why has said nothing changed: one that
     did so raised three issues, which triage closed.
155. An issue that names pieces in more than one system is seen to be gone only when the
     whole application is tried, which after rule 130 is when it is published. Once its
     pieces are built, the board says that it waits for that, and not that it is being
     fixed.
156. A role leaves git alone in the application's folder: no branch, commit, stash or
     reset. Several roles work in one checkout, and Espalier commits a kept build on the
     branch it finds. In the same run a hook on the machine refused edits on the main
     branch and said to make one, and a builder did, and switched back when it was done.
     The branch is Espalier's to see to (rule 177).
157. A piece whose output holds copies of other pieces' code, such as a package or an
     installer, names them on `GATHERS: piece` lines in place of `USES`. A change in one
     of them raises no issue on it, since what to do is always the same: take the code
     again. That is done once, when the application is published. Each such piece that is
     behind is built again, those that gather it after it, and its system is tried;
     then the application is assembled. Until then the board says how many pieces it is
     behind. The parts of what it names count, and so does a change its builder said no
     caller sees, because a copy is out of date either way. The cost: a change that cannot
     be gathered is found out at publishing, not on the day.
158. An issue that waits for the whole application's trial (rule 155) does not hold back
     publishing, or the issues kept for later. Before this it did both: it counted as
     being fixed, so the trial that could close it never came.
159. A call that breaks off after it was started says so on its own record, as
     `unusable`, and is tried again. A file a role left that another program still holds
     is waited for, ten seconds at the most, before reading it is given up. In the first
     persistent run on a model, a file an examiner left was held for a moment when it was
     taken up. The call's record stayed as running, and a run counts its own running
     calls for as long as it goes on. The piece that call read was to be written in
     place, which waits for every call that reads it, so the run rested for nearly two
     hours with that fix left to do, until it was stopped and started again.
160. A point that the stand-in takes once its question is written does not wait for a
     person while the question is being written, and sends no notice. A person may still
     answer it then, and the board lists it for that. In the first persistent run on a
     model, under `ask: critical`, two notices said a point waited for the owner, and the
     stand-in answered both points within ten minutes. Under `ask: nothing` every such
     point would have sent one.
161. A repair running in another console does not hold up a run. It works in the
     platform's folder and changes nothing in the application. Before this, any call
     running elsewhere kept the run from the changes that waited and the issues kept for
     later, and a plain run then ended without a word: in the trial application, with two
     changes and ten issues waiting, beside a repair that took an hour. Another call
     still does, and a run that ends because of one now says so.
162. When the application's spec is read again for a rule and stands, and nothing it is
     made of has changed since its last build, that build is chosen again and is not
     tried again. In the trial application a change to one sentence of the architecture
     had it built and tried again, 45 minutes, for a build with no line of code changed.
     It is built again as before where the spec rests on the rule, where the examiner
     raised the point on the build, where a piece has changed, and where a person marked
     it. A piece below the application is still built again.
163. An aim that speaks of more than one thing is met only when each was measured. A trial
     that measured some of them, and saw those met, says `PART`, and an issue of that aim
     stays open. In the trial application one aim covers both simplifying a maze and
     growing a level. Trials of a system that only grows closed the issue about
     simplifying three times, and each later trial raised it again.
164. A run takes up issues kept for later in several systems at once, up to 10 issues,
     and has up to 10 calls going. This replaces the single system of 108. In the trial
     application one call ran alone for 13 of 19 hours, since a run sent one system's
     issues and waited for all of them before the next. A system's issues are still sent
     together, and a piece still waits for the systems below it to be tried.
165. A system tried before is tried again only for what changed. The examiner is told
     which pieces have other code and which sentences of the frame are different, tries
     what those can reach, and says what stands from an earlier trial. Everything is
     tried where the platform or the system's own spec has changed. The whole
     application, tried when it is published, still goes through every promise, which is
     where a fault that a short trial missed is found. An issue whose code is as it was is not
     tried again. Before this each trial went through everything, 14 minutes on average.
166. Speed is measured apart from what was promised, and seldom: an aim on the whole
     application the first time, then once in 5 assembled versions, and on any trial once
     a miss was sent to be fixed. The cost: a build that became slower may not be noticed
     for four more. A comparer times versions only where cost is what is in question. In
     the trial application runs on large inputs and timings took 3.5 of the 11.5 hours
     that examiners' and comparers' commands ran.
167. A role with tools is told to start commands that do not need each other together, not
     to wait on one while there is other work, and to build only what has changed. A
     call through Claude Code records how much of its time was the model.
168. A repair tests what its change can break. Where only documents or comments changed
     it shows that from the diff, builds once if a source file was touched, and runs only
     tests that read documents. Where code changed it runs what the platform asks for,
     once. It names a slow or unrelated failing test and does not look into it. Two
     repairs of comments and documents, in another application, had each run the
     platform's whole suite, and the slow part of it again in pieces, and were still
     testing half an hour after they started, with the change itself long committed.
169. The page is where everything starts, and `espalier` with no command opens it. Outside
     an application it sets one up, or opens one from a list this machine keeps. Before
     this a person had to run `init` with the folder of a pack, edit two files and know
     four commands before the page was of any use.
170. The page changes in place. It asks whether anything is new, and puts in only what
     differs: an opened section stays open, typed words stay, and a list stays where it
     was scrolled to. Before this the whole page was loaded again, and a person who was
     reading a section had it closed on them.
171. What a person is told of stays until they open it or put it away, and is a link to
     the thing itself. A notice of a finished build used to go away by itself, and
     could not be clicked.
172. Points, guesses and issues are listed by the seat they are for, and the next one
     shown after an answer is for the same seat (tenet 4). In one list, a person had to
     open a question to see whom it was for.
173. A person starts a build from the page. The builder of the whole application says
     how it is built, started and checked, since it has just done all three. The page
     shows those commands, and runs one only when the person presses its button. They are run
     in a copy made from the build's own commit, because the pieces are changed in place
     while the person is trying it (rule 127). A person's own commands stand before the
     builder's.
174. The frame's walk-throughs are the list a person goes through with a build. Their word
     on each is kept on the build, and one that does not work is an issue in their words
     and is weighed like any other. Nothing is decided by it: the program judges nothing.
175. The commit of a kept build holds only the application's state and code. In a project
     that was there before, whatever its owner had staged used to go into it too. Found
     by reading the program, not in a run.
176. Whether an application is being built is one switch, at the same place on every page:
     Start building, and Pause. It belongs to the application and not to the page, so
     opening or closing a page changes nothing. While nothing builds, the page works on
     the person's questions and answers, and it takes them up again by itself after a
     pause. Before this a person chose between the roles for answers, every role until the
     page is closed, and a run that outlives the page, each with a rule of its own (125,
     153), and the owner found that line confusing.
177. An application's work is never on the default branch of its repository, and the person
     has nothing to do for that. Before a call is started, a run or the page that finds the
     default branch checked out makes a branch, `espalier`, and goes on there. A branch a
     person chose is left. In one application a rule on the machine refused writes on
     `main`: 223 of 564 calls had writes refused, 92 of them produced nothing, 18 pieces of
     work gave up, and 29 more waited on those, while nothing said why. It is a branch in
     the same folder and not a worktree: most of the state is not committed until a build is
     kept, so a new worktree would be without it, and folders are recorded with their whole
     paths.
178. Work that gave up says so where the person looks, with why, and one button tries all of
     it again. That a tool did not allow a call to write is on the call's record and is
     given as the reason, since the reply seldom names it. When a run has nothing left but
     such work it says that it is stuck, and sends one notice.
179. Starting to build asks who decides while the person is away, and it can be changed while
     it goes. Letting it build by itself had been taken to mean that it also decides, and it
     did not: the setting was a line in `roles.md` that nothing on the page named.
180. A thing is said to be worked on only while a call is running on it, and to wait for a
     person only where something is held up until they answer. What is next in line is said
     to be not started. Before this the page listed seven issues as being fixed while
     nothing ran, and said that it waited for nine answers that were built on already.
181. The first commit of an application takes in the record of every call as one pack. git
     writes each new file by itself otherwise, which took a tenth of a second for each on
     one machine: 6,800 files there, against a limit of two minutes, after which the
     repository would have been left locked. The commit now has half an hour. The folders
     are still written one by one, so a first commit can take some minutes.
182. A piece that other pieces use is laid out as the platform's own libraries are, and only
     what a person starts, or a piece's small example, is a program. The cataloger writes both
     down, with what the libraries can run on and which members a kind of program cannot use.
     It had been told to take the layout from the samples. On a platform whose samples are all
     console programs, every piece was made one, and a web page could refer to none of them.
183. What the examiner finds wrong is written so that it makes sense by itself, and says whose
     thing is wrong: a piece's, or the platform's. Where the cause is in the platform and no
     open request covers it, the examiner writes the request. One fault of a platform was
     known to three roles and asked for by none.
184. A Codex call whose turn ended in an error is the tool failing, and nothing it said or
     left is used. What it said last, before it met its limit, had been taken as its reply and
     counted as one of the two tries.
185. When the frame is written again, each statement is kept to a sentence or two, and what
     has gathered in it is cut back to its point. One frame went from 1,500 words to 5,200 in
     ten rewritings, against an aim of 600, and most roles read it.
186. A file that every call opens holds only what a call needs. `method/layout.md` had grown
     to 60 KB, with how the work is run and why. That is now in `method/orchestration.md`
     and here. For the same reason `START.md` holds what a person needs to begin,
     `REFERENCE.md` the rest, and `RUNS.md` the main results. The full records are in
     `archive/`, and nobody has to read those to use Espalier.
187. The board leads with a change to what a system offers only while it is open. One decided
     as a detail is listed with the rest of what was decided. A board had begun with 13 of
     them, none waiting on anyone.
188. A path in `machine.md` that is not on this computer is not the end of the tool: it is
     looked for by its usual name, and `~` stands for the person's own folder. The file goes
     with Espalier to everyone who clones it.
189. Something that moves is recorded, and the page plays the recording. A recording is a folder
     of numbered pictures, which a model can open one by one and a page can play with no tool
     to make a film, or one file of moving pictures where a tool already there writes one. The
     examiner and the comparer make them and say what moved. Neither says whether it looks or
     feels good: a person is shown the recording. In one application the owner asked for
     "visuals and juice". The piece that holds the sparks and the shaking was written to "feel
     good", was built once with numbers one builder picked, and was tried by counting sparks
     in still pictures, with sound "counted as sources started, not heard". Nobody saw
     anything move, and the owner had nothing to watch.
190. Building can be paused until a time, and then goes on by itself. The run that is going
     stays and waits, in place of ending and being started again by something else: nothing
     has to be open or set up for it to go on, and a computer that slept past the time goes
     on when it wakes. Until then it starts what deals with the owner's own answers and
     nothing else, as the page does while nothing is being built. The stand-in is not one of
     those roles. A pause with no time ends the run, as before. The owner asked for a pause
     with a time to go on at.
191. What a computer has is kept on that computer, and Espalier works it out. `machine.md` goes
     to everyone who clones Espalier, and it named one person's paths and a script only they
     have. The page looks at which tools are installed, signed in and within their quota, and
     suggests who holds each seat. The person changes what they like, and nothing is kept
     before they save it. Their file is read in place of Espalier's own, whole, so that one
     file says how things are. Two things follow from that. Espalier's own may change
     afterwards, so every command says when it has. And a name that is no model is taken for
     a person, for whom work would wait, so every model stays listed, also where its tool is
     not here, and one that only Espalier's own lists still counts. An application keeps its
     seats until its owner asks for the new ones. Looking calls no model: a line is sent to
     each only at a button, since it uses the person's plans. Ollama is not asked what it
     has, because its program starts its server whatever it is asked: its folder is read. The
     seats that question an answer, and the builder's, get a second company's model where
     there is one, so that they do not all see the same things. The owner asked for a first
     setup that works out the machine and the roles from what is installed and what it can
     reach.
192. How the application looks is said by its owner, in three places. A rubric names the
     qualities they want (`rubric.md`), and each role that builds or tries what a person sees
     is given it. The page puts the pictures and recordings of a piece's versions side by
     side. The owner's verdict is kept in their own words beside the piece (`verdicts.md`):
     it chooses a version or has the piece built again, and its next builder is given every
     verdict. No role scores against the rubric and none ranks versions by how they look.
     Espalier judges no work, and a model's taste is what filled the gap before. A quality is
     therefore no promise, and no fault is named for one. Nothing waits for a verdict: a
     piece is built on as it was chosen, and the owner overturns that when they look. The
     comparer no longer raises a point where versions look different. Such a point is a
     detail, a detail is decided and never asked, and so the owner did not see it. A piece
     that decides a look is built in two or three versions. In one application the piece
     that held the effects was built once, with a table its builder marked "a matter of
     taste: change it here", no point asked about color or style, and the owner had nowhere
     to say what they wanted. The three parts are the owner's own way of settling design
     work in other repositories, where a rubric, one page with the versions beside each
     other, and a verdict in their words were already used. There a model also scores each
     version against the rubric. That part was left out.
193. A model may hold a seat of its own, `looks`, and then gives the verdict in the owner's
     place. It is called for each chosen piece with pictures or recordings that nobody gave a
     verdict on, is given the rubric and each picture by its path, and says for each quality
     what the pictures show. The version it picks is chosen as if by hand. A piece with no
     parts is built again from what it says, once. A second time, and anything it would
     change in a piece made of others, is kept in words for the owner. Its verdict is marked
     as a model's, the page lists what only a model looked at apart from what the owner
     looked at, and the owner's own verdict stands above it. Nobody holds the seat unless
     `roles.md` says so, and no model is suggested for it: this is a trial, and choice 192
     stands for every application without the line. The owner asked for looks to be given
     to one model "for now to see how it does", after 192 had left every verdict to them.
     Once is the stand-in's limit for building a piece again, taken over here so that a
     model's taste cannot keep a piece going round. It does not raise issues: what it says
     of the whole application changes nothing by itself.
194. A file a role leaves beside its evidence that is not text is stored byte for byte. The
     program took up everything a role left as text: it read each file, put it in the
     reply, and wrote it again. A picture read that way no longer opens, and it cannot be
     put right afterwards. The first application with a screen showed it: every one of its
     828 stored pictures and recordings was damaged, the owner's page showed none of them,
     and the model in the looks seat judged four pieces without seeing them and went
     looking for the originals in the working folders for the rest. Now the bytes are kept
     in the call's folder under `out/`, and the reply holds a line that says where. This
     is done only under `evidence/`, and only for a file that is not UTF-8 or holds a zero
     byte: a state file is always text, and a log that is UTF-16 is still read as text.
195. The page has a second address for people who are not at the computer it runs on, and
     nobody is answered there without a link of their own. The page's own address still
     answers that computer only, and now also turns away a request that a program passed on
     from elsewhere. The page was written for one person at one computer: it asks nobody
     who they are, and it can type commands into the computer. Making that address
     reachable would hand all of it to whoever reached it. Three other ways were looked at.
     Each person could run a page of their own on a copy of the application, with git
     carrying the state between them: but the program is the only writer of state, two
     writers end in conflicts inside state files, and an answer would wait for a push and a
     pull. The state could go to a service on the internet: that is a second page to keep,
     and somewhere else for the state to live. One person can already reach their own
     computer through Claude, which helps nobody else. A second address keeps one program,
     one writer and one page. How it is made reachable is left to a program of the owner's
     choosing, because Espalier has no packages, holds no certificates and no accounts, and
     the choice between a private network and an open address is theirs. The second address
     therefore answers on the computer only as well, in plain `http`. The page's own
     address turns away what was passed on because a tunnel pointed at the wrong port would
     open everything, and one of the programs looked at replaces the name the page is asked
     for with `localhost`, so that the old check of the name alone would have let it
     through. A connection passed on unmarked cannot be told apart, and `REFERENCE.md` says
     so. Somebody who is not let in is answered from the first lines of what they send, and
     the rest is not read. No more than 64 requests from elsewhere are dealt with at once.
     The owner asked for the page "working remotely and possibly multiple people providing
     feedback".
196. Who someone is comes from their link, and what they may do comes from the seat they
     hold. A link ends in 32 characters drawn at random, and is made, shown and taken back
     only at the computer. `roles.md` already says whose each question is, so no second
     list of rights is kept that could drift from it. One table of the actions decides both
     what is taken from a person and which forms they are shown as theirs. An action that
     is not in it is closed to everyone elsewhere, so that one added later stays closed
     until someone lists it. An id that a form sends is a letter and digits, and a path
     made from a name never leaves the application's state: before, the id of a request was
     put into a path as it came, which nobody at the computer had a reason to misuse. What
     types commands into the computer (the command lines a build is started with, the
     machine file, setting up or opening an application) and what says who has which power
     (the seats, the links) is taken from nobody elsewhere, not even an owner, since a link
     can be passed on or copied. That closes the direct way only. Every role works with
     tools on the owner's computer, so whoever directs the work reaches that computer
     through what the roles are told. A seat, or an owner's link, is therefore for someone
     the owner would let direct the work at the computer, and the page says so. Each
     person's forms carry a mark of their own, worked out from their key, and the page at
     the computer keeps its own: otherwise someone let in could have a form sent to the
     page at the computer from another site, in its owner's name. What the page said last
     is kept for each person, so that what it says at the computer is not read elsewhere.
     The links are kept on the owner's computer and outside the application, whose folder
     goes into git. They are kept as they are and not as a mark of them, so that the owner
     can read a link out again when the address changes, as it does each time with a tunnel
     that needs no account: whoever can read that file can already do everything at the
     computer. The list goes by the application's folder and by how its history begins, so
     that another application made in the same folder later has none of its links. No
     count is kept of keys that are nobody's: a key cannot be found by trying, and a count
     would let a stranger keep everyone out. What is not someone's to do is still shown to
     them, greyed, because they may read all of it and the texts on the page are written to
     whoever answers.
197. What someone who is not an owner writes down in their own words is a report. Nothing
     waits on it, and no role is given it, until an owner takes it up or drops it. As first
     built, an issue from anyone let in was recorded as the owner's own, so that no model
     would drop what a person saw. A review of that showed what it meant. Triage is given
     every issue that is to be weighed, a builder is given every issue it is to fix, and
     every role works with tools on the owner's computer. An owner's issue cannot be
     dropped by a model. So the words of someone the owner had given no say in the work,
     or of whoever came by that person's link, would have been put before those roles as
     the owner's. Now such an issue is `reported`. It keeps no build from being kept, the
     stand-in does not decide it, the board and a notice name who wrote it and not what,
     and one that an owner drops is left off the owner's record, which the stand-in is
     given. Once an owner takes it up it counts as the owner's own, and the roles are told
     that someone else wrote it. Tenet 7 holds: nothing waits on a report, and it asks only
     for the owner's eye. Someone who is to have issues weighed without that is named as an
     owner. How a walk-through went is said by anyone let in, under their own name, and
     what several people say of one walk-through is kept side by side on the build: before,
     the last word took the place of the one before, whoever had given it. The words of
     someone who is not an owner go on their report and not on the build's record, because
     roles are given that record.
198. A notice of what waits says by name whom it waits for, where that is not the owner. The
     notice still goes where the `NOTIFY` line sends it, to the owner alone: the line is one
     command on the owner's computer. With a seat held by someone else, "waits for you" was
     no longer true of everything it was said of.
199. What a role call makes on the way to its result is removed when the call ends. On
     2026-12-25 the first web application filled the disk of the computer it was built on.
     About 113 GB had gathered, most of it in one day: some 72 GB were the profiles of 1,250
     browsers that roles had opened to look at a page, 35 to 70 MB each time, and 41 GB were
     what builds write. A third of it was in the application's folder, under `compare/`,
     `examine/` and the calls' working folders, which nothing ever emptied. The rest was in
     the computer's temporary folder, among what every other program keeps there, where
     nothing could tell afterwards what had been a role's. Calls then failed with "not
     enough space on the disk", each counted as a try, and the run ended. So each call now
     has a temporary folder of its own, which `TMP`, `TEMP` and `TMPDIR` name for all that
     it runs, and a numbered folder to try code in. A name that only one call has is what
     makes it safe to remove. The roles are told as well, because Git Bash gives `/tmp` its
     own meaning whatever those three say. Nothing is kept for a call that failed: its logs,
     its reply and the files it wrote are with its record, and a new try starts anew.
     Evidence had named programs in folders that are removed now, so the comparer and the
     examiner put the program they ran beside it. Two calls that both fetch a package for
     the first time may now get in each other's way, where the tool that fetches keeps its
     locks in the temporary folder. That has not been seen.
200. What a call started and left running is ended with it, and so is the call's own tool
     where the run that waited for it is gone. Three calls went on for up to twenty minutes
     after the run above had ended, with nobody to take their replies, and one was at work
     in the same folder as the call that had been started in its place. Web servers and
     browsers held folders open, which kept them from being removed. A program counts as the
     call's where the tool started it itself, or where it names one of the call's folders,
     began during the call, and has nothing older above it that still runs. The last part
     leaves alone an editor that a person opened on such a folder. Ending all that a call
     had started was looked at and not done: on some platforms the first build starts a
     server that the builds of every other call then use, and ending it would break them.
     For the same reason a program found by the folder it names is ended by itself, and only
     the tool and what the tool started directly go with all that is under them, as at a time
     limit. So a program that names no folder of its call and was started by another that has
     ended is not found. What it holds is removed once it ends. Tried on Windows with a web
     server, a browser and a built program left running: all of them ended and the folders
     were gone in 4 seconds, while a run in another application had browsers of its own open,
     which were left. The list of programs that other systems give is read, and has not been
     tried there.
201. A self-check keeps the state it made, to be looked at on the page, and removes what
     self-checks of more than a day ago left. There were 359 of them.
202. A comparer and an examiner leave their results in the folder that has the call's number.
     Before, every examiner left them in one place, `code/_out/`, and several systems are
     tried at the same time. In the first web application 5 of 109 trials took files that
     another one had written, and the evidence of one trial was the whole report on another
     system: `board-games` stood as tried with no faults, on the report on `speed-game`.
     Nothing had shown it, since each had an evidence file and a FAULT line.
203. A model may hold a seat of its own, `designer`. It then does two things: it writes what
     has to look the same on every screen, before anything is built, and it looks at whole
     screens once the application is assembled. In the first web application a model in the
     looks seat gave its verdicts one piece at a time, and what the owner then saw on the
     page fell between the pieces: the line that says whose turn it is was too small, a
     button was reached only by scrolling, and the cards all looked alike and plain. No
     role saw a whole screen, the looks seat raises no issue, and nothing told builders who
     worked apart what a card looks like. A rubric names qualities and gives no sizes.
     Adding lines to the rubric was looked at and is not enough alone: it helps one
     application, and only after the owner has found each thing themselves. Nobody holds
     the seat unless `roles.md` says so, as with the looks seat (193).
204. The design fixes only what has to be the same on every screen, and says what it leaves
     open: sizes, type, colors and the parts that come back. What one piece draws stays
     open, so that its versions may differ and be compared (tenets 12 and 13). It uses what
     the platform has for how things look, and the designer is given the survey and the
     pack's index to find it (14, 15). It is something to build to and no promise: no role
     names a fault from it, as with the rubric (17, 22). It is marked as a model's until
     the owner saves it, and then no model writes over it (1). With one model in the seat
     one design is written, and not several to choose from: 207 is how several are. The
     design is written once.
     Where the rubric is changed afterwards the run says so and writes nothing by itself,
     as it does when the frame is newer than the survey. Writing the design again builds
     nothing again: a changed sentence once had a whole application built again (162).
205. What the designer finds weak is a report, as from a person who is not an owner (197):
     five at most for one look, each to be read by itself, with what would mend it and
     whether the screen or the design is what is wrong (2, 3, 16). An owner takes it up or
     drops it, nothing is built from it until then, and nothing waits for it (7). A model's
     taste alone would otherwise send builds round. It looks once at each assembled version
     that was examined, and the version's record says so. Where the application waits to be
     published it looks at the build kept last, since such an application is assembled only
     when it is published and would not be looked at before. It sees the pictures the trial
     left and starts nothing itself: calls that each opened a browser are what filled a
     disk (199), and the examiner opens the application already. So the examiner is told
     to take a picture of each whole screen at each size the design names. What had no
     picture the designer says it did not see.
206. Where the seat holds several models, whole screens are looked at by one that did not
     write the design they were built to, so that no model checks its own work alone (18).
     With one model in the seat it looks at screens built to its own design, and the page
     says so. Nothing is built while a design is being written, which is one call for each
     model. That holds only while the call can run: not where its tool is down, and not
     where it stopped after two tries (7). Not yet run on a real application.
207. Where the seat holds several models, each writes a design, apart from the others, and
     one is chosen late, from what was built to each (12). The owner asked for this when
     shown that one design, written once, was a model's first idea with nothing to compare
     it by. The designs are kept side by side and none is the one. The versions of one
     piece are built to them in turn, which uses the versions a piece has anyway: the
     decomposer is told to plan one for each design where a piece draws something. A
     builder says what its version draws, and the record says whose design it was given,
     so that the program need not guess which pieces show anything. The design is chosen
     by the owner on the page at any time, or in their place by a model in the looks seat
     that wrote none of them, once three pieces show more than one design, or one where
     nothing more is being built. A designer never chooses between its own design and
     another's (18). The program counts pieces and pictures and judges neither design.
     Nothing waits for the choice: the first design is the one to go by meanwhile (7).
     Once one is chosen, a piece whose chosen version was built to another takes its
     version built to this one, as a version chosen by hand in the looks seat is (193),
     or is built again where it has none. A version the owner chose by hand stays, and so
     does one that anybody chose by hand after the design was chosen. Looked at and left:
     building the whole application once to each design, which costs every piece again
     and compares two applications that differ in more than their design; and a model
     choosing between the designs as written, which is choosing by how they read. A
     design is chosen whole, so what was good in the other is lost unless the owner writes
     it in. The cost is one more version of each piece that draws something, and one more
     call to write. Not yet run on a real application.
208. A question about how something looks, moves or is laid out on a screen is for the
     `designer` seat, and everything of that seat is on a tab of its own on the page. The
     owner asked for both. The roles that raise points mark such a point `FOR: designer`. A
     person in the seat is waited for as one in any seat is, and with nobody in it the point
     reaches the owner. Where only models hold it, a model in the seat answers in the
     owner's place, from the design, the rubric, the owner's words and the briefs. The owner
     chose this over taking the first brief's rule, which is what happens for another seat
     that only models hold: a brief writer has not been asked to keep to the design. The
     answer takes the stand-in's path: it is read back, another model pushes back, the
     designer replies once, it is listed as decided for the owner, who can overturn it, and
     it goes to them as well where the designer was unsure or a model still objects (7, 17).
     The model that answered is not one of those that push back on it, where another holds
     that seat (18). While several designs are compared, the model whose design is built to
     answers, so that the answer and the screens agree, and it is told to answer so that any
     of them can be chosen. Nothing waits on the call: where the model cannot be called, has
     no tools or stopped after two tries, the first brief's rule is taken as before and the
     point says why. The page's Designer tab holds who has the seat, the questions about
     how it looks, the design, moved there from How it looks, and what the designer
     reported. Looked at and left: a filter on the list of questions alone, which the seat
     buttons give already and which would leave the design under another page's name;
     having the stand-in answer these from the design, which would answer for a seat the
     owner gave to another model; and giving the answering model the owner's record, as the
     stand-in is, when what it is to keep to is the design. The program judges neither the
     question nor the answer. Not yet run on a real application.
209. A person's link is also shown as a code to scan with a phone, folded away under the
     link. The owner asked for it, to get the address onto a phone without typing 32
     characters. The program makes the code itself, on this computer, and loads no script
     or picture from elsewhere: whoever has the link is taken to be that person (195), so
     it is given to no service that draws codes. That is some three hundred lines to keep,
     the program still has no packages, and the self-check compares the squares with what
     another program made of the same text. It is black on white whatever the page's
     colors, since a phone often does not read a code drawn light on dark. There is none
     until the address is written down, since without it the link is not complete. Not yet
     scanned from a real screen.
210. A design that is being compared belongs to a model in the designer seat. Where the
     owner takes its model off the `designer:` line, the design is no longer compared,
     built to or chosen, and a version that was built to it is not counted as showing a
     design. The owner asked for this after changing the line in the first application
     that compared designs: the design of the model that had left was still one of three
     to choose from, and nothing on the line said so. The file is moved to
     `designs/left/` and not deleted, though the owner's word was to remove it: a line of
     `roles.md` that is mistyped for a moment would otherwise cost the call that wrote
     the design, and the owner can move it back by hand. A model put on the line writes
     its own. A design that was chosen is in `design.md` and stays, whoever wrote it, and
     so does the only design of a seat that holds one model. Not yet run on a real
     application.
211. Every builder is told how code is written, so that pieces built apart read as one
     body of code: what to name things (214), to use a type a piece below already has, never to
     reach a piece by loading it by name, to build nothing where nothing is to be built,
     what a comment says, how long a line is, and where a path from the top of a disk may
     stand. The outfit says the language's conventions and the one place that says where
     the platform is, and the architecture says which system a shared word belongs to and
     what the code calls a word the platform already uses. The owner read the code of the
     second application (the run of 2026-12-31) and found it overly complicated and badly
     named, and the reading bore that out: its `IGame` took the name of the platform's
     main interface, one position on a board was declared five times and converted where
     the copies met, a piece with nothing to build was an empty project and a program that
     loaded it by name to show that it was empty, ten project files held the platform's
     path on one computer, and comments cited ids that mean nothing outside the state.
     The same was in the two applications before it, so it is the method's doing and not
     the web page's. Each piece is built by a call that sees only what is below it, and
     nothing told it any of this. These are told to the builder and not checked by the
     program, which judges no work. Two things were left as they are. No test tool is
     added (62, and tenet 17), though a programmer would expect one. The owner said, when
     shown this, that testing should wait until the architecture choices and the designs
     are close to final, so it is no part of this. And a piece that turns out to hold nothing is still not
     removed, since nothing in the program removes a piece: its builder builds nothing and
     says so. Not yet run on a model.
212. A model can read the code. Where `roles.md` has a `reviewer:` line, its first model
     reads the code of each system once the system has been tried on its own, as the
     programmer who changes it next would, and reports at most five things, each as an
     issue that triage weighs like any other. Until then nobody read the code as code:
     the comparer and the examiner run it, and say what it does. What a reading finds
     costs least to change before anything is built on it, so the pieces that use a
     system wait for its reading as they wait for its trial, and a reading that cannot
     run is not waited for. Once the application is assembled and examined its code is
     read once more as a whole, for what shows only across systems, such as a type
     written in two of them, and nothing waits for that. The reports are issues and not
     reports for the owner, as the designer's are (205): how a screen looks is the
     owner's to judge, and the owner does not read the code and should not be asked to
     (tenet 3). A system is read once, and again only when its spec is written again,
     and five is the most, so that a reader which always finds something cannot keep a
     system from being built on. Nobody holds the seat unless the owner says so, since
     it adds a call for each system and work after it. The name, the limit of five and
     reading once were chosen by the model that built this. Not yet run on a model.
213. Each build that is kept is given two documents, written from its code for a
     programmer who did not build it: `README.md`, with what it is and how it is built,
     started and checked, and `ARCHITECTURE.md`, with its parts, one walk-through followed
     through the code, and how to add to it. The owner asked for a role that documents
     the architecture and adds the README. The application's `architecture.md` is not
     that document: it is written before anything is built, in the method's words, about
     choices and points, and in the second application it was 54 KB. The documenter runs
     without a line in `roles.md`, on the architect's model unless the `documenter` seat
     names another, because a build nobody can find their way in is not finished, and it
     is one call for each kept build. It reads and builds nothing: a build writes into
     the pieces' folders, and it runs beside other work. So the commands it gives are the
     ones on the build's record, and it says what it did not check. The documents are at
     the top of the code folder, are written again whole for the next kept build, and are
     committed after the build by themselves, so that the build's own commit holds what
     was examined. Nothing waits for them. Where the code has changed since the build was
     kept, they describe the code as it is when they are written. The whole application's
     builder, and not the documenter, writes the file that opens every piece's project
     together, since that is code. Not yet run on a model.
214. A name in code says the one thing its type or member is for, in full. The builder
     says the single job in one sentence and makes the name from it, in whole words and
     as many as it takes. Where the sentence needs "and", the thing is split. No name may
     rest on a word that fits anything, and a name that could mean several things in the
     application is not finished. The owner read what 211 first told builders about
     names, which was to use the name a programmer would look for, and said it was too
     loose: they want verbose, well defined names that support single responsibility. So
     the name is made the test of the one job, since a builder that cannot name a thing
     exactly has usually given it two. The reviewer reports the same, and triage weighs a
     type with two jobs as serious while pieces are still to be built on it. A value
     that lives for a few lines may still be short. The names of pieces are left at two
     or three words, since each is a folder. Not yet run on a model.
215. Three more things are told to every builder, each asked for by the owner as part of
     what good code is. A type built as a named design pattern has the pattern in its
     name, so that a reader knows how it is built before opening it, and no type carries
     a pattern's name that is not built so. A type holds together and leans on little:
     everything in it serves its one job, it is handed the narrowest thing that will do,
     it relies on what another offers and not on how that is made, and a change to how
     one type works changes no other file. And the code is written in the plain part of
     the language: what finds or inspects code by name while it runs, what writes code,
     direct reach into memory and special libraries of arithmetic are left out unless
     the spec cannot be met without one, which is then kept in one type that says why.
     The owner's examples were reflection and a numerics library, in one language.
     Nothing here may assume a language (tenet 20), so the builder is told the kinds,
     and the outfit names the parts of its own language that are left out. The
     reviewer reports all three, and says what plain code would do in its place. Not
     yet run on a model.
216. A document can show a picture. A line `![what it shows](pictures/board.png)` names
     one by its place in the state folder, and the page draws it wherever it shows the
     document: the design, anything under Files, an issue, a spec. The owner asked
     whether the Designer tab and the architecture could have images. Until now the page
     drew headings, lists, tables and code from a document, and pictures only from what a
     trial left as evidence. The form is the one Markdown has, so the document reads the
     same in an editor or on GitHub. Only a picture inside the state is drawn, and it is
     put into the page itself, as the evidence pictures are: the page loads nothing from
     elsewhere, and whoever reaches it by a link (195) is shown no file from the rest of
     the disk. The person puts the file in `pictures/` by hand. A way to attach one on
     the page, and to have a role given the picture as something to build to, was
     offered and not asked for. The design is now drawn as a document on the Designer
     tab, where it was only text in a box. Tried on a made-up application, not yet by
     the owner.
217. The architecture is drawn as layers where the page shows `architecture.md`: a band
     for each layer, a box for each system, and an arrow from a system to each one it
     uses. The owner asked for it. There was a drawing already, on a page of its own
     behind one line of text, of what passes between the systems: for the second
     application, with 25 systems and some 65 flows, its arrows and their words lie over
     each other and little can be read from it. Which system uses which is fewer lines
     and no words. Even so 42 arrows cross, and one may pass behind a box on its way, so
     the arrows are faint until a system is pointed at: then only its own are shown,
     solid to what it uses and dashed from what uses it, and the other systems are
     dimmed. That is done by the page's style alone, with no script. It is drawn from the
     file each time it is shown, so it cannot be behind, and nothing is kept. It takes
     the page's colors, light or dark. The older drawing stays on its own page, with
     the new one above it. Seen on a copy of the second application's file, not yet by
     the owner.

218. A person asks for a new build of the whole application on the page. Since rule 130
     a run leaves the application as it was assembled once a build is kept, and only a
     run with `--publish`, from a console, assembles it again. The page is where
     everything is done, and it had no way to ask for that. On the second application
     the owner chose a design and some 80 calls built pieces again in a morning, and the
     page still showed a build a week old with no word of why: they saw none of the new
     design, and could not tell whether anything was being done. So beside the build,
     on Now and on Try it, the page says which pieces have been built again since and
     that the build does not hold them, and offers **Make a new build**. Asking is kept
     in the state as `.build`, so that whatever builds then does it: the page's own
     run, a run in a window of its own, or one from a console. It is done before the
     issues kept for later and not after them as `--publish` does, since a person who
     asks is waiting for it. Where nothing is building, building starts for it and ends
     when the build is kept, so one press is enough. The asking ends by itself when a
     later build is kept, and can be taken back. To go on "until there is a build to
     try", where one is kept already, asks for a new one as well: before, such a run
     never ended. On the page the word "published" is gone, since nothing there was
     called that: it says "the next build of the whole application". The board and the
     console keep the word, which is the name of the option. Rule 130 stands: no run
     assembles the application again unasked, since trying it whole is the longest call
     there is. Tenet 3.

219. New builds of the whole application can be made by themselves. After choice 218
     the owner made one, saw that the rest stood still for the hour it was being
     tried, and said it might make sense to build whole continuously, or every night,
     or every three hours. A `new build` line in `roles.md`, set on the page beside the
     build, says when: whenever pieces have been built again and the work in hand is
     done, after so many hours, or at a time of day. A full run then asks as a person
     would, through the same `.build`, and only where pieces have been built again
     since the kept build, so a quiet application is not built over and over. The time
     is counted from when the kept build was assembled or a new one was last asked for,
     so a build the person took back is not asked for again at once. Builds closer than
     an hour apart are refused: trying the whole application takes about that long.
     Without the line nothing changes, and rule 130 stands for such an application.
     This does not make the rest go on while a whole build is tried. The application
     is assembled in place from each piece's `src`, so a piece built meanwhile would
     change the code under the trial, and the changes that waited and the issues kept
     for later are taken up only when nothing runs. To lift that, the trial would have
     to work on a copy of the code as it was assembled, and a kept build be committed
     from that copy. Not done here: it changes rule 130's "in place" and when a build is
     committed, which is the owner's to decide. Tenet 3.

220. This edition of Espalier builds Unity games. It was taken from Espalier at commit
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

221. A platform may be several repositories in one folder. The pack's `REPOSITORIES`
     line names them. The four that a Unity game is built on are each a repository of
     their own, kept by the owner, and two of them are changed often. A copy of them
     in one folder would go out of date, and a repair has to work in the repository
     itself. The platform's commit is then the commits of all of them, joined by `+`
     in the order they are named, a file is named from the folder that holds them, so
     its path begins with its repository, and what changed is asked of each repository
     that moved. A role is let into each repository and not into the folder that holds
     them: on the owner's computer that folder holds every other project as well, the
     application among them. A repair works in the repository its request names first.

222. The Unity pack is started from a text kept with Espalier, `unity/pack.md`, and
     not drafted by the cataloger. A pack's `pack.md` says how an application on the
     platform is laid out and built, and here that is the same for every game and
     follows from choices made in this edition, which no reading of the repositories
     would arrive at. It is copied, since a pack is written to and cannot live in
     Espalier's folder, and the cataloger then reads the repositories into it as for
     any pack. An application that names neither a pack nor a platform gets it. Setting
     up stops, with what to clone, while a repository is missing: a survey of half the
     platform would be built on.

223. A piece is a Unity package, with a small Unity project beside it that tries it,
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

224. A Unity Editor that a call left open is ended when the call ends. An Editor
     started with no window goes on by itself and holds its project's files, so a
     version's folder could be neither copied to `src` nor removed. Choice 199 ends
     the programs that name one of a call's own folders. A builder works in its
     version's folder, which is not one of those since it stays, so that folder is
     now among the ones looked for, and is not removed.

225. Three things the model needs are in no package: the table of which event follows
     which (`AutoEventFlowBase`), the template's game-flow domain, and the effects of
     UnityJuice. No project can refer to them, so the pack tells a game to have a
     piece of its own for each, written to do what the sample does. That is against
     tenet 15, knowingly, and the pack says so. The cataloger writes a request for
     each, and whether they become packages is for whoever keeps those repositories.
     The other way was to put copies of them in this edition as packages. That would
     be a second home for code its owner changes elsewhere.
