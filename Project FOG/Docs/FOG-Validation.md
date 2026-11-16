# FOG validation - 16 November 2026

Status: Ready for playtesting, with platform limitations below.

## Executed checks

- Unity 6000.6.9f1 compiled the runtime rules, presentation and Editor validation code successfully.
- FOG > Validate Rules: 131,667 assertions passed across 300 seeded complete matches and 15,680 tricks. Covers 2/3/4-player deals, unique cards, trump/rank ties, payout ranking, exact-call and all-equal conditions, half-rupee rewards, invalid/duplicate bids and commitments, redeals, currency conservation and settled bankruptcy.
- Final Play Mode smoke: three rounds and 39 tricks completed through GameManager, AI decisions, actual reveal coroutines, table rebuilds, settlement and final standings, without runtime errors.
- Manual Play Mode: four-player setup; over-budget bid rejected; valid bid submitted; hand selection and face-down play; simultaneous reveal and correct trump winner; replay; two-player 26-card layout; Rules overlay open/close and background input blocking; MainGame -> MainMenu -> MainGame navigation.
- Visually inspected setup, bidding, hand selection, reveal, final settlement columns, rules overlay, and the two-row hand layout.
- Final development WebGL build succeeded with zero errors and three warnings. Warnings are TextMesh Pro IL2CPP compiler messages about large methods receiving separate C++ files. The first cold build additionally reported a deprecated pragma in the existing TMP shader.
- GameManager's scene GUID and card prefab reference resolve; new scripts/assembly assets have Unity-generated metadata. Scoped source diff whitespace checks passed.
- Unity was left outside Play Mode in MainGame.

## Artifacts

Web build: `/private/var/folders/vy/ctwcvykn25n0wr3qyv3cbkfm0000gn/T/FOG-Web-Validation/`

Raw validation summary: `/private/var/folders/vy/ctwcvykn25n0wr3qyv3cbkfm0000gn/T/fog-validation.txt`

These are temporary validation outputs. Use FOG > Build Web Player to regenerate. The project source is the durable deliverable.

## Limits

- WebGL compilation was verified; the exported player was not exercised in a browser.
- No mobile-device, controller-navigation, accessibility, performance-budget or online-multiplayer certification was performed.
- AI uses a hand-strength and target-based heuristic; balance/difficulty needs human playtesting.
- Ambiguous GDD rules are resolved explicitly in FOG-Implementation.md.
- Existing unrelated working-tree changes were retained. Saving the already-dirty MainGame scene preserved prior table/lighting/camera changes; Unity also updated serialized PlayerSettings and local Editor layouts during validation.
- Following hierarchy cleanup, MainGame contains only Main Camera, GameManager and EventSystem in Edit Mode. GameManager creates the table when Play begins. No manual wiring is needed.
