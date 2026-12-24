using UnityEngine;
using UnityEngine.UI;

namespace GrandPrix
{
    /// <summary>First impression: the name, the toy car and one clear way in.</summary>
    public class TitleScreen : GameScreen
    {
        public RectTransform logo;
        public Text tagline;
        public ToyButton start, settings;
        public RawImage carView;

        protected override void Setup()
        {
            start.Clicked += () => Manager.Go(GameState.HasTeam ? (GameScreen)Manager.paddock : Manager.garage, true);
            settings.Clicked += () => Manager.Go(Manager.settings, true);
        }

        public override void Enter()
        {
            Stage.Attach(carView);
            Stage.SetTyre(GameState.Tyre);
            Stage.SetTeam(SeasonData.Teams[GameState.HasTeam ? GameState.Team : 1], true);
            start.SetText(GameState.HasTeam ? "Continue season" : "Start season");
            // The logo lands first, then the tagline: the order you should read them in.
            Tween.Run(logo, .5f, EaseType.OutBack, t => logo.localScale = Vector3.one * Mathf.LerpUnclamped(.6f, 1, t));
            var rt = tagline.rectTransform;
            float y = rt.anchoredPosition.y;
            Tween.Run(rt, .35f, EaseType.OutCubic, t => { var c = Palette.Ink; c.a = t; tagline.color = c; }, null, .3f);
        }

        /// <summary>Android back on the first screen closes the game, like other apps.</summary>
        public override void Back() => Application.Quit();
    }
}
