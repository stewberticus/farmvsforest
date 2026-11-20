using System.Linq;
using FarmVsForest.Core;
using NUnit.Framework;
using static FarmVsForest.Tests.TestHelpers;

namespace FarmVsForest.Tests
{
    /// <summary>Interaction keywords prototype (Sleepy, Fence, Nosy, Friendly), 2026-11-19. Off by default.</summary>
    public class KeywordTests
    {
        private static readonly CardDefinition Field = Card("field", 0, null, Gain(EffectTrigger.Day, ResourceType.Wheat));

        private static Match WithKeywords(int copies = 1)
        {
            var config = SimpleConfig(Card("free"));
            config.keywordCopies = copies;
            return Started(config);
        }

        private static CardDefinition Kw(Team team, string tag) => KeywordCards.ForTeam(team).First(c => c.HasTag(tag));

        [Test]
        public void Off_ByDefault_AddsNothingToDecks()
        {
            var m = Started(SimpleConfig(Card("free")));
            Assert.IsFalse(m.Players[0].Deck.Concat(m.Players[0].Hand).Any(c => KeywordCards.IsKeywordCard(c.Definition)));
        }

        [Test]
        public void On_AddsFourKeywordCardsPerCopy()
        {
            var m = WithKeywords(2);
            int count = m.Players[0].Deck.Concat(m.Players[0].Hand).Count(c => KeywordCards.IsKeywordCard(c.Definition));
            Assert.AreEqual(8, count);
        }

        [Test]
        public void Fence_KeepsEnemiesOffTouchingSquares()
        {
            var m = WithKeywords();
            Put(m, 0, Field, 2, 2);
            Put(m, 1, Field, 2, 4);
            Put(m, 0, Kw(Team.Farm, KeywordCards.Fence), 3, 3);
            Assert.IsFalse(m.CanPlaceOn(m.Players[1], Field, new Coord(2, 3)), "touches the enemy fence");
            Assert.IsTrue(m.CanPlaceOn(m.Players[0], Field, new Coord(2, 3)), "own fence doesn't block");
        }

        [Test]
        public void Sleepy_SkipsTouchingEnemyEffectsEveryOtherRound()
        {
            var m = WithKeywords();
            var field = Put(m, 1, Field, 2, 2);
            Put(m, 0, Kw(Team.Farm, KeywordCards.Sleepy), 2, 3);
            int awake = 0, asleep = 0;
            for (int i = 0; i < 4; i++)
            {
                if (KeywordCards.IsAsleep(m, field)) asleep++; else awake++;
                PassRound(m);
            }
            Assert.AreEqual(2, awake);
            Assert.AreEqual(2, asleep);
        }

        [Test]
        public void Nosy_GainsBasicResourcePerTouchingEnemyCard()
        {
            var m = WithKeywords();
            Put(m, 0, Kw(Team.Farm, KeywordCards.Nosy), 2, 2);
            Put(m, 1, Field, 2, 3);
            Put(m, 1, Field, 3, 2);
            int before = m.Players[0].Resources.Get(ResourceType.Wheat);
            PassRound(m);
            Assert.AreEqual(before + 2, m.Players[0].Resources.Get(ResourceType.Wheat));
        }

        [Test]
        public void Friendly_DoublesTouchingCardsForBothPlayers()
        {
            var m = WithKeywords();
            Put(m, 0, Kw(Team.Farm, KeywordCards.Friendly), 2, 2);
            Put(m, 0, Field, 2, 3);
            Put(m, 1, Field, 3, 2);
            int mine = m.Players[0].Resources.Get(ResourceType.Wheat), theirs = m.Players[1].Resources.Get(ResourceType.Wheat);
            PassRound(m);
            Assert.AreEqual(mine + 2, m.Players[0].Resources.Get(ResourceType.Wheat));
            Assert.AreEqual(theirs + 2, m.Players[1].Resources.Get(ResourceType.Wheat));
        }

        [Test]
        public void PlaceAnywhere_LetsKeywordCardsGoNextToEnemies()
        {
            var m = WithKeywords();
            m.Config.keywordPlaceAnywhere = true;
            Put(m, 1, Field, 3, 3);
            var fence = Kw(Team.Farm, KeywordCards.Fence);
            Assert.IsTrue(m.CanPlaceOn(m.Players[0], fence, new Coord(3, 2)));
            Assert.IsFalse(m.CanPlaceOn(m.Players[0], Field, new Coord(3, 2)), "normal cards still need your own card");
        }
    }
}
