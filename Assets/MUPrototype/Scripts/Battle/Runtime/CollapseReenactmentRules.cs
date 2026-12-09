using System;
using MUPrototype.Battle.Core;

namespace MUPrototype.Battle.Runtime
{
    public static class CollapseReenactmentRules
    {
        public const int StepCount = 3;
        public const int NormalErosionDamage = 32;
        public const int AmplifiedErosionDamage = 45;

        static readonly string[] TargetIds = { "black_knight", "fairy", "dark_wizard" };
        static readonly string[] AttackNames = { "붕괴 충격", "낙하 잔해", "봉인 파동" };
        static readonly ReactionType[] RecommendedReactions = { ReactionType.Guard, ReactionType.Dodge, ReactionType.Parry };

        public static string TargetId(int step) => TargetIds[ValidateStep(step)];
        public static string AttackName(int step) => AttackNames[ValidateStep(step)];
        public static ReactionType RecommendedReaction(int step) => RecommendedReactions[ValidateStep(step)];
        public static int Damage(int step) => (int)Math.Round(160d*Math.Pow(1.1d,ValidateStep(step)),MidpointRounding.AwayFromZero);

        public static EnemyAttackPattern Pattern(int step)
        {
            step=ValidateStep(step);
            return new EnemyAttackPattern(
                $"collapse_reenactment_{step+1}",
                $"붕괴의 재현 · {AttackName(step)}",
                Damage(step),1.2f,1.3f,1.2f,.5f,.5f,.9f,1.1f,1,
                RecommendedReaction(step)==ReactionType.Guard?PlayerReactionOptions.Guard:
                RecommendedReaction(step)==ReactionType.Dodge?PlayerReactionOptions.Dodge:PlayerReactionOptions.Parry,
                0,-.7f,.1f,60,-.15f,.05f,80,-.3f,.1f,-.1f,.05f,
                -.15f,.07f,50,-.06f,.03f,100,100);
        }

        static int ValidateStep(int step)
        {
            if(step<0||step>=StepCount)throw new ArgumentOutOfRangeException(nameof(step));
            return step;
        }
    }
}
