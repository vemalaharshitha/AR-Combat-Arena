using ARCombatArena.Core;
using UnityEngine;

namespace ARCombatArena.UI
{
    /// <summary>Gives painted parts the colour of the finish the player has chosen. Steel, cloth and lights stay as they are.</summary>
    public static class OperatorFinish
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        public static void Apply(Transform root, int finish)
        {
            var tint = Arsenal.Finishes[Mathf.Clamp(finish, 0, Arsenal.Finishes.Length - 1)].Tint;
            var block = new MaterialPropertyBlock();
            foreach (var part in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var materials = part.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (materials[i] == null || (materials[i].name != "HeroPaint" && materials[i].name != "HeroPlate")) continue;
                    if (finish == 0) { part.SetPropertyBlock(null, i); continue; }
                    block.SetColor(BaseColor, materials[i].GetColor(BaseColor) * tint);
                    part.SetPropertyBlock(block, i);
                }
            }
        }
    }
}
