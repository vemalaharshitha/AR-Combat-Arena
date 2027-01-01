using System;
using UnityEngine;

namespace ARCombatArena.Core
{
    // Values are persisted in save files: append, never renumber.
    public enum WeaponId { PulseRifle = 0, Sidearm = 1, Breacher = 2, Longshot = 3, ArcCaster = 4 }

    /// <summary>A weapon the player can own. Its numbers are the ones the fight uses.</summary>
    public sealed class WeaponInfo
    {
        public WeaponId Id;
        public string Name;
        public string Class;
        public string Description;
        public int Price;
        public int Level;
        public WeaponSettings Settings;
    }

    /// <summary>A colour scheme for the operator's armour and weapons.</summary>
    public sealed class FinishInfo
    {
        public string Name;
        public int Price;
        public Color Tint;
        /// <summary>The finish as a flat colour, for the shop.</summary>
        public Color Swatch => new Color(Mathf.Clamp01(Tint.r * 0.17f), Mathf.Clamp01(Tint.g * 0.18f), Mathf.Clamp01(Tint.b * 0.2f));
    }

    public static class Arsenal
    {
        public static readonly WeaponInfo[] Weapons =
        {
            new WeaponInfo { Id = WeaponId.PulseRifle, Name = "PULSE RIFLE", Class = "Assault", Description = "Accurate and quick. Good at every distance.", Settings = WeaponSettings.Rifle },
            new WeaponInfo { Id = WeaponId.Sidearm, Name = "VX-9 SIDEARM", Class = "Pistol", Description = "Light, with a very fast reload.",
                Settings = new WeaponSettings { damage = 20f, magazine = 12, reserve = 72, fireInterval = 0.24f, reloadSeconds = 0.9f, roundsPerKill = 6, roundsPerWave = 24 } },
            new WeaponInfo { Id = WeaponId.Breacher, Name = "BREACHER", Class = "Scattergun", Description = "Eight pellets at once. Devastating up close.", Price = 1500, Level = 3,
                Settings = new WeaponSettings { damage = 13f, magazine = 6, reserve = 30, fireInterval = 0.7f, reloadSeconds = 1.9f, roundsPerKill = 3, roundsPerWave = 10, pellets = 8, spread = 4.5f } },
            new WeaponInfo { Id = WeaponId.Longshot, Name = "LONGSHOT", Class = "Marksman rifle", Description = "One heavy round at a time. Made for bosses.", Price = 2500, Level = 5,
                Settings = new WeaponSettings { damage = 82f, magazine = 5, reserve = 25, fireInterval = 0.95f, reloadSeconds = 2.2f, roundsPerKill = 2, roundsPerWave = 8 } },
            new WeaponInfo { Id = WeaponId.ArcCaster, Name = "ARC CASTER", Class = "Energy weapon", Description = "A stream of charge that jumps to a second robot nearby.", Price = 3000, Level = 7,
                Settings = new WeaponSettings { damage = 9f, magazine = 40, reserve = 160, fireInterval = 0.09f, reloadSeconds = 1.7f, roundsPerKill = 14, roundsPerWave = 60, chain = 0.6f } }
        };

        public static readonly FinishInfo[] Finishes =
        {
            new FinishInfo { Name = "GRAPHITE", Tint = Color.white },
            new FinishInfo { Name = "DESERT OCHRE", Price = 800, Tint = new Color(3.4f, 2.3f, 1.25f) },
            new FinishInfo { Name = "ARCTIC STEEL", Price = 1200, Tint = new Color(4.6f, 4.5f, 4.1f) },
            new FinishInfo { Name = "FOREST", Price = 1200, Tint = new Color(1.35f, 1.9f, 1.05f) },
            new FinishInfo { Name = "GARNET", Price = 2000, Tint = new Color(3.2f, 0.75f, 0.6f) }
        };

        public static WeaponInfo Find(WeaponId id)
        {
            foreach (var weapon in Weapons) if (weapon.Id == id) return weapon;
            return Weapons[0];
        }
    }
}
