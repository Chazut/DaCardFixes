# 1.0.0 — Focus texture cleanup on cards and fix Fence startup on SPT 4.1.7

- Track active card renderers across inspection copies and pooled models.
- Preserve DaCard's existing texture release, rebuild and foil handling.
- Return to the original scan for the session if card tracking fails.
- Help DaCard select the correct Fence method on SPT 4.1.7. Leave the original lookup in place on SPT 4.1.6.
- Load each fix only when both the declared DaCard version and the DLL match 2.1.0. Skip custom clients that already include the texture fix.
