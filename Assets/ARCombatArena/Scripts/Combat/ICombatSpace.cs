using UnityEngine;

namespace ARCombatArena.Combat
{
    /// <summary>The place a fight happens in: the player's own room, or a simulated one.</summary>
    public interface ICombatSpace
    {
        /// <summary>Centre of the arena, on the floor.</summary>
        Transform Arena { get; }
        Camera Viewer { get; }
        /// <summary>False while there is no arena or its position cannot be trusted, such as during lost tracking.</summary>
        bool Ready { get; }
        /// <summary>Size of the arena compared with one in an ordinary room.</summary>
        float RadiusScale { get; }
        /// <summary>False when the player really walks through a room.</summary>
        bool Virtual { get; }
        /// <summary>Whether a robot fits at a floor position without touching furniture or walls.</summary>
        bool IsClear(Vector3 spot);
        /// <summary>Whether something this large can hang in the air here.</summary>
        bool IsClearAir(Vector3 spot, float radius) => IsClear(new Vector3(spot.x, Arena.position.y, spot.z));
        /// <summary>Whether distances are real metres. Camera View cannot measure the room.</summary>
        bool Measured => true;
    }
}
