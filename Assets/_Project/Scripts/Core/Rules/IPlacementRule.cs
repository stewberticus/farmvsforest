using System.Linq;

namespace FarmVsForest.Core
{
    /// <summary>Decides which squares a player may put a card on. Swap this out to try different rules.</summary>
    public interface IPlacementRule
    {
        bool CanPlace(Match match, PlayerState player, CardDefinition card, Coord square);
    }

    /// <summary>
    /// The game's rule: the square must be empty and touch one of your own cards (edge to edge, using the board's
    /// adjacency). Your territory grows outward from your starting corner card. A player with nothing on the board
    /// (only possible when starting cards are turned off) may place on their corner square.
    /// </summary>
    public class TouchOwnCardPlacement : IPlacementRule
    {
        /// <summary>
        /// How far onto your own side a square is: distance to the nearest enemy corner minus distance to your corner.
        /// Positive = your half, 0 = the middle diagonal, negative = the other team's half.
        /// </summary>
        public static int Side(Match match, PlayerState player, Coord square)
        {
            var b = match.Board;
            int Dist(PlayerState p)
            {
                var c = p.Corner.ToCoord(b.Width, b.Height);
                return System.Math.Abs(c.x - square.x) + System.Math.Abs(c.y - square.y);
            }
            int enemy = match.Players.Where(p => !p.IsAlliedWith(player)).Select(Dist).DefaultIfEmpty(int.MaxValue).Min();
            return enemy == int.MaxValue ? 99 : enemy - Dist(player);
        }

        public bool CanPlace(Match match, PlayerState player, CardDefinition card, Coord square)
        {
            var board = match.Board;
            if (!board.IsEmpty(square)) return false;
            switch (match.Config.placementMode)
            {
                case PlacementMode.Anywhere:
                    return true;
                case PlacementMode.TouchAny:
                    if (board.Neighbours(square).Any(n => board.Get(n) != null)) return true;
                    break;
                case PlacementMode.TouchAnyOwnHalf:
                    // Next to any card, but only on your side of the board (the middle diagonal counts as both sides).
                    if (Side(match, player, square) >= 0 && board.Neighbours(square).Any(n => board.Get(n) != null)) return true;
                    break;
                case PlacementMode.TouchAnyMiddle:
                    // Next to any card, but only in the middle band (up to 2 steps either side of the diagonal).
                    if (System.Math.Abs(Side(match, player, square)) <= 2 && board.Neighbours(square).Any(n => board.Get(n) != null))
                        return true;
                    break;
                case PlacementMode.TouchOwnOrGlade:
                    // Next to your own card, or next to a Sunny Glade: the glades are shared village squares anyone may build from.
                    if (board.TouchesGlade(square) && Side(match, player, square) >= 0) return true;
                    break;
                case PlacementMode.Near:
                    int reach = System.Math.Max(1, match.Config.placementReach);
                    if (board.AllCards().Any(c => c.Owner == player &&
                            System.Math.Abs(c.Position.x - square.x) + System.Math.Abs(c.Position.y - square.y) <= reach))
                        return true;
                    break;
            }

            bool touches = board.Neighbours(square).Any(n =>
            {
                var occupant = board.Get(n);
                if (occupant == null) return false;
                if (occupant.Owner == player) return true;
                return match.Config.canPlaceNextToAllies && occupant.Owner.IsAlliedWith(player);
            });
            if (touches) return true;

            return square == player.Corner.ToCoord(board.Width, board.Height) &&
                   !board.AllCards().Any(c => c.Owner == player);
        }
    }
}
