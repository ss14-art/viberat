Before composing a message, decide:

- who receives it;
- whether the action is predicted;
- whether the entity name needs grammar processing;
- whether hidden server information is involved;
- whether the same reason is reused in UI state.

Call the normal PopupCursor, PopupCoordinates, or PopupEntity methods; the popup system handles client prediction and de-duplicates matching server events. Emit server-only outcomes on the server, restricting recipients when needed.
