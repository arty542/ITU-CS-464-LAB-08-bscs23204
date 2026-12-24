using UnityEngine;

namespace GrandPrix
{
    /// <summary>Base class for every screen.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public abstract class GameScreen : MonoBehaviour
    {
        protected ScreenManager Manager { get; private set; }
        protected CarStage Stage => Manager.stage;

        public CanvasGroup Group { get; private set; }
        public RectTransform Rect => (RectTransform)transform;

        /// <summary>The screen you came from when moving forward. Back returns there.</summary>
        public GameScreen CameFrom { get; set; }

        /// <summary>True when the 3D track is visible behind this screen.</summary>
        public virtual bool ShowsTrack => false;

        public void Init(ScreenManager manager)
        {
            Manager = manager;
            Group = GetComponent<CanvasGroup>();
            Setup();
        }

        /// <summary>Runs once: hook up the buttons.</summary>
        protected abstract void Setup();

        /// <summary>Runs every time the screen is about to appear.</summary>
        public abstract void Enter();

        /// <summary>Back arrow and Android back button.</summary>
        public abstract void Back();
    }
}
