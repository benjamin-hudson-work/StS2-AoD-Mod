using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace AngelsOfDelusion.Powers;

/// <summary>
/// Builds up on an enemy. Every time it reaches <see cref="Threshold"/> stacks, those stacks are spent
/// and the enemy gets <see cref="EtherCorruptionPower"/> for <see cref="EtherCorruptionPower.Turns"/> turns.
/// </summary>
public sealed class EtherAnomalyPower : CustomPowerModel
{
    public const int Threshold = 4;

    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;

    // No art yet: borrow Doom's icon.
    public override string? CustomPackedIconPath => ImageHelper.GetImagePath("atlases/power_atlas.sprites/doom_power.tres");
    public override string? CustomBigIconPath => ImageHelper.GetImagePath("powers/doom_power.png");

    public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (power != this) return;
        while (Owner.IsAlive && Amount >= Threshold)
        {
            await PowerCmd.ModifyAmount(choiceContext, this, -Threshold, applier, cardSource, silent: true);
            await PowerCmd.Apply<EtherCorruptionPower>(choiceContext, Owner, EtherCorruptionPower.Turns, applier, cardSource);
        }
    }

    public override List<(string, string)>? Localization => new PowerLoc(
        "Ether Anomaly",
        $"At {Threshold} stacks, they are removed and this creature gains [gold]Corruption[/gold] for {EtherCorruptionPower.Turns} turns.",
        $"At {Threshold} stacks, they are removed and this creature gains [gold]Corruption[/gold] for {EtherCorruptionPower.Turns} turns.");
}

/// <summary>
/// At the start of its turn, the creature takes <see cref="Damage"/> damage (ignoring Block, like Poison);
/// the stacks count the turns left. Applying it again adds more turns.
/// </summary>
public sealed class EtherCorruptionPower : CustomPowerModel
{
    public const int Turns = 3;
    public const int Damage = 10;

    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;

    // No art yet: borrow Poison's icon.
    public override string? CustomPackedIconPath => ImageHelper.GetImagePath("atlases/power_atlas.sprites/poison_power.tres");
    public override string? CustomBigIconPath => ImageHelper.GetImagePath("powers/poison_power.png");

    public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (!participants.Contains(Owner)) return;
        await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), Owner, Damage, ValueProp.Unblockable | ValueProp.Unpowered, null, null);
        if (Owner.IsAlive) await PowerCmd.Decrement(this);
    }

    public override List<(string, string)>? Localization => new PowerLoc(
        "Corruption",
        $"At the start of its turn, this creature takes {Damage} damage. Lasts {{Amount}} more turn(s).",
        $"At the start of its turn, this creature takes {Damage} damage. Lasts {{Amount}} more turn(s).");
}
