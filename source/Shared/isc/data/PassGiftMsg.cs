namespace Shared.isc.data
{
    // Pass tiers or XP wait for this account (Shared.pass.PassGifts): the world server it plays on
    // takes them now. Lost or unheard, they're taken as the player next enters a world.
    public struct PassGiftMsg
    {
        public int AccountId;
    }
}
