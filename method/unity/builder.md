## On Unity

- Your working folder holds `package/`, the piece, and `example/`, the small Unity project that tries it.
  Lay both out as `pack.md` says. For the whole application the working folder is the game's Unity project.
- Refer to a piece you use in two places: by its assembly's name in your `.asmdef`, and by the path to its
  `src/package` folder in the manifest of your example, with every piece it uses in turn.
- Build means: Unity compiled the example with your piece in it, and its console has no error. Run means: the
  tests passed through `unity test`, or you played the example and say what you saw. Anything less begins the
  RAN line with `NOT RUN`.
- Test a piece by publishing the events it is asked with and checking the events it tells with.
- Where the piece shows something, make a scene for it in the example through the Editor, and look at a
  picture of it before you say that it runs. Leave the scene in the example, with the code that makes it: the
  pictures a person is shown are taken from it later.
- Keep every `.meta` file Unity writes beside your files. Delete none and write none.
- In `surface.md`, list first the events the piece is asked with and tells with, each with what it carries,
  and then any type another piece may use. For most pieces the events are all there is.
- For the whole application, `TO BUILD` is a `unity build` line, `TO START` starts what it built, and
  `TO TEST` is a `unity test` line. `OPENS` is NONE unless it is built for a browser.
- Close the Editor on your example before you finish.
