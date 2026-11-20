using System.Collections.Generic;
using System.Linq;

namespace FarmVsForest.Core
{
    /// <summary>
    /// Interaction keywords (prototype, 2026-11-19). Four shared keywords that work the same against every team, because
    /// they only touch things every team has: squares, card effects firing, and a basic resource. Each team gets its
    /// own cute card for each keyword. Off unless <see cref="MatchConfig.keywordCopies"/> is above 0.
    /// <list type="bullet">
    /// <item><b>Sleepy</b>: enemy cards touching it skip their effects every other round.</item>
    /// <item><b>Fence</b>: enemies can't build on empty squares touching it.</item>
    /// <item><b>Nosy</b>: every day, gain 1 of your basic resource for each enemy card touching it.</item>
    /// <item><b>Friendly</b>: every card touching it, yours or theirs, fires its day and night effects twice.</item>
    /// </list>
    /// </summary>
    public static class KeywordCards
    {
        public const string Sleepy = "kw.sleepy";
        public const string Fence = "kw.fence";
        public const string Nosy = "kw.nosy";
        public const string Friendly = "kw.friendly";

        /// <summary>Custom effect id for Nosy.</summary>
        public const string NosyEffect = "kw.nosy";

        public static readonly string[] All = { Sleepy, Fence, Nosy, Friendly };

        /// <summary>The resource each team's starting card makes.</summary>
        public static ResourceType Basic(Team team)
        {
            switch (team)
            {
                case Team.Farm: return ResourceType.Wheat;
                case Team.Forest: return ResourceType.Acorns;
                case Team.Factory: return ResourceType.Parts;
                default: return ResourceType.Bats;
            }
        }

        private static readonly Dictionary<Team, string[]> Names = new Dictionary<Team, string[]>
        {
            // Sleepy, Fence, Nosy, Friendly
            { Team.Farm, new[] { "Lullaby Lamb", "Picket Fence", "Curious Goat", "Picnic Table" } },
            { Team.Forest, new[] { "Shady Oak", "Bramble Hedge", "Busy Bees", "Wildflower Meadow" } },
            { Team.Factory, new[] { "Humming Generator", "Toy Fence", "Recycling Bin", "Music Box" } },
            { Team.DarkForest, new[] { "Sleepy Fog", "Cobweb Curtain", "Peeking Bats", "Moonlit Swing" } },
        };

        /// <summary>The four keyword cards for a team.</summary>
        /// <summary>The keyword cards a team's deck gets under this config (<see cref="MatchConfig.keywordSet"/>).</summary>
        public static List<CardDefinition> ForDeck(Team team, MatchConfig config)
        {
            var all = ForTeam(team);
            if (string.IsNullOrWhiteSpace(config.keywordSet)) return all;
            var wanted = config.keywordSet.Split(',').Select(k => "kw." + k.Trim().ToLowerInvariant()).ToList();
            return all.Where(c => wanted.Any(c.HasTag)).ToList();
        }

        public static List<CardDefinition> ForTeam(Team team)
        {
            var names = Names[team];
            var basic = Basic(team);
            string prefix = "kw." + team.ToString().ToLowerInvariant() + ".";
            return new List<CardDefinition>
            {
                Card(prefix + "sleepy", names[0], team, Sleepy, Cost(basic, 2),
                    "Sleepy: enemy cards touching this skip their effects every other round."),
                Card(prefix + "fence", names[1], team, Fence, Cost(basic, 1),
                    "Fence: enemies can't build on empty squares touching this."),
                Card(prefix + "nosy", names[2], team, Nosy, Cost(basic, 2),
                    "Nosy: every day, gain 1 " + basic + " for each enemy card touching this.",
                    new EffectDefinition(EffectTrigger.Day, EffectKind.Custom, 1, basic) { customEffectId = NosyEffect }),
                Card(prefix + "friendly", names[3], team, Friendly, Cost(basic, 3),
                    "Friendly: every card touching this, yours or theirs, makes things twice."),
            };
        }

        public static IEnumerable<CardDefinition> Catalog() =>
            new[] { Team.Farm, Team.Forest, Team.Factory, Team.DarkForest }.SelectMany(ForTeam);

        public static bool IsKeywordCard(CardDefinition def) => def != null && All.Any(def.HasTag);

        public static void RegisterEffects(EffectRegistry registry) => registry.Register(NosyEffect, new NosyEffectImpl());

        // ---------------------------------------------------------------- rules

        private static bool On(Match match) => match.Config.keywordCopies > 0;

        /// <summary>
        /// Cards a keyword card on <paramref name="square"/> reaches: touching it, or within
        /// <see cref="MatchConfig.keywordReach"/> steps (counted edge to edge) when that's above 1.
        /// </summary>
        public static IEnumerable<CardInstance> Touching(Match match, Coord square)
        {
            int reach = match.Config.keywordReach < 1 ? 1 : match.Config.keywordReach;
            if (reach == 1) return match.Board.Neighbours(square).Select(match.Board.Get).Where(c => c != null);
            return match.Board.AllCards().Where(c => c.Position != square &&
                System.Math.Abs(c.Position.x - square.x) + System.Math.Abs(c.Position.y - square.y) <= reach);
        }

        /// <summary>
        /// With <see cref="MatchConfig.keywordPlaceAnywhere"/>, keyword cards may go on any empty square touching any card,
        /// so you can put a Fence or a Sleepy card right next to the other team.
        /// </summary>
        public static bool CanVisit(Match match, PlayerState player, CardDefinition card, Coord square)
        {
            if (!On(match) || !match.Config.keywordPlaceAnywhere || !IsKeywordCard(card)) return false;
            return match.Board.IsEmpty(square) && match.Board.Neighbours(square).Any(n => match.Board.Get(n) != null);
        }

        /// <summary>Is this card asleep this round (touching an enemy Sleepy card, on an even round)?</summary>
        public static bool IsAsleep(Match match, CardInstance card)
        {
            if (!On(match) || card == null || !card.IsOnBoard) return false;
            int every = match.Config.sleepyEvery < 1 ? 2 : match.Config.sleepyEvery;
            if (match.Round % every != 0) return false;
            return Touching(match, card.Position).Any(n => n.Definition.HasTag(Sleepy) && !n.Owner.IsAlliedWith(card.Owner));
        }

        /// <summary>Does an enemy Fence keep <paramref name="player"/> off this empty square?</summary>
        public static bool IsFencedOff(Match match, PlayerState player, Coord square)
        {
            if (!On(match)) return false;
            return Touching(match, square).Any(n => n.Definition.HasTag(Fence) && !n.Owner.IsAlliedWith(player));
        }

        /// <summary>How many times this card's day and night effects fire: twice next to any Friendly card.</summary>
        public static int Fires(Match match, CardInstance card)
        {
            if (!On(match) || card == null || !card.IsOnBoard || card.Definition.HasTag(Friendly)) return 1;
            return Touching(match, card.Position).Any(n => n.Definition.HasTag(Friendly))
                ? 1 + match.Config.friendlyExtraFires : 1;
        }

        public static int EnemiesTouching(Match match, PlayerState owner, Coord square) =>
            Touching(match, square).Count(n => !n.Owner.IsAlliedWith(owner));

        public class NosyEffectImpl : IEffect
        {
            public void Apply(EffectContext ctx)
            {
                int count = EnemiesTouching(ctx.Match, ctx.Source.Owner, ctx.Source.Position);
                if (count == 0) return;
                foreach (var p in ctx.TargetPlayers)
                    ctx.Match.GainResource(p, ctx.Effect.resource, ctx.Effect.amount * count, ctx.Source);
            }
        }

        // ---------------------------------------------------------------- helpers

        private static List<ResourceAmount> Cost(ResourceType type, int amount) =>
            new List<ResourceAmount> { new ResourceAmount(type, amount) };

        private static CardDefinition Card(string id, string name, Team team, string keyword, List<ResourceAmount> cost,
            string text, params EffectDefinition[] effects) =>
            new CardDefinition
            {
                id = id, displayName = name, team = team, rulesText = text, cost = cost,
                tags = new List<string> { keyword }, effects = effects.ToList(),
            };
    }
}
