using System;
using System.Collections.Generic;
using System.Linq;

namespace Fog
{
    public enum Suit { Spades, Clubs, Hearts, Diamonds }
    public enum MatchPhase { Bidding, Choosing, Revealed, RoundResult, Finished }

    public readonly struct PlayingCard : IEquatable<PlayingCard>
    {
        public readonly Suit Suit;
        public readonly int Rank;
        public PlayingCard(Suit suit, int rank) { Suit = suit; Rank = rank; }
        public bool Equals(PlayingCard other) => Suit == other.Suit && Rank == other.Rank;
        public override bool Equals(object obj) => obj is PlayingCard other && Equals(other);
        public override int GetHashCode() => (int)Suit * 16 + Rank;
        public string RankLabel => Rank == 14 ? "A" : Rank == 13 ? "K" : Rank == 12 ? "Q" : Rank == 11 ? "J" : Rank.ToString();
        public override string ToString() => RankLabel + " of " + Suit;
    }

    public sealed class Seat
    {
        public string Name { get; }
        public decimal Money { get; internal set; } = FogMatch.StartingMoney;
        public int Prediction { get; internal set; }
        public decimal Bid { get; internal set; }
        public int Tricks { get; internal set; }
        public decimal Payout { get; internal set; }
        public bool HasBid { get; internal set; }
        internal readonly List<PlayingCard> Cards = new List<PlayingCard>();
        public IReadOnlyList<PlayingCard> Hand => Cards.AsReadOnly();
        public bool CanRedeal => !Cards.Any(c => c.Rank >= 11);
        internal Seat(string name) { Name = name; }
    }

    public static class FogRules
    {
        // A trump always outranks a non-trump. Only a tie at the winning rank draws.
        public static int TrickWinner(IReadOnlyList<PlayingCard> cards, Suit trump)
        {
            if (cards == null || cards.Count == 0) throw new ArgumentException("A trick needs cards.");
            int best = -1, winner = -1;
            bool tied = false;
            for (int i = 0; i < cards.Count; i++)
            {
                int score = cards[i].Rank + (cards[i].Suit == trump ? 100 : 0);
                if (score > best) { best = score; winner = i; tied = false; }
                else if (score == best) tied = true;
            }
            return tied ? -1 : winner;
        }

        public static decimal[] Payouts(int[] predictions, int[] tricks, decimal[] bids)
        {
            if (predictions.Length != tricks.Length || tricks.Length != bids.Length)
                throw new ArgumentException("Every player needs a prediction, trick count and bid.");
            var payouts = new decimal[bids.Length];
            var eligible = Enumerable.Range(0, bids.Length).Where(i => predictions[i] == tricks[i]).ToList();
            if (eligible.Count == bids.Length && predictions.Distinct().Count() == 1) return payouts;
            // Dense ranking: equal successful predictions share the same multiplier.
            var ranks = eligible.Select(i => predictions[i]).Distinct().OrderByDescending(n => n).ToList();
            foreach (int i in eligible)
            {
                int place = ranks.IndexOf(predictions[i]);
                decimal multiplier = place == 0 ? 2m : place == 1 ? 1.5m : place == 2 ? 1m : 0m;
                payouts[i] = bids[i] * multiplier;
            }
            return payouts;
        }
    }

    public sealed class FogMatch
    {
        public const decimal StartingMoney = 3400m;
        public const decimal TotalCurrency = 34000m;
        public const int RoundLimit = 3;
        public const int RedealLimit = 3;
        private readonly Random random;
        private readonly List<Seat> seats = new List<Seat>();
        private PlayingCard?[] committed;
        private readonly List<PlayingCard> revealed = new List<PlayingCard>();
        public IReadOnlyList<Seat> Seats => seats.AsReadOnly();
        public IReadOnlyList<PlayingCard> RevealedCards => revealed.AsReadOnly();
        public MatchPhase Phase { get; private set; }
        public Suit Trump { get; private set; }
        public int Round { get; private set; }
        public int Trick { get; private set; }
        public int CardsPerPlayer => 52 / seats.Count;
        public int SetAside => 52 % seats.Count;
        public int Redeals { get; private set; }
        public int DrawnTricks { get; private set; }
        public int LastWinner { get; private set; } = -1;
        public decimal Cashier { get; private set; }
        public decimal HouseCredit { get; private set; }
        public string Result { get; private set; }
        public bool WillEnd => Round >= RoundLimit || seats.Any(s => s.Money < 1m);
        public int MaxPrediction => Math.Min(12, CardsPerPlayer);

        public FogMatch(int count = 4, int? seed = null)
        {
            if (count < 2 || count > 4) throw new ArgumentOutOfRangeException(nameof(count));
            random = seed.HasValue ? new Random(seed.Value) : new Random();
            for (int i = 0; i < count; i++) seats.Add(new Seat(i == 0 ? "You" : "Player " + (i + 1)));
            Cashier = TotalCurrency - count * StartingMoney;
            BeginRound();
        }

        private void BeginRound()
        {
            Round++;
            Redeals = 0;
            foreach (Seat s in seats) { s.Prediction = 0; s.Bid = 0; s.Tricks = 0; s.Payout = 0; s.HasBid = false; }
            Deal();
        }

        private void Deal()
        {
            var deck = new List<PlayingCard>();
            for (int suit = 0; suit < 4; suit++)
                for (int rank = 2; rank <= 14; rank++) deck.Add(new PlayingCard((Suit)suit, rank));
            for (int i = deck.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                PlayingCard temp = deck[i]; deck[i] = deck[j]; deck[j] = temp;
            }
            foreach (Seat s in seats) s.Cards.Clear();
            for (int i = 0; i < CardsPerPlayer * seats.Count; i++) seats[i % seats.Count].Cards.Add(deck[i]);
            foreach (Seat s in seats) s.Cards.Sort((a, b) => a.Suit != b.Suit ? a.Suit.CompareTo(b.Suit) : a.Rank.CompareTo(b.Rank));
            Trump = (Suit)random.Next(4);
            Trick = 1; DrawnTricks = 0; LastWinner = -1;
            committed = new PlayingCard?[seats.Count];
            revealed.Clear(); Result = "Place your prediction and bid."; Phase = MatchPhase.Bidding;
        }

        public bool RequestRedeal(int player)
        {
            if (player < 0 || player >= seats.Count || Phase != MatchPhase.Bidding || seats.Any(s => s.HasBid)
                || !seats[player].CanRedeal || Redeals >= RedealLimit) return false;
            Redeals++;
            Deal();
            return true;
        }

        public bool TryBid(int player, int prediction, decimal amount, out string error)
        {
            error = null;
            if (player < 0 || player >= seats.Count || Phase != MatchPhase.Bidding || seats[player].HasBid)
                error = "Bidding is closed for this player.";
            else if (prediction < 1 || prediction > MaxPrediction) error = "Choose a prediction from 1 to " + MaxPrediction + ".";
            else if (amount < 1 || amount > seats[player].Money || decimal.Truncate(amount) != amount)
                error = "Bid a whole rupee, from 1 up to your balance.";
            if (error != null) return false;
            Seat s = seats[player]; s.Prediction = prediction; s.Bid = amount; s.Money -= amount; s.HasBid = true;
            Cashier += amount;
            if (seats.All(p => p.HasBid)) { Phase = MatchPhase.Choosing; Result = "Choose a card. All players reveal together."; }
            return true;
        }

        public void BidForAI(int player)
        {
            Seat s = seats[player];
            double strength = s.Cards.Sum(c => (c.Suit == Trump ? 0.45 : 0.05) + (c.Rank >= 11 ? (c.Rank - 10) * 0.13 : 0));
            int prediction = Math.Max(1, Math.Min(MaxPrediction, (int)Math.Round(strength)));
            decimal amount = Math.Max(1m, decimal.Floor(s.Money * (0.08m + (decimal)random.NextDouble() * 0.12m)));
            if (!TryBid(player, prediction, amount, out string error)) throw new InvalidOperationException(error);
        }

        // Uses only this seat's hand, public trump and its own remaining target, never another commitment.
        public PlayingCard ChooseForAI(int player)
        {
            Seat s = seats[player];
            if (s.Cards.Count == 0) throw new InvalidOperationException("No cards remain.");
            var ordered = s.Cards.OrderBy(c => c.Rank + (c.Suit == Trump ? 20 : 0)).ToList();
            int needed = s.Prediction - s.Tricks;
            if (needed <= 0) return ordered[0];
            if (needed >= s.Cards.Count || random.NextDouble() < (double)needed / s.Cards.Count + 0.25)
                return ordered[ordered.Count - 1];
            return ordered[Math.Min(ordered.Count - 1, random.Next(Math.Max(1, ordered.Count / 2)))];
        }

        public bool Commit(int player, PlayingCard card)
        {
            if (Phase != MatchPhase.Choosing || player < 0 || player >= seats.Count || committed[player].HasValue
                || !seats[player].Cards.Contains(card)) return false;
            committed[player] = card;
            seats[player].Cards.Remove(card);
            if (committed.All(c => c.HasValue))
            {
                revealed.Clear(); revealed.AddRange(committed.Select(c => c.Value));
                LastWinner = FogRules.TrickWinner(revealed, Trump);
                if (LastWinner >= 0) { seats[LastWinner].Tricks++; Result = seats[LastWinner].Name + " won trick " + Trick + "."; }
                else { DrawnTricks++; Result = "Draw! The cashier collects these cards. No trick awarded."; }
                Phase = MatchPhase.Revealed;
            }
            return true;
        }

        public void Continue()
        {
            if (Phase == MatchPhase.Revealed)
            {
                if (seats.All(s => s.Cards.Count == 0)) Settle();
                else { Trick++; committed = new PlayingCard?[seats.Count]; revealed.Clear(); Phase = MatchPhase.Choosing; Result = "Choose your next card."; }
            }
            else if (Phase == MatchPhase.RoundResult)
            {
                if (WillEnd)
                {
                    Phase = MatchPhase.Finished;
                    decimal most = seats.Max(s => s.Money);
                    var winners = seats.Where(s => s.Money == most).Select(s => s.Name).ToArray();
                    Result = string.Join(" & ", winners) + (winners.Length > 1 ? " share the win!" : " won the match!");
                }
                else BeginRound();
            }
        }

        private void Settle()
        {
            var payouts = FogRules.Payouts(seats.Select(s => s.Prediction).ToArray(), seats.Select(s => s.Tricks).ToArray(), seats.Select(s => s.Bid).ToArray());
            // The document promises fixed payouts but has no insolvent-cashier rule: house covers a shortfall.
            decimal shortfall = Math.Max(0, payouts.Sum() - Cashier);
            Cashier += shortfall; HouseCredit += shortfall;
            for (int i = 0; i < seats.Count; i++) { seats[i].Payout = payouts[i]; seats[i].Money += payouts[i]; Cashier -= payouts[i]; }
            Result = payouts.All(p => p == 0) ? "No payouts. All bids stay with the cashier." : "Round settled. Payouts include your original stake.";
            Phase = MatchPhase.RoundResult;
        }
    }
}
