namespace WorldServer.core.objects
{
    public partial class Player
    {
        /// <summary>How much of every stat one stack of Unmade takes, in percent.</summary>
        public const int UnmadePercent = 20;

        /// <summary>Unmade, Kheperu's debuff in the Duat (behaviors/Duat.cs): how many of his
        /// keepers' trials the run has failed. Each takes a fifth off every stat
        /// (BoostStatManager.ApplyUnmade), stacking. A player is made afresh in each world, so it
        /// ends on leaving the Duat (or dying).</summary>
        public int Unmade { get; private set; }

        public void SetUnmade(int stacks)
        {
            if (stacks == Unmade)
                return;
            Unmade = stacks;
            Stats.ReCalculateValues();
        }
    }
}
