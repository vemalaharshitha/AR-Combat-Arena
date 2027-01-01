using ARCombatArena.Core;
using UnityEngine;

namespace ARCombatArena.UI
{
    /// <summary>The contents of one menu panel. The main menu tells it when it opens.</summary>
    public abstract class MenuPage : MonoBehaviour
    {
        protected MainMenuController Menu { get; private set; }
        protected static SaveData Save => GameRoot.Instance.Save.Data;
        protected static PlayerProfile Profile => GameRoot.Instance.Save.Data.profile;

        public void Setup(MainMenuController menu) { Menu = menu; Prepare(); }

        /// <summary>Runs once, before the first opening.</summary>
        protected abstract void Prepare();
        public abstract void Opened();

        protected void Keep()
        {
            GameRoot.Instance.Save.Save();
            Menu.ShowOperator();
        }
    }
}
