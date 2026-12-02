using System.Reflection;
using HarmonyLib;
using Verse;

namespace CoveredUglyNullifier
{
    [HarmonyPatch]
    internal static class Patch_Fungoid_RepulsiveInteraction
    {
        private static bool Prepare() => FungoidCompat.ReactionMethod != null;

        private static MethodBase TargetMethod() => FungoidCompat.ReactionMethod;

        // Filter the result after Fungoid rolls so coverage does not change the random draw.
        [HarmonyInfix(typeof(Rand), nameof(Rand.Chance), typeof(float))]
        private static bool Postfix(bool __result, [HarmonyOuter] Pawn initiator, [HarmonyOuter] Pawn recipient)
        {
            if (!__result || initiator?.genes == null || recipient?.genes == null)
                return __result;

            GeneDef repulsiveGene = FungoidCompat.RepulsiveGene;
            bool initiatorIsRepulsive = initiator.genes.HasActiveGene(repulsiveGene);
            bool recipientIsRepulsive = recipient.genes.HasActiveGene(repulsiveGene);
            if (initiatorIsRepulsive == recipientIsRepulsive)
                return __result;

            Pawn carrier = initiatorIsRepulsive ? initiator : recipient;
            return !CoverageUtility.IsCovered(carrier);
        }
    }
}
