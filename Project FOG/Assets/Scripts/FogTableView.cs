using System;
using System.Collections;
using System.Collections.Generic;
using Fog;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Runtime composition keeps the existing scene and sprite GUIDs intact. No Inspector wiring needed.
public sealed class FogTableView : MonoBehaviour
{
    private GameManager game;
    private CardSpriteData art;
    private RectTransform frame;
    private GameObject content;
    private TMP_InputField amountInput;
    private TextMeshProUGUI noticeLabel;
    private int prediction = 3;
    private string bidText = "200";
    private bool rulesOpen;
    private RectTransform rulesDialog, rulesShield;
    private bool closingRules;
    private readonly Dictionary<PlayingCard, RectTransform> handCards = new Dictionary<PlayingCard, RectTransform>();
    private readonly Dictionary<PlayingCard, Vector2> handPositions = new Dictionary<PlayingCard, Vector2>();
    private readonly List<RectTransform> tableCards = new List<RectTransform>();
    private readonly List<RectTransform> seats = new List<RectTransform>();
    private readonly List<TextMeshProUGUI> balances = new List<TextMeshProUGUI>();
    private readonly List<TextMeshProUGUI> resultBalances = new List<TextMeshProUGUI>();
    private Button playButton;
    private TextMeshProUGUI selectionLabel;
    private MatchPhase? displayedPhase;
    private Coroutine invalidBidMotion;
    public bool DialogOpen => rulesOpen;

    private readonly Color ink = new Color(0.025f, 0.105f, 0.055f);
    private readonly Color panel = new Color(0.015f, 0.10f, 0.045f, 0.86f);
    private readonly Color gold = new Color(0.94f, 0.77f, 0.40f);
    private readonly Color white = Color.white;
    private readonly Color muted = new Color(0.78f, 0.87f, 0.74f);

    public void Initialize(GameManager owner, CardSpriteData sprites)
    {
        game = owner; art = sprites;
        var root = new GameObject("FOG Table Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.transform.SetParent(transform, false);
        var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 20;
        var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600, 900); scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        var bg = new GameObject("Background", typeof(RectTransform), typeof(Image)); bg.transform.SetParent(root.transform, false);
        var rect = bg.GetComponent<RectTransform>(); rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
        var background = bg.GetComponent<Image>();
        background.sprite = owner.tableBackground;
        // Match MainMenu's authored Background image and tint.
        background.color = owner.tableBackground != null ? new Color(0, 0.789979f, 1, 1) : ink;
        background.raycastTarget = false;
        var f = new GameObject("Table Layout", typeof(RectTransform)); f.transform.SetParent(root.transform, false);
        frame = f.GetComponent<RectTransform>(); frame.sizeDelta = new Vector2(1600, 900); frame.anchorMin = frame.anchorMax = frame.pivot = new Vector2(0.5f, 0.5f);
    }

    private RectTransform Box(Transform parent, string name, float x, float y, float w, float h)
    {
        var obj = new GameObject(name, typeof(RectTransform)); obj.transform.SetParent(parent, false);
        var rect = obj.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(w, h); return rect;
    }
    private RectTransform Panel(Transform parent, string name, float x, float y, float w, float h, Color color)
    {
        var rect = Box(parent, name, x, y, w, h); rect.gameObject.AddComponent<Image>().color = color; return rect;
    }
    private TextMeshProUGUI Label(Transform parent, string text, float x, float y, float w, float h, float size = 24, Color? color = null)
    {
        var rect = Box(parent, "Label", x, y, w, h); var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = TMP_Settings.defaultFontAsset; label.text = text; label.fontSize = size; label.color = color ?? white;
        label.raycastTarget = false; label.alignment = TextAlignmentOptions.MidlineLeft;
        label.textWrappingMode = TextWrappingModes.Normal; return label;
    }
    private Button Button(Transform parent, string text, float x, float y, float w, float h, Action action, bool active = true, bool accent = false)
    {
        var rect = Panel(parent, text, x, y, w, h, Color.white);
        var image = rect.GetComponent<Image>();
        image.sprite = game.menuButtonSprite; image.type = Image.Type.Sliced;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image; button.interactable = active;
        // Same ColorTint animation values as MainMenu's Start and Quit buttons.
        button.transition = Selectable.Transition.ColorTint;
        button.colors = new ColorBlock {
            normalColor = new Color(0.14294946f, 0.26415092f, 0.040702444f, 0),
            highlightedColor = new Color(0.0f ,0.0f ,0.0f, 0.29411766f),
            pressedColor = new Color(0.14117648f, 0.2627451f, 0.039215688f, 0.5882353f),
            selectedColor = new Color(0.14117648f, 0.2627451f, 0.039215688f, 0.5882353f),
            disabledColor = new Color(0.10f, 0.16f, 0.08f, 0.35f),
            colorMultiplier = 1, fadeDuration = 0.5f
        };
        image.CrossFadeColor(active ? button.colors.normalColor : button.colors.disabledColor, 0, true, true);
        rect.gameObject.AddComponent<FogUIAnimator>();
        button.onClick.AddListener(() => { if (!game.Revealing || text == "Menu") action(); });
        var label = Label(rect, text.ToUpperInvariant(), 8, 0, w - 16, h, w < 80 ? 24 : 22, active ? white : muted * 0.65f);
        label.alignment = TextAlignmentOptions.Center; label.fontStyle = FontStyles.Bold;
        label.enableAutoSizing = true; label.fontSizeMin = 16; label.fontSizeMax = w < 80 ? 24 : 22;
        if (accent)
        {
            var trim = Panel(rect, "Gold action trim", 10, h - 3, w - 20, 2, active ? gold : muted * 0.4f);
            trim.GetComponent<Image>().raycastTarget = false;
        }
        return button;
    }
    private void Clear()
    {
        StopAllCoroutines(); invalidBidMotion = null;
        handCards.Clear(); handPositions.Clear(); tableCards.Clear(); seats.Clear(); balances.Clear(); resultBalances.Clear();
        playButton = null; selectionLabel = null; rulesDialog = null; rulesShield = null; closingRules = false;
        if (content != null) { content.SetActive(false); Destroy(content); }
        content = Box(frame, "Current Phase", 0, 0, 1600, 900).gameObject;
        amountInput = null; noticeLabel = null;
        // Fine gold rails frame the felt without hiding its suit pattern.
        var upper = Panel(Root, "Upper brass rail", 50, 112, 1490, 2, gold * new Color(1, 1, 1, 0.6f));
        upper.GetComponent<Image>().raycastTarget = false;
        var lower = Panel(Root, "Lower brass rail", 50, 851, 1490, 2, gold * new Color(1, 1, 1, 0.6f));
        lower.GetComponent<Image>().raycastTarget = false;
    }
    private Transform Root => content.transform;
    private static string Money(decimal value) => "Rs " + value.ToString("N2", System.Globalization.CultureInfo.InvariantCulture);

    public void ShowSetup()
    {
        Clear(); displayedPhase = null; Header("THE TABLE IS YOURS");
        StartCoroutine(FogUIAnimator.Appear((RectTransform)Root));
        Label(Root, "Predict your tricks.\nMake your fortune.", 160, 230, 1250, 150, 64, gold);
        Label(Root, "An Ace-high card game of calculated bets and simultaneous reveals.\nThree rounds. One richest player. Everyone starts with Rs 3,400.", 165, 410, 1200, 100, 28);
        Label(Root, "CHOOSE YOUR TABLE  /  YOU + AI OPPONENTS", 165, 555, 1200, 40, 21, muted);
        for (int count = 2; count <= 4; count++)
        {
            int captured = count;
            Button(Root, count + " players", 165 + (count - 2) * 340, 625, 300, 75, () => game.StartMatch(captured), true, count == 4);
        }
        Label(Root, "Four players follows the original deal: 13 cards each.\nTwo players: 26 each. Three players: 17 each, one card set aside.", 165, 740, 1250, 65, 22, muted);
        if (rulesOpen) RulesOverlay();
    }
    private void Header(string subtitle)
    {
        Label(Root, "FOG  /  FORTUNE AT THE TABLE", 55, 25, 1070, 45, 32, gold).fontStyle = FontStyles.Bold;
        Label(Root, subtitle, 57, 72, 1150, 32, 18, muted);
        Button(Root, "Rules", 1250, 32, 125, 48, ToggleRules);
        Button(Root, "Menu", 1390, 32, 150, 48, game.MainMenu);
    }
    public void ResetBid() { prediction = 3; bidText = "200"; }
    public void SetNotice(string message) { if (noticeLabel != null) noticeLabel.text = message; }
    public void InvalidBid()
    {
        if (amountInput == null) return;
        if (invalidBidMotion != null) StopCoroutine(invalidBidMotion);
        var rect = amountInput.GetComponent<RectTransform>(); rect.anchoredPosition = new Vector2(850, -325);
        invalidBidMotion = StartCoroutine(Shake(rect));
    }
    private IEnumerator Shake(RectTransform rect)
    {
        Vector2 origin = rect.anchoredPosition;
        yield return FogUIAnimator.Tween(0.3f, t => { if (rect != null) rect.anchoredPosition = origin + Vector2.right * (Mathf.Sin(t * Mathf.PI * 6) * 9 * (1 - t)); });
    }
    public void Submit() => game.SubmitBid(prediction, amountInput != null ? amountInput.text : bidText);

    public void Refresh()
    {
        if (game.Match == null) { ShowSetup(); return; }
        bool phaseChanged = displayedPhase != game.Match.Phase;
        Clear(); FogMatch m = game.Match; displayedPhase = m.Phase;
        Header("ROUND " + m.Round + " / 3     •     TRICK " + m.Trick + " / " + m.CardsPerPlayer + "     •     DICE " + ((int)m.Trump + 1) + "  /  TRUMP: " + m.Trump.ToString().ToUpperInvariant());
        float seatWidth = 1460f / m.Seats.Count;
        for (int i = 0; i < m.Seats.Count; i++)
        {
            Seat s = m.Seats[i]; var p = Panel(Root, s.Name, 55 + seatWidth * i, 125, seatWidth - 14, 115, panel);
            Panel(p, "Seat trim", 0, 0, seatWidth - 14, 2, i == 0 ? gold : muted * new Color(1, 1, 1, 0.45f)).GetComponent<Image>().raycastTarget = false;
            Label(p, s.Name.ToUpperInvariant(), 18, 10, seatWidth - 45, 30, 23, i == 0 ? gold : white);
            seats.Add(p); balances.Add(Label(p, Money(s.Money), 18, 43, seatWidth - 45, 30, 25));
            string detail = s.HasBid ? "Won " + s.Tricks + " / " + s.Prediction + " predicted   |   Bid " + Money(s.Bid) : s.Hand.Count + " cards  |  Awaiting bid";
            Label(p, detail, 18, 80, seatWidth - 45, 26, m.Seats.Count == 4 ? 16 : 19, muted);
        }
        if (m.Phase == MatchPhase.Bidding) Bidding(m);
        else if (m.Phase == MatchPhase.RoundResult || m.Phase == MatchPhase.Finished) Results(m);
        else Playing(m);
        Label(Root, "CASHIER  " + Money(m.Cashier) + "    |    DRAWN TRICKS  " + m.DrawnTricks + (m.SetAside > 0 ? "    |    SET ASIDE  " + m.SetAside + " CARD" : ""), 55, 860, 1470, 25, 17, muted);
        if (phaseChanged && (m.Phase == MatchPhase.Bidding || m.Phase == MatchPhase.RoundResult || m.Phase == MatchPhase.Finished))
            StartCoroutine(FogUIAnimator.Appear((RectTransform)Root));
        if (rulesOpen) RulesOverlay();
    }

    private void Bidding(FogMatch m)
    {
        Label(Root, "CALL YOUR SHOT", 70, 260, 500, 45, 30, gold);
        Label(Root, "Win exactly your prediction to qualify for a payout.", 70, 310, 1300, 36, 24);
        for (int i = 1; i <= m.MaxPrediction; i++)
        {
            int n = i; Button(Root, i.ToString(), 70 + (i - 1) * 62, 365, 54, 52, () => { prediction = n; Refresh(); }, true, prediction == i);
        }
        Label(Root, "YOUR BID (WHOLE RUPEES)", 850, 278, 450, 35, 19, muted);
        var field = Panel(Root, "Bid input", 850, 325, 260, 60, white);
        amountInput = field.gameObject.AddComponent<TMP_InputField>(); amountInput.targetGraphic = field.GetComponent<Image>();
        var viewport = Box(field, "Text Area", 12, 4, 235, 52); viewport.gameObject.AddComponent<RectMask2D>();
        var text = Label(viewport, "", 0, 0, 235, 52, 27, ink);
        amountInput.textViewport = viewport; amountInput.textComponent = text; amountInput.contentType = TMP_InputField.ContentType.IntegerNumber;
        amountInput.characterLimit = 9; amountInput.text = bidText; amountInput.onValueChanged.AddListener(value => bidText = value);
        Button(Root, "All in", 1125, 325, 120, 60, () => { bidText = decimal.Floor(m.Seats[0].Money).ToString(); Refresh(); });
        Button(Root, "Lock bid", 1260, 325, 270, 60, Submit, true, true);
        Button(Root, "Request redeal", 850, 400, 260, 48, game.Redeal, m.Seats[0].CanRedeal && m.Redeals < FogMatch.RedealLimit);
        Label(Root, "No J, Q, K or A? Redeal available before bidding.\nRedeals used: " + m.Redeals + " / " + FogMatch.RedealLimit, 1125, 395, 420, 60, 17, muted);
        noticeLabel = Label(Root, game.Notice, 70, 470, 1460, 45, 23, gold);
        Hand(m, false);
    }

    private void Playing(FogMatch m)
    {
        float start = 800 - m.Seats.Count * 100;
        for (int i = 0; i < m.Seats.Count; i++)
        {
            float x = start + i * 200;
            bool faceUp = m.Phase == MatchPhase.Revealed;
            PlayingCard? c = faceUp ? m.RevealedCards[i] : (PlayingCard?)null;
            var tableCard = DrawCard(Root, c, x + 38, 265, 112, 155, faceUp && m.LastWinner == i, null);
            tableCards.Add(tableCard);
            tableCard.gameObject.SetActive(faceUp);
            Label(Root, m.Seats[i].Name + (faceUp && m.LastWinner == i ? " • WINNER" : ""), x, 425, 195, 30, 20, faceUp && m.LastWinner == i ? gold : muted).alignment = TextAlignmentOptions.Center;
        }
        string status = game.Revealing ? game.Notice : m.Result;
        noticeLabel = Label(Root, status, 70, 470, 1460, 45, 27, gold); noticeLabel.alignment = TextAlignmentOptions.Center;
        Hand(m, m.Phase == MatchPhase.Choosing && !game.Revealing);
        if (m.Phase == MatchPhase.Revealed)
            Button(Root, m.Trick == m.CardsPerPlayer ? "Settle round" : "Next trick", 1190, 790, 340, 55, game.ContinueMatch, true, true);
        else
        {
            selectionLabel = Label(Root, game.Selected.HasValue ? "Selected: " + game.Selected.Value : "Select a card from your hand, then commit it face down.", 70, 793, 1080, 50, 23, muted);
            playButton = Button(Root, game.Revealing ? "Revealing..." : "Play face down", 1190, 790, 340, 55, game.PlaySelected, game.Selected.HasValue && !game.Revealing, true);
        }
    }

    private void Hand(FogMatch m, bool selectable)
    {
        Label(Root, "YOUR HAND  /  " + m.Seats[0].Hand.Count + " CARDS", 70, 525, 1460, 30, 19, muted);
        int count = m.Seats[0].Hand.Count;
        bool twoRows = count > 13;
        int columns = twoRows ? (count + 1) / 2 : count;
        float width = twoRows ? 69 : 92, height = twoRows ? 94 : 126;
        float step = twoRows ? 100 : 108;
        for (int i = 0; i < count; i++)
        {
            PlayingCard card = m.Seats[0].Hand[i]; int col = i % columns; int row = i / columns;
            float x = 800 - ((columns - 1) * step + width) / 2 + col * step;
            bool selected = game.Selected.HasValue && game.Selected.Value.Equals(card);
            var rect = DrawCard(Root, card, x, (twoRows ? 563 : 589) + row * 106, width, height, selected,
                selectable ? (Action)(() => game.SelectCard(card)) : null);
            handCards[card] = rect; handPositions[card] = rect.anchoredPosition;
            rect.gameObject.AddComponent<FogUIAnimator>();
            if (selected) rect.anchoredPosition += Vector2.up * 14;
        }
    }

    private RectTransform DrawCard(Transform parent, PlayingCard? card, float x, float y, float w, float h, bool selected, Action click)
    {
        var border = Panel(parent, card.HasValue ? card.Value.ToString() : "Face down", x, y, w, h, selected ? gold : new Color(0.13f, 0.25f, 0.12f));
        var imageRect = Box(border, "Card artwork", 3, 3, w - 6, h - 6);
        imageRect.anchorMin = Vector2.zero; imageRect.anchorMax = Vector2.one;
        imageRect.offsetMin = new Vector2(3, 3); imageRect.offsetMax = new Vector2(-3, -3);
        var image = imageRect.gameObject.AddComponent<Image>(); image.sprite = SpriteFor(card); image.preserveAspect = true; image.raycastTarget = false;
        if (click != null)
        {
            var button = border.gameObject.AddComponent<Button>(); button.targetGraphic = border.GetComponent<Image>(); button.onClick.AddListener(() => click());
        }
        return border;
    }
    private Sprite SpriteFor(PlayingCard? card)
    {
        if (!card.HasValue) return art.backSprite[0];
        var c = card.Value;
        var list = c.Suit == Suit.Spades ? art.spadeSprites : c.Suit == Suit.Clubs ? art.clubSprites : c.Suit == Suit.Hearts ? art.heartSprites : art.daimondSprites;
        return list[c.Rank - 2];
    }

    private void Results(FogMatch m)
    {
        bool finished = m.Phase == MatchPhase.Finished;
        Label(Root, finished ? "FINAL STANDINGS" : "ROUND " + m.Round + "  /  SETTLEMENT", 70, 265, 1460, 55, 38, gold);
        Label(Root, m.Result, 70, 330, 1460, 60, 27);
        Label(Root, "PLAYER", 90, 420, 230, 35, 20, muted);
        Label(Root, "PREDICTED / WON", 370, 420, 300, 35, 20, muted);
        Label(Root, "BID", 730, 420, 210, 35, 20, muted);
        Label(Root, "RETURN", 1000, 420, 210, 35, 20, muted);
        Label(Root, "BALANCE", 1270, 420, 250, 35, 20, muted);
        for (int i = 0; i < m.Seats.Count; i++)
        {
            Seat s = m.Seats[i]; var row = Panel(Root, "Settlement " + i, 70, 465 + i * 62, 1460, 54, panel);
            Label(row, s.Name, 20, 0, 230, 54, 24, i == 0 ? gold : white);
            Label(row, s.Prediction + " / " + s.Tricks + (s.Tricks == s.Prediction ? "  EXACT" : "  MISS"), 300, 0, 300, 54, 22);
            Label(row, Money(s.Bid), 660, 0, 210, 54, 22);
            Label(row, Money(s.Payout), 930, 0, 210, 54, 22, s.Payout > 0 ? gold : muted);
            resultBalances.Add(Label(row, Money(s.Money), 1200, 0, 250, 54, 22));
        }
        Label(Root, finished ? "Highest balance wins. Equal balances share victory." : "Exact calls rank by predicted tricks: 2x / 1.5x / 1x. Returns include the stake.", 70, 730, 1450, 40, 22, muted);
        if (finished)
        {
            Button(Root, "Play again", 1190, 790, 340, 55, game.Restart, true, true);
            Button(Root, "Change table", 820, 790, 340, 55, () => { rulesOpen = false; game.ChangeTable(); });
        }
        else Button(Root, m.WillEnd ? "See final standings" : "Deal next round", 1190, 790, 340, 55, game.ContinueMatch, true, true);
    }

    public void ToggleRules()
    {
        if (game.Revealing || closingRules) return;
        if (!rulesOpen) { rulesOpen = true; RulesOverlay(); }
        else StartCoroutine(CloseRules());
    }
    private IEnumerator CloseRules()
    {
        closingRules = true;
        yield return FogUIAnimator.Appear(rulesDialog, false);
        if (rulesDialog != null) Destroy(rulesDialog.gameObject);
        if (rulesShield != null) Destroy(rulesShield.gameObject);
        rulesOpen = false; closingRules = false;
    }
    public void UpdateSelection()
    {
        foreach (var pair in handCards)
        {
            bool chosen = game.Selected.HasValue && pair.Key.Equals(game.Selected.Value);
            pair.Value.GetComponent<UnityEngine.UI.Image>().color = chosen ? gold : new Color(0.13f, 0.25f, 0.12f);
            pair.Value.GetComponent<FogUIAnimator>().Lift(handPositions[pair.Key] + (chosen ? Vector2.up * 14 : Vector2.zero));
        }
        if (selectionLabel != null) selectionLabel.text = "Selected: " + game.Selected;
        if (playButton != null)
        {
            playButton.interactable = game.Selected.HasValue && !game.Revealing;
            playButton.GetComponentInChildren<TextMeshProUGUI>().color = playButton.interactable ? white : muted * 0.65f;
            var trim = playButton.transform.Find("Gold action trim");
            if (trim != null) trim.GetComponent<UnityEngine.UI.Image>().color = playButton.interactable ? gold : muted * 0.4f;
        }
    }
    private void Artwork(RectTransform card, PlayingCard? value)
    {
        card.GetChild(0).GetComponent<UnityEngine.UI.Image>().sprite = SpriteFor(value);
    }
    public IEnumerator Deal()
    {
        Refresh();
        foreach (var pair in handCards) { pair.Value.gameObject.SetActive(false); Artwork(pair.Value, null); }
        var deck = DrawCard(Root, null, 745, 445, 70, 96, false, null);
        deck.name = "Animated deck";
        int count = game.Match.CardsPerPlayer, players = game.Match.Seats.Count;
        // Overlapping flights keep a 52-card deal brisk while visibly visiting every seat.
        var flights = new List<RectTransform>();
        var targets = new List<Vector2>();
        var human = new List<RectTransform>();
        for (int n = 0; n < count; n++) for (int seat = 0; seat < players; seat++)
        {
            var ghost = DrawCard(Root, null, 745, 445, 48, 66, false, null);
            ghost.gameObject.SetActive(false); flights.Add(ghost);
            RectTransform destination = seat == 0 ? handCards[game.Match.Seats[0].Hand[n]] : null;
            targets.Add(destination != null ? destination.anchoredPosition : seats[seat].anchoredPosition + new Vector2(50 + n * 2, -24));
            human.Add(destination);
        }
        const float spacing = 0.025f, flight = 0.27f;
        float duration = flights.Count * spacing + flight;
        for (float elapsed = 0; elapsed < duration; elapsed += Time.unscaledDeltaTime)
        {
            for (int i = 0; i < flights.Count; i++)
            {
                float t = Mathf.Clamp01((elapsed - i * spacing) / flight);
                flights[i].gameObject.SetActive(elapsed >= i * spacing && t < 1);
                flights[i].anchoredPosition = Vector2.Lerp(new Vector2(745, -445), targets[i], t) + Vector2.up * (Mathf.Sin(t * Mathf.PI) * 40);
                flights[i].sizeDelta = Vector2.Lerp(new Vector2(48, 66), human[i] != null ? human[i].sizeDelta : new Vector2(48, 66), t);
                flights[i].localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * Mathf.PI) * (i % 2 == 0 ? 12 : -12));
                if (human[i] != null && t >= 1) human[i].gameObject.SetActive(true);
            }
            yield return null;
        }
        Destroy(deck.gameObject);
        foreach (var f in flights) Destroy(f.gameObject);
        foreach (var pair in handCards) pair.Value.gameObject.SetActive(true);
        yield return FlipHand();
    }
    private IEnumerator FlipHand()
    {
        yield return FogUIAnimator.Tween(0.16f, t => { foreach (var pair in handCards) pair.Value.localScale = new Vector3(1 - t, 1, 1); });
        foreach (var pair in handCards) Artwork(pair.Value, pair.Key);
        yield return FogUIAnimator.Tween(0.16f, t => { foreach (var pair in handCards) pair.Value.localScale = new Vector3(t, 1, 1); });
    }
    public IEnumerator PlaceCards(PlayingCard[] choices)
    {
        SetNotice("Cards locked. Playing face down...");
        if (playButton != null) playButton.interactable = false;
        var source = handCards[choices[0]];
        source.GetComponent<FogUIAnimator>().StopAllCoroutines();
        yield return FogUIAnimator.Flip(source, () => Artwork(source, null));
        var origins = new Vector2[choices.Length];
        for (int i = 0; i < choices.Length; i++)
        {
            origins[i] = i == 0 ? source.anchoredPosition : seats[i].anchoredPosition + new Vector2(60, -30);
            Artwork(tableCards[i], null); tableCards[i].gameObject.SetActive(true);
        }
        source.gameObject.SetActive(false);
        yield return FogUIAnimator.Tween(0.42f, t => {
            for (int i = 0; i < choices.Length; i++)
            {
                tableCards[i].anchoredPosition = Vector2.Lerp(origins[i], new Vector2(838 - choices.Length * 100 + i * 200, -265), t) + Vector2.up * (Mathf.Sin(t * Mathf.PI) * 30);
                tableCards[i].sizeDelta = Vector2.Lerp(i == 0 ? source.sizeDelta : new Vector2(64, 88), new Vector2(112, 155), t);
            }
        });
        yield return new WaitForSecondsRealtime(0.18f);
    }
    public IEnumerator RevealCards(PlayingCard[] choices)
    {
        SetNotice("Revealing together...");
        yield return FogUIAnimator.Tween(0.17f, t => { foreach (var card in tableCards) card.localScale = new Vector3(1 - t, 1, 1); });
        for (int i = 0; i < choices.Length; i++) Artwork(tableCards[i], choices[i]);
        yield return FogUIAnimator.Tween(0.17f, t => { foreach (var card in tableCards) card.localScale = new Vector3(t, 1, 1); });
        SetNotice(game.Match.Result);
        int winner = game.Match.LastWinner;
        if (winner >= 0)
        {
            tableCards[winner].GetComponent<UnityEngine.UI.Image>().color = gold;
            yield return FogUIAnimator.Pulse(tableCards[winner]);
            yield return FogUIAnimator.Pulse(seats[winner], 0.3f);
        }
        else yield return new WaitForSecondsRealtime(0.35f);
    }
    public IEnumerator CollectCards()
    {
        Vector2 destination = game.Match.LastWinner < 0 ? new Vector2(80, -850) : seats[game.Match.LastWinner].anchoredPosition + new Vector2(50, -25);
        var origins = new Vector2[tableCards.Count];
        for (int i = 0; i < origins.Length; i++) origins[i] = tableCards[i].anchoredPosition;
        yield return FogUIAnimator.Tween(0.38f, t => {
            for (int i = 0; i < origins.Length; i++)
            {
                tableCards[i].anchoredPosition = Vector2.Lerp(origins[i], destination, t);
                tableCards[i].localScale = Vector3.one * (1 - t * 0.8f);
            }
        });
    }
    public IEnumerator Payouts(decimal[] before)
    {
        for (int i = 0; i < before.Length; i++)
        {
            balances[i].text = Money(before[i]); resultBalances[i].text = Money(before[i]);
        }
        yield return new WaitForSecondsRealtime(0.3f);
        for (int i = 0; i < before.Length; i++)
        {
            int seat = i; decimal paid = game.Match.Seats[i].Payout;
            if (paid <= 0) continue;
            var chips = new List<RectTransform>();
            for (int n = 0; n < 5; n++)
            {
                var chip = Label(Root, "●", 90 + n * 12, 805, 36, 36, 36, n % 2 == 0 ? gold : white).rectTransform;
                chips.Add(chip);
            }
            Vector2 destination = seats[i].anchoredPosition + new Vector2(150, -45);
            var popup = Label(Root, "+ " + Money(paid), destination.x - 80, -destination.y + 20, 230, 40, 25, gold);
            popup.fontStyle = FontStyles.Bold;
            Vector2 popupOrigin = popup.rectTransform.anchoredPosition;
            yield return FogUIAnimator.Tween(0.7f, t => {
                for (int n = 0; n < chips.Count; n++) chips[n].anchoredPosition = Vector2.Lerp(new Vector2(90 + n * 12, -805), destination + Vector2.right * n * 6, t) + Vector2.up * (Mathf.Sin(t * Mathf.PI) * 70);
                decimal balance = before[seat] + paid * (decimal)t;
                balances[seat].text = Money(balance); resultBalances[seat].text = Money(balance);
                popup.rectTransform.anchoredPosition = popupOrigin + Vector2.up * (t * 35);
            });
            balances[i].text = Money(game.Match.Seats[i].Money); resultBalances[i].text = balances[i].text;
            foreach (var chip in chips) Destroy(chip.gameObject);
            Destroy(popup.gameObject);
            yield return FogUIAnimator.Pulse(seats[i], 0.25f);
        }
    }
    public IEnumerator Celebrate()
    {
        decimal best = 0;
        foreach (Seat seat in game.Match.Seats) best = Math.Max(best, seat.Money);
        var particles = new List<RectTransform>();
        for (int n = 0; n < 36; n++)
        {
            var spark = Panel(Root, "Gold celebration", 110 + n * 39, 260, 5, 12, n % 3 == 0 ? white : gold);
            spark.GetComponent<UnityEngine.UI.Image>().raycastTarget = false; particles.Add(spark);
        }
        yield return FogUIAnimator.Tween(1.1f, t => {
            for (int n = 0; n < particles.Count; n++)
            {
                particles[n].anchoredPosition = new Vector2(110 + n * 39 + Mathf.Sin(n + t * 8) * 25, -260 - t * (300 + n % 5 * 35));
                particles[n].localRotation = Quaternion.Euler(0, 0, t * (n % 2 == 0 ? 360 : -360));
                particles[n].GetComponent<UnityEngine.UI.Image>().color = Color.Lerp(gold, new Color(gold.r, gold.g, gold.b, 0), t);
            }
            for (int i = 0; i < seats.Count; i++) if (game.Match.Seats[i].Money == best) seats[i].localScale = Vector3.one * (1 + Mathf.Sin(t * Mathf.PI) * 0.035f);
        });
        foreach (var particle in particles) Destroy(particle.gameObject);
    }
    public IEnumerator Dismiss() { yield return FogUIAnimator.Appear((RectTransform)Root, false); }

    private void RulesOverlay()
    {
        rulesShield = Panel(Root, "Rules input shield", 0, 0, 1600, 900, new Color(0, 0, 0, 0.85f));
        var overlay = Panel(Root, "Rules overlay", 100, 110, 1400, 730, ink);
        rulesDialog = overlay; StartCoroutine(FogUIAnimator.Appear(overlay));
        Panel(overlay, "Rules brass trim", 0, 0, 1400, 3, gold).GetComponent<Image>().raycastTarget = false;
        Label(overlay, "HOW TO PLAY", 40, 22, 1250, 55, 38, gold);
        Label(overlay,
            "1. Every player starts with Rs 3,400. The dice picks trump each round.\n\n" +
            "2. Predict 1–12 tricks and bid whole rupees. You must hit your prediction exactly.\n\n" +
            "3. Choose one card and play it face down. All cards reveal together.\n    Trump beats other suits; otherwise highest rank wins. Ace is high.\n    A tie for highest non-trump card draws: nobody claims that trick.\n\n" +
            "4. After every card is played, successful predictions rank highest first.\n    Returns: 2x, 1.5x, 1x; fourth distinct rank gets no return. Tied calls share a rank.\n    If everyone calls the same number and succeeds, all bids go to the cashier.\n\n" +
            "5. Play three rounds, or stop when a player is bankrupt after settlement.\n    Most money wins; tied balances share victory.\n\n" +
            "No J/Q/K/A? Request a full redeal before bidding (up to three per round).\nAny card may be played. Digital payouts retain half-rupees; no rounding loss.",
            40, 95, 1320, 540, 25);
        Button(overlay, "Back to table", 1020, 650, 330, 55, ToggleRules, true, true);
    }
}
