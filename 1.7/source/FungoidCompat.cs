using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace CoveredUglyNullifier
{
    internal static class FungoidCompat
    {
        private const string PackageId = "vanillaracesexpanded.fungoid";
        private const string AssemblyName = "VanillaRacesExpanded-Fungoid";
        private const string PatchTypeName =
            "VanillaRacesExpandedFungoid.VanillaRacesExpandedFungoid_InteractionWorker_Interacted_Patch";

        internal static GeneDef RepulsiveGene { get; private set; }
        internal static MethodInfo ReactionMethod { get; private set; }

        internal static void Init()
        {
            if (!ModsConfig.IsActive(PackageId))
                return;

            GeneDef repulsiveGene = DefDatabase<GeneDef>.GetNamedSilentFail("VRE_Repulsive");
            if (repulsiveGene == null)
            {
                Warn("the VRE_Repulsive gene def was not found");
                return;
            }

            Assembly assembly = AppDomain.CurrentDomain.GetAssemblies()
                .FirstOrDefault(loadedAssembly => loadedAssembly.GetName().Name == AssemblyName);
            Type patchType = assembly?.GetType(PatchTypeName);
            MethodInfo reactionMethod = patchType?.GetMethod(
                "VomitIfFungoid", genericParameterCount: 0,
                BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.ExactBinding,
                binder: null, types: new[] { typeof(Pawn), typeof(Pawn) }, modifiers: null);
            if (reactionMethod == null || reactionMethod.ReturnType != typeof(void) || reactionMethod.GetMethodBody() == null)
            {
                Warn("the expected Fungoid VomitIfFungoid(Pawn, Pawn) method was not found");
                return;
            }

            ParameterInfo[] parameters = reactionMethod.GetParameters();
            if (parameters[0].Name != "initiator" || parameters[1].Name != "recipient")
            {
                Warn("the VomitIfFungoid parameter names have changed");
                return;
            }

            MethodInfo chance = AccessTools.DeclaredMethod(typeof(Rand), nameof(Rand.Chance), new[] { typeof(float) });
            if (chance == null || PatchProcessor.GetOriginalInstructions(reactionMethod).Count(instruction => instruction.Calls(chance)) != 1)
            {
                Warn("VomitIfFungoid no longer has exactly one call to Rand.Chance(float)");
                return;
            }

            RepulsiveGene = repulsiveGene;
            ReactionMethod = reactionMethod;
        }

        private static void Warn(string reason)
        {
            Log.Warning($"[CoveredUglyNullifier] Skipping Fungoid compatibility because {reason}.");
        }
    }
}
