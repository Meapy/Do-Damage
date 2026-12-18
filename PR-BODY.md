Release 2.7.8: the Beachzone's volleyball can always be won. Deploys the world server and the client (its changelog); nobody is disconnected.

## For players

### Dungeons
- **The Beachzone's crabs stay on the court:** Captain Pinch's crew could arrive on the grass up to 9 tiles from him, where the giant beach ball never rolls. As only the ball can flip them, the match, and with it the Masked Party God, was out of reach. Pinch and his crabs now arrive and stay inside the court's lines, in the Elder Beach Zone too.

## Details

### The Beachzone's court
- `logic/behaviors/BeachzoneFights.cs`: one `Court` for the ball's bounds, where the crabs arrive (`InviteGuests.OnCourt`) and where they scuttle (they turn back at the line). Away from the Beachzone it is a square round Captain Pinch. `BehaviorDb.Beachzone.cs` asks for it, `Command.Beachzone.cs` lists crabs off the court, `BeachzoneTests` checks the ball reaches every place a crab can stand.
- World server only; no data changes. A Beachzone already open keeps its old crabs until it closes.

## Checks
- Server tests: 907 pass.
- On a test server, a match each in the regular and the Elder Beachzone, asked every 3 seconds for 24 (`/beach` now says how many crabs are off the court): never one off it, and the ball bowled crabs over in both. Not played to the end.
