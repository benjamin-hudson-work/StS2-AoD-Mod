using AngelsOfDelusion.Angels;
using AngelsOfDelusion.Character;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Runs;

namespace AngelsOfDelusion.Patches;

/// <summary>
/// In combat the player creature is Aria, not "The Angels of Delusion". (Pets get their names from their
/// monster loc.) In multiplayer the game shows the player's account name there instead, so leave that alone.
/// </summary>
[HarmonyPatch(typeof(Creature), nameof(Creature.Name), MethodType.Getter)]
public static class AngelNamePatch
{
    [HarmonyPostfix]
    public static void Postfix(Creature __instance, ref string __result)
    {
        if (__instance.IsPlayer
            && __instance.Player?.Character is AngelsCharacter
            && CombatManager.Instance.IsInProgress
            && RunManager.Instance.IsSingleplayerOrFakeMultiplayer)
        {
            __result = Angel.Aria.DisplayName();
        }
    }
}
