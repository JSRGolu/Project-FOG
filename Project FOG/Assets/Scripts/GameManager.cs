using System.Collections;
using Fog;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public GameObject cardPrefab;
    [Header("Casino presentation")]
    public Sprite tableBackground;
    public Sprite menuButtonSprite;

    public FogMatch Match { get; private set; }
    public PlayingCard? Selected { get; private set; }
    public bool Revealing { get; private set; }
    public string Notice { get; private set; } = "";
    public FogTableView Table { get; private set; }
    private int playerCount = 4;

    private void Start()
    {
        Card source = cardPrefab != null ? cardPrefab.GetComponent<Card>() : null;
        if (source == null || source.cardSpriteData == null)
        {
            Debug.LogError("FOG: Assign the Card prefab and its CardSpriteData to GameManager.");
            enabled = false;
            return;
        }
        Table = gameObject.AddComponent<FogTableView>();
        Table.Initialize(this, source.cardSpriteData);
        Table.ShowSetup();
    }

    public void StartMatch(int count)
    {
        StopAllCoroutines();
        playerCount = count; Revealing = false; Selected = null; Notice = "";
        Match = new FogMatch(count);
        ProcessAIRedeals();
        Table.ResetBid();
        StartCoroutine(Deal());
    }

    private IEnumerator Deal()
    {
        Revealing = true;
        yield return Table.Deal();
        Revealing = false;
    }

    private void ProcessAIRedeals()
    {
        for (int i = 1; i < Match.Seats.Count && Match.Redeals < FogMatch.RedealLimit; i++)
        {
            if (Match.Seats[i].CanRedeal && Match.RequestRedeal(i))
            { Notice = "An opponent requested a no-face-card redeal."; i = 0; }
        }
    }

    public void Redeal()
    {
        if (!Revealing && Match != null && Match.RequestRedeal(0))
        {
            Selected = null; Notice = "All hands redealt and trump rerolled.";
            ProcessAIRedeals(); Table.ResetBid(); StartCoroutine(Deal());
        }
    }

    public void SubmitBid(int prediction, string amount)
    {
        if (Match == null || Revealing) return;
        if (!decimal.TryParse(amount, System.Globalization.NumberStyles.Number,
            System.Globalization.CultureInfo.InvariantCulture, out decimal bid))
        { Notice = "Enter a whole-rupee bid."; Table.SetNotice(Notice); Table.InvalidBid(); return; }
        if (!Match.TryBid(0, prediction, bid, out string error))
        { Notice = error; Table.SetNotice(Notice); Table.InvalidBid(); return; }
        for (int i = 1; i < Match.Seats.Count; i++) Match.BidForAI(i);
        Notice = ""; StartCoroutine(CloseBidding());
    }

    private IEnumerator CloseBidding()
    {
        Revealing = true;
        yield return Table.Dismiss();
        Revealing = false; Table.Refresh();
    }

    public void SelectCard(PlayingCard card)
    {
        if (Match == null || Match.Phase != MatchPhase.Choosing || Revealing || !ContainsHumanCard(card)) return;
        Selected = card; Table.UpdateSelection();
    }

    private bool ContainsHumanCard(PlayingCard card)
    {
        foreach (PlayingCard candidate in Match.Seats[0].Hand) if (candidate.Equals(card)) return true;
        return false;
    }

    public void PlaySelected()
    {
        if (Match == null || Match.Phase != MatchPhase.Choosing || Revealing || !Selected.HasValue) return;
        StartCoroutine(RevealTrick());
    }

    private IEnumerator RevealTrick()
    {
        var choices = new PlayingCard[Match.Seats.Count];
        // Opponents decide before the human commitment becomes visible.
        for (int i = 1; i < choices.Length; i++) choices[i] = Match.ChooseForAI(i);
        choices[0] = Selected.Value;
        Revealing = true; Notice = "Cards locked. Revealing together...";
        yield return Table.PlaceCards(choices);
        for (int i = 0; i < choices.Length; i++) Match.Commit(i, choices[i]);
        yield return Table.RevealCards(choices);
        Selected = null; Revealing = false; Notice = ""; Table.Refresh();
    }

    public void ContinueMatch()
    {
        if (Match == null || Revealing) return;
        StartCoroutine(Advance());
    }
    private IEnumerator Advance()
    {
        Revealing = true;
        int previousRound = Match.Round;
        var before = new decimal[Match.Seats.Count];
        for (int i = 0; i < before.Length; i++) before[i] = Match.Seats[i].Money;
        if (Match.Phase == MatchPhase.Revealed) yield return Table.CollectCards();
        else yield return Table.Dismiss();
        Match.Continue(); Selected = null; Notice = "";
        if (Match.Round != previousRound)
        {
            ProcessAIRedeals(); Table.ResetBid(); yield return Table.Deal();
        }
        else
        {
            Table.Refresh();
            if (Match.Phase == MatchPhase.RoundResult) yield return Table.Payouts(before);
            else if (Match.Phase == MatchPhase.Finished) yield return Table.Celebrate();
        }
        Revealing = false;
        // Choosing controls are created while the sequence is locked; unlock only at its end.
        if (Match.Phase == MatchPhase.Choosing) Table.Refresh();
    }

    private void OnDisable() { StopAllCoroutines(); Revealing = false; }

    public void Restart() => StartMatch(playerCount);
    public void ChangeTable() { StopAllCoroutines(); Match = null; Selected = null; Revealing = false; Table.ShowSetup(); }
    public void MainMenu() { StopAllCoroutines(); SceneManager.LoadScene("MainMenu"); }

}
