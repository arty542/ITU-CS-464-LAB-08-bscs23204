using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GrandPrix
{
    /// <summary>One volume slider in Settings. The same component is used for all four groups.</summary>
    [RequireComponent(typeof(Slider))]
    public class VolumeSlider : MonoBehaviour, IPointerUpHandler
    {
        public VolumeGroup group;
        public Text value;

        /// <summary>Raised when the finger lifts, so the new volume can be tried out with a sound.</summary>
        public static event Action<VolumeGroup> Released;

        Slider slider;

        void OnEnable()
        {
            slider = GetComponent<Slider>();
            slider.SetValueWithoutNotify(AudioLevels.Get(group));
            slider.onValueChanged.AddListener(Change);
            ShowValue();
        }

        void OnDisable()
        {
            slider.onValueChanged.RemoveListener(Change);
            PlayerPrefs.Save();
        }

        void Change(float amount)
        {
            AudioLevels.Instance.Set(group, amount);
            ShowValue();
        }

        public void OnPointerUp(PointerEventData e) => Released?.Invoke(group);

        void ShowValue()
        {
            int percent = Mathf.RoundToInt(slider.value * 100);
            value.text = slider.value <= AudioLevels.SmallestValue ? "Mute" : Mathf.Max(1, percent) + "%";
        }
    }
}
