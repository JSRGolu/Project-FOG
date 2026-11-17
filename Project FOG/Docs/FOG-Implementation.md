# FOG implementation

## Play
Open `Assets/Scenes/MainMenu.unity` and press Play, then Start. Alternatively, run MainGame directly. Select a 2-, 3-, or 4-player table. Choose a prediction, enter a whole-rupee bid, and lock it. Select a card and press Play face down. All players reveal together. Continue through each trick, settle the round, and continue to the final standings. Play again resets all money; Change table changes participant count.

GameManager is already attached in MainGame and retains its original scene GUID and references. At runtime it constructs FogTableView, using the Card prefab's existing CardSpriteData. The scene contains only Main Camera, GameManager and EventSystem; the unused prototype canvas, hand/deck markers, table instance and light have been removed. No manual wiring is required.

## Rules taken from the PDF
- Standard 52-card deck; Ace high; four-player hands contain 13 cards.
- Starting balance: 1 red (2000), 2 blue (500 each), 2 green (100 each), 4 yellow (50 each), totaling Rs 3400.
- Dice 1/2/3/4 selects Spades/Clubs/Hearts/Diamonds as trump.
- Predictions and bids precede play; simultaneous face-down commitments/reveals.
- Trump outranks non-trump; rank determines the winner within the winning category.
- Drawn tricks award no player a trick.
- Payouts include the stake, so a 1x return is break-even.
- Three rounds maximum, or stop at bankruptcy; highest money wins.
- No-face-card hands (no J/Q/K/A) can request a redeal before bidding.
- No successful calls, or everyone making the same successful call, sends every bid to the cashier.

## Decisions where the PDF is ambiguous
These are explicit digital-game interpretations, not additional statements from the PDF.

1. Predictions must match exactly, not be exceeded.
2. Allow all integers 1 through 12. The PDF's six-card sets do not identify six specific values.
3. Only successful callers enter the payout ranking. Distinct successful predictions rank descending: 2x, 1.5x, 1x, then zero. Equal predictions share their rank and multiplier (dense ranking).
4. A non-trump draw requires a tie for highest rank; a lower matching pair does not cancel a higher card.
5. Any card can be played; there is no follow-suit restriction.
6. Trump is randomly rolled at the start of each round and after a redeal. The UI displays the dice result; no physical dice simulation is required.
7. Two players receive 26 cards each. Three receive 17 each with one random unused card. Four receive 13 each. Predictions remain 1-12.
8. Currency is a digital balance instead of individual physical coin inventories. Bids are positive whole rupees; half-rupee payout amounts are retained exactly using decimal arithmetic.
9. The bank starts with Rs 34000 minus the initial player balances. If guaranteed payouts exceed its reserve, explicit house credit covers the shortfall. HouseCredit tracks the injection and currency conservation includes it.
10. Bankruptcy is checked after round settlement; a balance below the minimum Rs 1 bid ends the match (including a leftover half-rupee). An all-in bid does not end play before a possible payout. Tied final balances share the win.
11. Redeals replace every hand and are limited to three per round, before any bid. Eligible AI opponents request them automatically.
12. One human plays against local AI. No online multiplayer is implied.

## Architecture
- `Assets/Scripts/Rules/FogMatch.cs`: plain C# match state, card identity, deck/shuffle, commitment gates, trump/trick resolution, bids, payouts, cashier, AI decisions, redeals and match termination.
- `Assets/Scripts/Rules/Fog.Rules.asmdef`: engine-independent rules assembly.
- `Assets/Scripts/GameManager.cs`: existing scene entry point, controller actions and simultaneous-reveal coroutine.
- `Assets/Scripts/FogTableView.cs`: responsive uGUI/TMP table, hand selection, input validation feedback, rules overlay, settlement and replay UI. Existing sprite artwork is reused.
- `Assets/Editor/FogValidation.cs`: repeatable rules, runtime and Web player build validation commands under the FOG Editor menu. Editor-only; not included in builds.

AI evaluates only its own hand, public trump and its own prediction/trick count. It does not inspect the human's chosen card. It is a heuristic opponent, not an optimal solver.

## Validation commands
- `FOG > Validate Rules`: deterministic edge cases and 300 seeded complete matches across 2/3/4 players, including every tenth seed using all-in bets.
- Enter MainGame Play Mode, then `FOG > Run Runtime Smoke Test (Play Mode)`: exercises GameManager, table redraws and actual reveal coroutines through three rounds and 39 tricks. Replaces the current runtime match with a test match.
- Exit Play Mode, then `FOG > Build Web Player`: development WebGL build in the OS temporary directory, `FOG-Web-Validation`.
- Validation results are written to the OS temporary directory as `fog-validation.txt` and to the Unity Console.

No packages were added and no gameplay-specific project settings were changed. The Web build uses the already-installed WebGL target. Unity saved the previously dirty MainGame scene for the build, preserving its existing table, lighting and camera edits. Unity 6.6 also migrated serialized PlayerSettings and refreshed local Editor layouts during validation; these are Editor-generated changes, not gameplay configuration edits.

## Table animation pass
`FogUIAnimator` supplies unscaled movement, flips, fades, pulses and button press feedback without a tween package. `FogTableView` retains card references for selection and action playback; it rebuilds at phase boundaries. `GameManager.Revealing` locks gameplay actions for the complete deal, commit/reveal, collection, payout and final-celebration sequences. Rules and payout arithmetic remain in the unchanged rules assembly.

- Deals stagger card backs from a central deck to every seat and flip the human hand face up. Supports both one-row and two-row hands.
- Selecting a card lifts it smoothly. Committing flips it face down, slides all commitments to the table, and flips them together before highlighting the winner.
- Continuing collects cards to the winning seat, or the cashier for a draw.
- Settlement flies decorative chips to successful seats, floats the return amount and counts balances up. Display animation never changes authoritative money.
- Setup, bidding, rules, settlement and final standings animate into view; rules and phase transitions fade out. Final winners receive a short gold celebration.
- Existing button colors and 0.5-second color fades are preserved. Buttons gain press feedback; invalid bids shake the input.
- Restart/change-table cancel controller coroutines and replace the runtime content, removing transient cards/chips. Nothing is added to the saved scene hierarchy; no Inspector wiring is needed.

No player build is produced for this animation pass.

Animation validation: the full 3-round/39-trick Play Mode smoke test passed, including a positive payout. `FOG > Validate Animation Cancellation (Play Mode)` also passed interrupted deals/restart, 2/3-player hand layouts, invalid bids, Rules open/close, an interrupted flip, duplicate commit/continue calls and runtime-object cleanup. This command replaces the current test match and returns to table setup. Compiler verification reported no C# errors.
