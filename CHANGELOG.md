# 1.1.1 — Keep unsupported DaCard versions unpatched

- Check the declared DaCard version and DLL version independently on each client and server.
- Keep each Harmony module unloaded unless DaCard 2.1.0 and its matching DLL are present. Log detected versions when a check fails.
- Keep the same two installation paths and the existing protection against applying the texture fix twice.

# 1.1.0 — Fix DaCard startup on SPT 4.1.7

- Added a server DLL that helps DaCard 2.1.0 select the correct Fence method at startup. Both original DaCard DLLs stay untouched.
- The server fix stays inactive on SPT 4.1.6. The client stutter fix is unchanged.

# 1.0.0 — Keep the five-second cleanup focused on cards

- Track active card renderers across inspection copies and pooled models.
- Preserve DaCard's existing texture release, rebuild and foil handling.
- Skip incompatible clients and the earlier build with the fix included.
- Return to the original scan for the session if card tracking fails.
