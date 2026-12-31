## On Unity

- How it is delivered is a Unity game. The targets are the devices it is built for, such as a Windows
  desktop, a phone or a browser, and they are the owner's point as always.
- The architecture is the one the pack describes under "The model to follow": event domains, with bridges
  between them. Propose it as the shape, and give the others you weighed under `## Other shapes`. It is still
  a point for the `tech-lead` seat.
- A system is an event domain. Name the domain of the whole game's flow, the domain of what the player does
  with their hands, the domain of the play, and one for each thing that goes on apart from the play, such as
  a ceremony before it. What is seen and heard is a system or more of its own, in the top layer, and uses the
  play. The play uses nothing above it.
- What a system OFFERS is its events, in words: what it can be asked, what it tells, and what each carries.
  Write no enum and no member name. A `USES` line between two systems means a bridge between their domains,
  and a `FLOW` line names what the bridge carries.
- A trace names the events a walk-through passes through, in order, in words.
