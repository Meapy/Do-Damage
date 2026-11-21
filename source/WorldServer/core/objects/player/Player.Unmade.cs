namespace WorldServer.core.objects
{
    public partial class Player
    {
        /// <summary>Unmade, Kheperu's debuff in the Duat (BehaviorDb.Duat.cs): how many survivals'
        /// objectives the group has failed while this player was there. Each takes a tenth off every
        /// stat (BoostStatManager.ApplyUnmade), stacking. A player is made afresh in each world, so
        /// it ends on leaving the Duat (or dying).</summary>
        public int Unmade { get; private set; }

        public void AddUnmade()
        {
            Unmade++;
            Stats.ReCalculateValues();
        }
    }
}
