using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AngelsOfDelusion.Pets;
using AngelsOfDelusion.Relics;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace AngelsOfDelusion.Angels;

/// <summary>
/// Who stands where. Slot 0 is the front (far right, nearest the enemies), then 1 and 2 behind her.
/// The front Angel takes every enemy attack and is covered by all Block (see <see cref="AngelsHalo"/>).
/// The order lives on the player's Angels' Halo and resets to Aria, Sunna, Nangong Yu each combat.
/// </summary>
public static class AngelFormation
{
    /// <summary>Horizontal gap between Angels, as a fraction of Aria's width (= health bar width).</summary>
    private const float Spacing = 0.95f;
    private const float SwapSeconds = 0.25f;

    /// <summary>Remembers where vanilla put the player; the formation is laid out around it.</summary>
    private static readonly StringName HomeXMeta = "angels_home_x";

    public static IReadOnlyList<Angel> Order(Player player) =>
        player.GetRelic<AngelsHalo>()?.Order ?? (IReadOnlyList<Angel>)AngelInfo.All;

    public static Angel Front(Player player) => Order(player)[0];

    public static Creature? FrontCreature(Player player) => player.CreatureOf(Front(player));

    /// <summary>
    /// Swaps this Angel with whoever is in front. Does nothing if she's already in front or KO'd.
    /// Returns true if anyone moved.
    /// </summary>
    public static async Task<bool> BringToFront(Player player, Angel angel)
    {
        var halo = player.GetRelic<AngelsHalo>();
        if (halo == null || player.CreatureOf(angel) is not { IsAlive: true }) return false;
        int slot = halo.Order.IndexOf(angel);
        if (slot <= 0) return false;

        (halo.Order[0], halo.Order[slot]) = (halo.Order[slot], halo.Order[0]);
        if (NCombatRoom.Instance is { } room && Arrange(room, player, animate: true))
            await Cmd.CustomScaledWait(SwapSeconds * 0.5f, SwapSeconds);
        return true;
    }

    /// <summary>If the front Angel is KO'd, the first living Angel behind her takes her place.</summary>
    public static async Task PromoteIfFrontDown(Player player)
    {
        if (FrontCreature(player) is { IsAlive: true }) return;
        foreach (var next in Order(player).Skip(1))
        {
            if (player.CreatureOf(next) is { IsAlive: true })
            {
                await BringToFront(player, next);
                return;
            }
        }
    }

    /// <summary>Puts every Angel's node at her slot. Returns false if the nodes aren't there yet.</summary>
    public static bool Arrange(NCombatRoom room, Player player, bool freshLayout = false, bool animate = false)
    {
        NCreature? aria = room.GetCreatureNode(player.Creature);
        if (aria == null) return false;

        // Vanilla's spot for the player becomes the middle slot, so all three fit on screen.
        if (freshLayout || !aria.HasMeta(HomeXMeta))
            aria.SetMeta(HomeXMeta, aria.Position.X);
        float homeX = aria.GetMeta(HomeXMeta).AsSingle();
        float step = aria.Visuals.Bounds.Size.X * Spacing;
        float y = aria.Position.Y;
        var parent = aria.GetParent();
        var order = Order(player);

        // Back to front, so nearer Angels are drawn over the ones behind them.
        for (int slot = order.Count - 1; slot >= 0; slot--)
        {
            Creature? creature = player.CreatureOf(order[slot]);
            NCreature? node = creature == null ? null : room.GetCreatureNode(creature);
            if (node == null) continue;

            var target = new Vector2(homeX + step * (1 - slot), y);
            if (animate && node.Position != target)
                node.CreateTween().TweenProperty(node, "position", target, SwapSeconds)
                    .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.InOut);
            else
                node.Position = target;

            if (node != aria)
            {
                node.Visuals.Modulate = aria.Visuals.Modulate;
                node.ToggleIsInteractable(true); // hoverable, so you can read her HP and powers
            }
            if (node.GetParent() == parent) parent.MoveChild(node, parent.GetChildCount() - 1);
        }
        AngelStatusDisplay.Refresh(room, player, swapped: animate);
        return true;
    }
}

[HarmonyPatch(typeof(NCombatRoom), nameof(NCombatRoom.AddCreature))]
public static class AngelAddCreaturePatch
{
    [HarmonyPostfix]
    public static void Postfix(NCombatRoom __instance, Creature creature)
    {
        if (creature.Monster is AngelPet && creature.PetOwner != null)
            AngelFormation.Arrange(__instance, creature.PetOwner);
    }
}

[HarmonyPatch(typeof(NCombatRoom), nameof(NCombatRoom.PositionPlayersAndPets))]
public static class AngelPositionPlayersPatch
{
    [HarmonyPostfix]
    public static void Postfix(List<NCreature> creatureNodes)
    {
        var room = NCombatRoom.Instance;
        if (room == null) return;
        foreach (var owner in creatureNodes
                     .Where(n => n.Entity.Monster is AngelPet && n.Entity.PetOwner != null)
                     .Select(n => n.Entity.PetOwner!)
                     .Distinct())
        {
            AngelFormation.Arrange(room, owner, freshLayout: true);
        }
    }
}
