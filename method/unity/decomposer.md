## On Unity

- Every piece becomes a Unity package, so a piece is something an assembly can be: it has a name, and it
  names the pieces it uses. Two pieces never need each other.
- In each system, the events are a piece of their own: the enum, and the types its events carry. Every other
  piece of the system uses it. It is the system's interface, so its OFFERS is the system's.
- The table that says which event follows which inside the system is a piece. A bridge to another system is
  a piece that uses the events piece of both, and it is the only one that does.
- Then one piece for each concern: a part that answers a request, a part that keeps a value, a screen, a
  sound, an effect. A piece that shows or sounds something uses the events of the play and is used by
  nothing.
- A scene is assembled by the piece above the parts that are placed in it, and the boot scene and the list of
  scenes by the application's own spec.
- A PLAN step names a member of EventsPublisher, or says in words what is done with Unity. Only a member the
  pack lists goes on a `USES: platform` line. What Unity itself provides is not listed there.
- A request, an answer or a failure between two pieces is an event with a name on the pack's ladder. Say in
  OFFERS which events a piece is asked with and which it tells with.
