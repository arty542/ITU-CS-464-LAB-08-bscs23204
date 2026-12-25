using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GrandPrix
{
    /// <summary>
    /// Toy button. Pressing pushes the face down onto its base (OutQuad, fast);
    /// letting go pops it back up with a small overshoot (OutBack).
    /// </summary>
    [RequireComponent(typeof(ToyPanel))]
    public class ToyButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, IPointerClickHandler
    {
        public enum Look { Primary, Secondary, Selected, Disabled }

        /// <summary>What kind of tap this is. UiSounds picks the sound, the button only says what happened.</summary>
        public enum Cue { Press, Select, Back, Close, None }

        public RectTransform content;
        public Text[] labels;
        public ToyIcon icon;
        [SerializeField] Look look = Look.Secondary;
        public Cue cue = Cue.Press;

        public event Action Clicked;

        /// <summary>Raised by every button, so one listener can give all of them a sound.</summary>
        public static event Action<ToyButton> Pressed;
        /// <summary>Raised when a locked button is tapped.</summary>
        public static event Action Refused;

        ToyPanel panel;
        TweenHandle motion;
        Vector2 contentMin, contentMax;
        bool ready, finger, key, down;

        public Look CurrentLook => look;
        public bool Interactable => look != Look.Disabled;

        void Awake() => Setup();

        void Setup()
        {
            if (ready) return;
            ready = true;
            panel = GetComponent<ToyPanel>();
            if (content) { contentMin = content.offsetMin; contentMax = content.offsetMax; }
        }

        public void SetLook(Look value)
        {
            Setup();
            look = value;
            Apply(panel, labels, icon, value);
            if (value == Look.Disabled) { finger = down = false; SetPress(1); }
            else if (motion == null) SetPress(down ? 1 : 0);
        }

        /// <summary>Shared with the scene builder, so edit mode and play mode always match.</summary>
        public static void Apply(ToyPanel panel, Text[] labels, ToyIcon icon, Look look)
        {
            Color face, side, text;
            switch (look)
            {
                case Look.Primary: face = Palette.Crimson; side = Palette.CrimsonDark; text = Palette.White; break;
                case Look.Selected: face = Palette.Teal; side = Palette.TealDark; text = Palette.White; break;
                case Look.Disabled: face = Palette.Sand; side = Palette.Tan; text = Palette.SandInk; break;
                default: face = Palette.White; side = Palette.Tan; text = Palette.Ink; break;
            }
            panel.color = face;
            panel.DepthColor = side;
            panel.LineColor = look == Look.Disabled ? Palette.SandInk : Palette.Ink;
            if (labels != null) foreach (var label in labels) if (label) label.color = text;
            if (icon) icon.color = text;
        }

        public void SetText(string value)
        {
            if (labels != null && labels.Length > 0) labels[0].text = value;
        }

        public void OnPointerDown(PointerEventData e) { finger = true; ShowPress(); }
        public void OnPointerUp(PointerEventData e) { finger = false; ShowPress(); }
        public void OnPointerExit(PointerEventData e) { finger = false; ShowPress(); }

        /// <summary>Pushes the button down for as long as its key on the keyboard is held.</summary>
        public void HoldKey(bool held) { key = held; ShowPress(); }

        /// <summary>The button stays down until both the finger and the key have let go.</summary>
        void ShowPress()
        {
            bool now = Interactable && (finger || key);
            if (now == down) return;
            down = now;
            if (now) Animate(1, .07f, EaseType.OutQuad);
            else Animate(0, .22f, EaseType.OutBack);
        }
        public void OnPointerClick(PointerEventData e) => Click();

        public void Click()
        {
            if (!isActiveAndEnabled) return;
            if (!Interactable) { Refused?.Invoke(); return; }
            Pressed?.Invoke(this);
            Clicked?.Invoke();
        }

        void Animate(float target, float duration, EaseType ease)
        {
            motion?.Kill();
            float start = panel.Press;
            motion = Tween.Run(this, duration, ease, t => SetPress(Mathf.LerpUnclamped(start, target, t)), () => motion = null);
        }

        void SetPress(float value)
        {
            Setup();
            panel.Press = value;
            if (!content) return;
            var shift = new Vector2(0, -panel.Depth * value);
            content.offsetMin = contentMin + shift;
            content.offsetMax = contentMax + shift;
        }

        void OnDisable()
        {
            motion?.Kill();
            motion = null;
            finger = key = down = false;
            if (ready && Interactable) SetPress(0);
        }
    }
}
