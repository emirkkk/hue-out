using _Game.Scripts.Base;
using UnityEngine;
using UnityEngine.Events;

namespace _Game.Scripts.UI
{
    public class ToggleUi : MonoBehaviour
    {
        [SerializeField] private UIButton toggleButton;
        [SerializeField] private GameObject onState;
        [SerializeField] private GameObject offState;

        public void Initialize(bool isOn, UnityAction onClick)
        {
            SetState(isOn);
            toggleButton.onClick.RemoveAllListeners();
            toggleButton.onClick.AddListener(onClick);
        }

        public void SetState(bool isOn)
        {
            onState.SetActive(isOn);
            offState.SetActive(!isOn);
        }
    }
}
