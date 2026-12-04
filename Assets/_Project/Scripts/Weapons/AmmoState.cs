using System;

namespace ProjectNexus.Weapons
{
    /// <summary>Magazine and reserve bookkeeping. Rounds are only ever moved or consumed, never created by a reload.</summary>
    public sealed class AmmoState
    {
        public AmmoState(int magazineSize, int reserve, int maxReserve)
        {
            MagazineSize = Math.Max(1, magazineSize);
            MaxReserve = Math.Max(0, maxReserve);
            Magazine = MagazineSize;
            Reserve = Math.Min(Math.Max(0, reserve), MaxReserve);
        }

        public int MagazineSize { get; }
        public int MaxReserve { get; }
        public int Magazine { get; private set; }
        public int Reserve { get; private set; }
        public bool CanReload => Magazine < MagazineSize && Reserve > 0;
        public bool IsReserveFull => Reserve >= MaxReserve;

        public bool TryConsume()
        {
            if (Magazine <= 0)
                return false;

            Magazine--;
            return true;
        }

        public int Reload()
        {
            var moved = Math.Min(MagazineSize - Magazine, Reserve);
            Magazine += moved;
            Reserve -= moved;
            return moved;
        }

        /// <summary>Returns the rounds actually added to the reserve.</summary>
        public int AddReserve(int amount)
        {
            var added = Math.Max(0, Math.Min(amount, MaxReserve - Reserve));
            Reserve += added;
            return added;
        }
    }
}
