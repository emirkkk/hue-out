using _Game.Scripts.Base.Manager;
using _Game.Scripts.Main.UI;
using UnityEngine;

namespace _Game.Scripts.Main
{
    public class MainSceneManagerController : MonoBehaviour
    {
        public MainUi mainUi;

        private void Start()
        {
            App.MainSceneManager.Enable(this);
        }

        private void OnDestroy()
        {
            App.MainSceneManager?.Disable();
        }
    }
}
