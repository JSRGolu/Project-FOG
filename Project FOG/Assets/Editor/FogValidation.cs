using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Fog;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class FogValidation
{
    private static int assertions;
    private static readonly string Report = Path.Combine(Path.GetTempPath(), "fog-validation.txt");
    private static void Check(bool condition, string message)
    {
        assertions++;
        if (!condition) throw new Exception("FOG validation failed: " + message);
    }
    private static PlayingCard C(Suit suit, int rank) => new PlayingCard(suit, rank);

    [MenuItem("FOG/Validate Rules")]
    public static void RunRules()
    {
        assertions = 0;
        Check(FogRules.TrickWinner(new[] { C(Suit.Hearts, 2), C(Suit.Spades, 14) }, Suit.Hearts) == 0, "Low trump beats non-trump Ace");
        Check(FogRules.TrickWinner(new[] { C(Suit.Hearts, 2), C(Suit.Hearts, 14) }, Suit.Hearts) == 1, "Highest trump wins");
        Check(FogRules.TrickWinner(new[] { C(Suit.Hearts, 14), C(Suit.Spades, 14) }, Suit.Clubs) == -1, "Top non-trump tie draws");
        Check(FogRules.TrickWinner(new[] { C(Suit.Hearts, 3), C(Suit.Spades, 3), C(Suit.Diamonds, 14) }, Suit.Clubs) == 2, "Lower pair does not steal Ace win");
        Check(FogRules.TrickWinner(new[] { C(Suit.Hearts, 14), C(Suit.Spades, 14), C(Suit.Clubs, 2) }, Suit.Clubs) == 2, "Trump overrides tied non-trumps");
        Check(FogRules.Payouts(new[] { 6, 4, 2, 1 }, new[] { 6, 4, 2, 1 }, new[] { 100m, 101m, 50m, 100m }).SequenceEqual(new[] { 200m, 151.5m, 50m, 0m }), "Dense payout ladder and half rupees");
        Check(FogRules.Payouts(new[] { 3, 3, 3, 3 }, new[] { 3, 3, 3, 3 }, new[] { 100m, 100m, 100m, 100m }).All(p => p == 0), "All-equal exact predictions lose stakes");
        Check(FogRules.Payouts(new[] { 3, 4 }, new[] { 4, 3 }, new[] { 100m, 100m }).All(p => p == 0), "No exact predictions means no payouts");
        Check(FogRules.Payouts(new[] { 5, 5, 2, 1 }, new[] { 5, 5, 2, 0 }, new[] { 100m, 100m, 100m, 100m }).SequenceEqual(new[] { 200m, 200m, 150m, 0m }), "Successful tied calls share rank");
        Check(FogRules.Payouts(new[] { 8, 4, 2 }, new[] { 0, 4, 2 }, new[] { 100m, 100m, 100m }).SequenceEqual(new[] { 0m, 200m, 150m }), "Rank only successful predictions");

        var invalid = new FogMatch(4, 42);
        Check(invalid.Seats.All(s => s.Money == 3400) && invalid.Cashier == 20400, "Starting distribution");
        Check(!invalid.Commit(0, invalid.Seats[0].Hand[0]), "Cannot play before bidding");
        Check(!invalid.TryBid(0, 0, 100, out _), "Zero prediction rejected");
        Check(!invalid.TryBid(0, 13, 100, out _), "Thirteen prediction rejected");
        Check(!invalid.TryBid(0, 3, 0, out _), "Zero bid rejected");
        Check(!invalid.TryBid(0, 3, 3401, out _), "Overdraft rejected");
        Check(!invalid.TryBid(0, 3, 1.5m, out _), "Fractional bid rejected");
        Check(invalid.TryBid(0, 3, 3400, out _), "All-in allowed");
        Check(invalid.Phase == MatchPhase.Bidding, "All-in does not end before settlement");
        Check(!invalid.TryBid(0, 3, 1, out _), "Duplicate bid rejected");
        Check(!invalid.RequestRedeal(1), "Redeal locked after a bid");
        for (int i = 1; i < 4; i++) invalid.BidForAI(i);
        PlayingCard played = invalid.Seats[0].Hand[0];
        Check(invalid.Commit(0, played), "First commitment accepted");
        Check(!invalid.Commit(0, played), "Duplicate commitment rejected");
        Check(invalid.RevealedCards.Count == 0, "No reveal before every commitment");

        bool foundRedeal = false;
        for (int seed = 0; seed < 5000 && !foundRedeal; seed++)
        {
            var m = new FogMatch(4, seed);
            for (int i = 0; i < 4; i++) if (m.Seats[i].CanRedeal)
            {
                Check(m.RequestRedeal(i), "Eligible no-face-card hand can request redeal");
                Check(m.Redeals == 1 && m.Round == 1 && m.Seats.All(s => s.Money == 3400), "Redeal preserves round and money");
                foundRedeal = true; break;
            }
        }
        Check(foundRedeal, "Redeal scenario exercised");
        int matches = 0, tricks = 0;
        for (int count = 2; count <= 4; count++) for (int seed = 0; seed < 100; seed++)
        {
            var m = new FogMatch(count, seed);
            int guard = 0;
            while (m.Phase != MatchPhase.Finished && guard++ < 250)
            {
                if (m.Phase == MatchPhase.Bidding)
                {
                    Check(m.Seats.SelectMany(s => s.Hand).Distinct().Count() == m.CardsPerPlayer * count, "Unique deal");
                    Check(m.Seats.All(s => s.Hand.Count == 52 / count), "Equal hands");
                    for (int i = 0; i < count; i++)
                    {
                        decimal bid = seed % 10 == 0 ? decimal.Floor(m.Seats[i].Money) : 101;
                        Check(m.TryBid(i, 1 + (seed + i) % 12, bid, out _), "Simulation bid");
                    }
                }
                else if (m.Phase == MatchPhase.Choosing)
                {
                    var choices = Enumerable.Range(0, count).Select(m.ChooseForAI).ToArray();
                    for (int i = 0; i < count; i++) Check(m.Commit(i, choices[i]), "Legal AI card committed");
                    Check(m.Phase == MatchPhase.Revealed, "All cards revealed together"); tricks++;
                }
                else
                {
                    if (m.Phase == MatchPhase.RoundResult)
                    {
                        Check(m.Seats.Sum(s => s.Tricks) + m.DrawnTricks == m.CardsPerPlayer, "All tricks accounted for");
                        Check(m.Seats.All(s => s.Hand.Count == 0), "All cards consumed");
                    }
                    m.Continue();
                }
                Check(m.Seats.All(s => s.Money >= 0) && m.Cashier >= 0, "No overdrafts");
                Check(m.Seats.Sum(s => s.Money) + m.Cashier == FogMatch.TotalCurrency + m.HouseCredit, "Currency conserved including explicit house credit");
            }
            Check(m.Phase == MatchPhase.Finished, "Match terminates");
            Check(m.Round <= 3 && (m.Round == 3 || m.Seats.Any(s => s.Money < 1m)), "Only three rounds or settled bankruptcy ends match");
            matches++;
        }
        string summary = "PASS: " + assertions + " assertions; " + matches + " complete seeded matches; " + tricks + " tricks. Rules, payouts, currency conservation, redeals, invalid inputs, 2/3/4 players and bankruptcy verified.";
        File.WriteAllText(Report, summary); Debug.Log("FOG " + summary);
    }

    private static GameManager runtime;
    private static double deadline;
    private static int runtimeTricks;
    private static bool smokeRunning;
    private static bool edgeMode;
    private static int edgeStep;
    private static double edgeAfter;

    [MenuItem("FOG/Validate Animation Cancellation (Play Mode)")]
    public static void AnimationEdges()
    {
        if (!EditorApplication.isPlaying) { Debug.LogError("FOG: Enter Play Mode in MainGame first."); return; }
        runtime = UnityEngine.Object.FindAnyObjectByType<GameManager>();
        if (runtime == null || runtime.Table == null) throw new Exception("MainGame is not initialized.");
        EditorApplication.update -= Tick; Application.logMessageReceived -= OnLog;
        edgeMode = true; edgeStep = 0; smokeRunning = true;
        deadline = EditorApplication.timeSinceStartup + 60;
        runtime.StartMatch(2); edgeAfter = EditorApplication.timeSinceStartup + 0.15;
        Application.logMessageReceived += OnLog; EditorApplication.update += Tick;
    }
    private static void TickEdges()
    {
        if (EditorApplication.timeSinceStartup < edgeAfter) return;
        // First three steps deliberately interrupt in-flight dealing; step 7 interrupts a flip.
        if (runtime.Revealing && edgeStep != 0 && edgeStep != 1 && edgeStep != 2 && edgeStep != 7) return;
        switch (edgeStep++)
        {
            case 0:
                runtime.ChangeTable(); Check(runtime.Match == null && !runtime.Revealing, "Cancel deal to setup");
                runtime.StartMatch(3); break;
            case 1: runtime.Restart(); break;
            case 2: runtime.ChangeTable(); runtime.StartMatch(2); break;
            case 3:
                Check(runtime.Match.Seats[0].Hand.Count == 26, "Two-row two-player deal completes");
                runtime.SubmitBid(3, "0"); runtime.SubmitBid(3, "invalid");
                Check(runtime.Match.Phase == MatchPhase.Bidding && runtime.Match.Seats[0].Money == 3400, "Invalid bids preserve money");
                runtime.Table.ToggleRules(); break;
            case 4:
                Check(runtime.Table.DialogOpen, "Rules open"); runtime.Table.ToggleRules(); break;
            case 5:
                Check(!runtime.Table.DialogOpen, "Rules close without rebuilding table");
                runtime.SubmitBid(3, "200"); break;
            case 6:
                runtime.SelectCard(runtime.Match.Seats[0].Hand[0]); runtime.PlaySelected();
                runtime.PlaySelected(); break;
            case 7: runtime.ChangeTable(); runtime.StartMatch(3); break;
            case 8:
                Check(runtime.Match.Seats[0].Hand.Count == 17, "Three-player deal completes after interrupted flip");
                runtime.SubmitBid(3, "200"); break;
            case 9:
                runtime.SelectCard(runtime.Match.Seats[0].Hand[0]); runtime.PlaySelected(); runtime.PlaySelected(); break;
            case 10:
                Check(runtime.Match.Phase == MatchPhase.Revealed && runtime.Match.RevealedCards.Count == 3 && runtime.Match.Seats.All(s => s.Hand.Count == 16), "One card per seat despite duplicate play input");
                runtime.ContinueMatch(); runtime.ContinueMatch(); break;
            case 11:
                Check(runtime.Match.Trick == 2 && runtime.Match.Phase == MatchPhase.Choosing, "Collection advances exactly once");
                runtime.ChangeTable(); break;
            case 12:
                Check(runtime.GetComponentsInChildren<RectTransform>().Count(t => t.name == "Current Phase") == 1, "Only one runtime content tree remains after cancellation");
                Check(!runtime.GetComponentsInChildren<RectTransform>().Any(t => t.name == "Animated deck" || t.name == "Gold celebration"), "No transient animation objects left behind");
                StopSmoke("PASS: animation cancellation/restart, 2/3-player deals, invalid bids, rules open/close, interrupted flip, duplicate-input guards and transient cleanup."); break;
        }
        edgeAfter = EditorApplication.timeSinceStartup + (edgeStep <= 3 || edgeStep == 7 ? 0.15 : 0.4);
    }

    [MenuItem("FOG/Run Runtime Smoke Test (Play Mode)")]
    public static void RuntimeSmoke()
    {
        if (!EditorApplication.isPlaying) { Debug.LogError("FOG: Enter Play Mode in MainGame first."); return; }
        runtime = UnityEngine.Object.FindAnyObjectByType<GameManager>();
        if (runtime == null || runtime.Table == null) throw new Exception("MainGame is not initialized.");
        EditorApplication.update -= Tick;
        edgeMode = false; Application.logMessageReceived -= OnLog;
        runtime.StartMatch(4); runtimeTricks = 0; deadline = EditorApplication.timeSinceStartup + 300; smokeRunning = true;
        Application.logMessageReceived += OnLog;
        EditorApplication.update += Tick;
    }
    private static void OnLog(string message, string stack, LogType type)
    {
        if (smokeRunning && (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)) StopSmoke("FAIL: runtime error: " + message);
    }
    private static void StopSmoke(string result)
    {
        smokeRunning = false; EditorApplication.update -= Tick; Application.logMessageReceived -= OnLog;
        File.AppendAllText(Report, "\n" + result); Debug.Log("FOG " + result);
    }
    private static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying || runtime == null) { StopSmoke("FAIL: Play Mode ended early."); return; }
            if (EditorApplication.timeSinceStartup > deadline) { StopSmoke("FAIL: runtime smoke timed out."); return; }
            if (edgeMode) { TickEdges(); return; }
            if (runtime.Revealing) return;
            var m = runtime.Match;
            if (m.Phase == MatchPhase.Bidding) runtime.SubmitBid(3, "200");
            else if (m.Phase == MatchPhase.Choosing)
            { runtime.SelectCard(m.ChooseForAI(0)); runtime.PlaySelected(); runtimeTricks++; }
            else if (m.Phase == MatchPhase.Finished)
            {
                Check(m.Round == 3 && runtimeTricks == 39, "Full runtime match reaches three rounds and 39 tricks");
                StopSmoke("PASS: Unity Play Mode completed 3 rounds / 39 tricks through GameManager, animated deals, AI, face-down placement, simultaneous flips, collection and settlement without runtime errors.");
            }
            else runtime.ContinueMatch();
        }
        catch (Exception error) { StopSmoke("FAIL: " + error); }
    }

    [MenuItem("FOG/Build Web Player")]
    public static void BuildWeb()
    {
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = new[] { "Assets/Scenes/MainMenu.unity", "Assets/Scenes/MainGame.unity" },
            locationPathName = Path.Combine(Path.GetTempPath(), "FOG-Web-Validation"),
            target = BuildTarget.WebGL, options = BuildOptions.Development
        });
        string result = "Web build: " + report.summary.result + "; errors=" + report.summary.totalErrors + "; warnings=" + report.summary.totalWarnings;
        File.AppendAllText(Report, "\n" + result); Debug.Log("FOG " + result);
        if (report.summary.result != BuildResult.Succeeded) throw new Exception(result);
    }
}
