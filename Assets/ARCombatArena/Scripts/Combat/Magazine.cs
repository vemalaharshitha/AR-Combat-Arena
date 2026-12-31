using System;

namespace ARCombatArena.Combat
{
    /// <summary>Ammunition, fire rate and reloading for one weapon.</summary>
    public sealed class Magazine
    {
        private readonly double fireInterval;
        private readonly double reloadSeconds;
        private double nextShotAt = double.MinValue;
        private double reloadEndsAt;

        public int Capacity { get; }
        public int Loaded { get; private set; }
        public int Reserve { get; private set; }
        public bool Reloading { get; private set; }

        public event Action Changed;

        public Magazine(int capacity, int reserve, double fireInterval, double reloadSeconds)
        {
            if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
            if (reserve < 0) throw new ArgumentOutOfRangeException(nameof(reserve));
            Capacity = Loaded = capacity;
            Reserve = reserve;
            this.fireInterval = Math.Max(0, fireInterval);
            this.reloadSeconds = Math.Max(0, reloadSeconds);
        }

        /// <summary>Spends one round if the weapon is ready.</summary>
        public bool TryFire(double now)
        {
            Tick(now);
            if (Reloading || Loaded == 0 || now < nextShotAt) return false;
            Loaded--;
            nextShotAt = now + fireInterval;
            Changed?.Invoke();
            return true;
        }

        public bool TryReload(double now)
        {
            if (Reloading || Loaded == Capacity || Reserve == 0) return false;
            Reloading = true;
            reloadEndsAt = now + reloadSeconds;
            Changed?.Invoke();
            return true;
        }

        public void Tick(double now)
        {
            if (!Reloading || now < reloadEndsAt) return;
            int moved = Math.Min(Capacity - Loaded, Reserve);
            Loaded += moved;
            Reserve -= moved;
            Reloading = false;
            Changed?.Invoke();
        }

        public void AddReserve(int rounds)
        {
            if (rounds <= 0) return;
            Reserve += rounds;
            Changed?.Invoke();
        }
    }
}
