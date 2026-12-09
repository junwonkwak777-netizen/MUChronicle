using UnityEngine;

namespace MUPrototype.Battle.Presentation
{
    [CreateAssetMenu(menuName = "MU Prototype/UI Theme", fileName = "BattleUITheme_DarkMU")]
    public sealed class BattleUITheme : ScriptableObject
    {
        public Font DefaultFont;
        public Font TitleFont;
        public Font NumberFont;
        public Sprite PanelBackgroundSprite;
        public Sprite PanelBorderSprite;
        public Sprite SelectedFrameSprite;
        public Sprite DisabledOverlaySprite;
        public Sprite SkillButtonSprite;
        public Sprite SkillButtonSelectedSprite;
        public Sprite TimelineFrameSprite;
        public Sprite BossTimelineFrameSprite;
        public Sprite HPGaugeSprite;
        public Sprite BreakGaugeSprite;
        public Sprite ChaosGaugeSprite;
        public Sprite ActorMarkerSprite;
        public Sprite TargetMarkerSprite;
        public Color PrimaryTextColor = Color.white;
        public Color SecondaryTextColor = new Color(.75f, .72f, .65f);
        public Color GoldAccentColor = new Color(.78f, .55f, .2f);
        public Color BossAccentColor = new Color(.75f, .12f, .08f);
        public Color HPColor = new Color(.25f, .8f, .3f);
        public Color BreakColor = new Color(1f, .35f, .08f);
        public Color ChaosColor = new Color(.55f, .15f, .95f);
        public Color DisabledColor = new Color(.35f, .35f, .4f, .7f);
    }
}
