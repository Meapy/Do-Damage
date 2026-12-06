using System.Text.RegularExpressions;
using WorldServer.core.objects;
using WorldServer.core.worlds;
using WorldServer.utils;

namespace WorldServer.logic.transitions
{
    internal class PlayerTextTransition : Transition
    {
        // State storage: the player whose last chat line matched, per monster. One transition
        // serves every monster of a kind, so the match can't be kept on the transition: a line
        // said to one would move them all, in every world. It's used once: the monster that
        // moves on forgets it, so coming back to the state needs the words said again.

        private readonly double? _distSqr;
        private readonly Regex _regex;
        private readonly bool _setAttackTarget;

        public PlayerTextTransition(
            string targetState,
            string regex,
            double? dist = null,
            bool setAttackTarget = false,
            bool ignoreCase = true)
            : base(targetState)
        {
            if (dist != null)
                _distSqr = dist.Value * dist.Value;
            _regex = new Regex(regex, ignoreCase ? RegexOptions.IgnoreCase : RegexOptions.None);
            _setAttackTarget = setAttackTarget;
        }

        protected override bool TickCore(Entity host, TickTime time, ref object state)
        {
            if (host?.World == null || state is not Player player)
                return false;
            if (player.World != host.World)
            {
                state = null;
                return false;
            }

            if (_distSqr != null && MathsUtils.DistSqr(player.X, player.Y, host.X, host.Y) > _distSqr)
                return false;

            host.AttackTarget = _setAttackTarget ? player : null;
            state = null;
            return true;
        }

        // Entity.OnChatTextReceived, on the world's thread: a matching line marks this monster's
        // transition, any other line clears it, as before
        public void OnChatReceived(Entity host, Player player, string text)
        {
            if (_regex.IsMatch(text))
                host.StateStorage[this] = player;
            else
                host.StateStorage.Remove(this);
        }
    }
}
