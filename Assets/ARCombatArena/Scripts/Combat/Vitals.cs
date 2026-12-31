using System;

namespace ARCombatArena.Combat
{
    /// <summary>Health with an optional shield that absorbs damage first and recharges after a quiet spell.</summary>
    public sealed class Vitals
    {
        private readonly float shieldPerSecond;
        private readonly double shieldDelay;
        private double lastHitAt = double.MinValue;

        public float MaxHealth { get; }
        public float MaxShield { get; }
        public float Health { get; private set; }
        public float Shield { get; private set; }
        public bool Alive => Health > 0f;

        public event Action Changed;
        public event Action Died;

        public Vitals(float maxHealth, float maxShield = 0f, float shieldPerSecond = 0f, double shieldDelay = 0)
        {
            if (!(maxHealth > 0f)) throw new ArgumentOutOfRangeException(nameof(maxHealth));
            MaxHealth = Health = maxHealth;
            MaxShield = Shield = Math.Max(0f, maxShield);
            this.shieldPerSecond = Math.Max(0f, shieldPerSecond);
            this.shieldDelay = shieldDelay;
        }

        /// <returns>False when nothing happened: already dead, or no damage.</returns>
        public bool Damage(float amount, double now)
        {
            if (!Alive || !(amount > 0f)) return false;
            lastHitAt = now;
            float absorbed = Math.Min(Shield, amount);
            Shield -= absorbed;
            Health = Math.Max(0f, Health - (amount - absorbed));
            Changed?.Invoke();
            if (!Alive) Died?.Invoke();
            return true;
        }

        public void Heal(float amount)
        {
            if (!Alive || !(amount > 0f) || Health >= MaxHealth) return;
            Health = Math.Min(MaxHealth, Health + amount);
            Changed?.Invoke();
        }

        public void Tick(double now, float deltaTime)
        {
            if (!Alive || Shield >= MaxShield || shieldPerSecond <= 0f || now - lastHitAt < shieldDelay) return;
            Shield = Math.Min(MaxShield, Shield + shieldPerSecond * deltaTime);
            Changed?.Invoke();
        }
    }
}
