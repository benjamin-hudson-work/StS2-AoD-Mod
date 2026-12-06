using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using AngelsOfDelusion.Pets;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace AngelsOfDelusion.Angels;

/// <summary>
/// Block and powers really live on Aria's creature (that's what makes them protect / affect whoever is in
/// front). This only changes where they are *drawn*: on the health bar of the Angel in front.
/// - Block: each Angel's bar shows Aria's Block if she's in front, and none otherwise.
/// - Powers: Aria's row of buff/debuff icons trades places with the front Angel's own row.
/// </summary>
public static class AngelStatusDisplay
{
    private static readonly FieldInfo StateDisplayField = AccessTools.Field(typeof(NCreature), "_stateDisplay");
    private static readonly FieldInfo HealthBarField = AccessTools.Field(typeof(NCreatureStateDisplay), "_healthBar");
    private static readonly FieldInfo PowerContainerField = AccessTools.Field(typeof(NCreatureStateDisplay), "_powerContainer");
    private static readonly FieldInfo StateCreatureField = AccessTools.Field(typeof(NCreatureStateDisplay), "_creature");
    private static readonly FieldInfo BlockContainerField = AccessTools.Field(typeof(NHealthBar), "_blockContainer");
    private static readonly FieldInfo OriginalPositionField = AccessTools.Field(typeof(NPowerContainer), "_originalPosition");
    private static readonly MethodInfo UpdatePositionsMethod = AccessTools.Method(typeof(NPowerContainer), "UpdatePositions");

    private static readonly StringName HomePosMeta = "aod_home_pos";
    private static readonly StringName HomeSizeMeta = "aod_home_size";

    /// <summary>The Angels player a creature belongs to, or null if it isn't one of the Angels.</summary>
    public static Player? OwnerIfAngel(Creature creature)
    {
        if (creature.IsPlayer) return creature.Player?.Character is Character.AngelsCharacter ? creature.Player : null;
        return creature.Monster is AngelPet ? creature.PetOwner : null;
    }

    /// <summary>The Block an Angel's health bar should show. Everyone else shows their own Block.</summary>
    public static int ShownBlock(Creature creature)
    {
        Player? player = OwnerIfAngel(creature);
        if (player == null) return creature.Block;
        return AngelFormation.FrontCreature(player) == creature ? player.Creature.Block : 0;
    }

    private static NCreatureStateDisplay? StateDisplay(NCombatRoom room, Creature? creature) =>
        creature == null ? null : StateDisplayField.GetValue(room.GetCreatureNode(creature)) as NCreatureStateDisplay;

    private static NHealthBar? HealthBar(NCombatRoom room, Creature? creature) =>
        StateDisplay(room, creature) is { } display ? HealthBarField.GetValue(display) as NHealthBar : null;

    /// <summary>Redraws every Angel's bar. After a swap, Block slides over to the new front bar.</summary>
    public static void Refresh(NCombatRoom room, Player player, bool swapped = false)
    {
        Creature? front = AngelFormation.FrontCreature(player);
        foreach (Angel angel in AngelInfo.All)
        {
            Creature? creature = player.CreatureOf(angel);
            if (HealthBar(room, creature) is not { } bar) continue;
            if (swapped)
            {
                // Hide moved-away Block quietly (otherwise the bar plays its "Block broken" effect),
                // and pop it in on the new front bar.
                if (creature != front) (BlockContainerField.GetValue(bar) as Control)!.Visible = false;
                else if (player.Creature.Block > 0) bar.AnimateInBlock(0, player.Creature.Block);
            }
            bar.RefreshValues();
        }
        HostPowers(room, player);
    }

    /// <summary>Puts Aria's power icons over the front Angel's bar (and that Angel's icons over Aria's).</summary>
    private static void HostPowers(NCombatRoom room, Player player)
    {
        Creature aria = player.Creature;
        Creature? front = AngelFormation.FrontCreature(player);
        foreach (Angel angel in AngelInfo.All)
        {
            Creature? creature = player.CreatureOf(angel);
            if (StateDisplay(room, creature) is not { } home || PowerContainerField.GetValue(home) is not NPowerContainer powers)
                continue;
            if (!powers.HasMeta(HomePosMeta))
            {
                powers.SetMeta(HomePosMeta, (Vector2?)OriginalPositionField.GetValue(powers) ?? powers.Position);
                powers.SetMeta(HomeSizeMeta, powers.Size);
            }

            Creature? hostCreature = creature == aria && front != aria ? front
                : creature == front && creature != aria ? aria
                : creature;
            if (StateDisplay(room, hostCreature) is not { } host) continue;
            // Take the spot of the host's own icon row, so the icons line up with that bar.
            var spot = PowerContainerField.GetValue(host) as NPowerContainer ?? powers;
            if (!spot.HasMeta(HomePosMeta)) continue; // its owner hasn't been set up yet

            if (powers.GetParent() != host) powers.Reparent(host, false);
            var pos = spot.GetMeta(HomePosMeta).AsVector2();
            powers.Size = spot.GetMeta(HomeSizeMeta).AsVector2();
            powers.Position = pos;
            OriginalPositionField.SetValue(powers, (Vector2?)pos);
            UpdatePositionsMethod.Invoke(powers, null);
        }
    }

    /// <summary>Swaps Creature.Block for <see cref="ShownBlock"/> wherever the health bar reads Block.</summary>
    internal static IEnumerable<CodeInstruction> UseShownBlock(IEnumerable<CodeInstruction> instructions)
    {
        var getBlock = AccessTools.PropertyGetter(typeof(Creature), nameof(Creature.Block));
        var shown = AccessTools.Method(typeof(AngelStatusDisplay), nameof(ShownBlock));
        foreach (var instruction in instructions)
        {
            if (instruction.Calls(getBlock)) yield return new CodeInstruction(OpCodes.Call, shown) { labels = instruction.labels, blocks = instruction.blocks };
            else yield return instruction;
        }
    }

    internal static Creature? CreatureOfStateDisplay(NCreatureStateDisplay display) => StateCreatureField.GetValue(display) as Creature;
}

[HarmonyPatch(typeof(NHealthBar), "RefreshBlockUi")]
public static class AngelBlockUiPatch
{
    [HarmonyTranspiler]
    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) =>
        AngelStatusDisplay.UseShownBlock(instructions);
}

[HarmonyPatch(typeof(NHealthBar), "RefreshText")]
public static class AngelBlockTextPatch
{
    [HarmonyTranspiler]
    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) =>
        AngelStatusDisplay.UseShownBlock(instructions);
}

/// <summary>
/// Aria's Block changed (gained, or knocked down by a hit). Her own bar would animate it; instead redraw all
/// the Angels' bars so it shows (and animates in) on whoever is in front.
/// </summary>
[HarmonyPatch(typeof(NCreatureStateDisplay), "AnimateInBlock")]
public static class AngelBlockChangedPatch
{
    [HarmonyPrefix]
    public static bool Prefix(NCreatureStateDisplay __instance, int oldBlock, int blockGain)
    {
        if (AngelStatusDisplay.CreatureOfStateDisplay(__instance) is not { IsPlayer: true } creature
            || AngelStatusDisplay.OwnerIfAngel(creature) is not { } player
            || NCombatRoom.Instance is not { } room)
            return true;

        if (oldBlock == 0 && blockGain != 0
            && AngelFormation.FrontCreature(player) is { } front
            && room.GetCreatureNode(front) is { } node
            && AccessTools.Field(typeof(NCreature), "_stateDisplay").GetValue(node) is NCreatureStateDisplay frontDisplay
            && AccessTools.Field(typeof(NCreatureStateDisplay), "_healthBar").GetValue(frontDisplay) is NHealthBar frontBar)
        {
            frontBar.AnimateInBlock(oldBlock, blockGain);
        }
        AngelStatusDisplay.Refresh(room, player);
        return false;
    }
}
