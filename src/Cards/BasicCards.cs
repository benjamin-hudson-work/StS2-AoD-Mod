using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AngelsOfDelusion.Angels;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace AngelsOfDelusion.Cards;

/// <summary>
/// A starter Strike for one Angel. Basic rarity + the Strike tag, so the game treats it as a starter Strike
/// (Pandora's Box, removal events, etc.).
/// </summary>
public abstract class AngelStrike : AngelsCard
{
    protected AngelStrike() : base(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy) { }

    protected override HashSet<CardTag> CanonicalTags => new() { CardTag.Strike };
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DamageVar(6m, ValueProp.Move) };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target, "cardPlay.Target");
        var attack = DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(cardPlay.Target);
        await AnimatedByTag(attack)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3m);

    public override List<(string, string)>? Localization => new CardLoc("Strike", "Deal {Damage:diff()} damage.");
}

/// <summary>A starter Defend for one Angel (Basic + Defend tag, so it counts as a starter Defend).</summary>
public abstract class AngelDefend : AngelsCard
{
    protected AngelDefend() : base(1, CardType.Skill, CardRarity.Basic, TargetType.Self) { }

    public override bool GainsBlock => true;
    protected override HashSet<CardTag> CanonicalTags => new() { CardTag.Defend };
    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new BlockVar(5m, ValueProp.Move) };

    // Block always goes on Aria's creature; it covers whoever is in front.
    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, cardPlay);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3m);

    public override List<(string, string)>? Localization => new CardLoc("Defend", "Gain {Block:diff()} [gold]Block[/gold].");
}

public sealed class StrikeAria : AngelStrike { public override Angel? AngelTag => Angel.Aria; }
public sealed class StrikeSunna : AngelStrike { public override Angel? AngelTag => Angel.Sunna; }
public sealed class StrikeNangong : AngelStrike { public override Angel? AngelTag => Angel.Nangong; }

public sealed class DefendAria : AngelDefend { public override Angel? AngelTag => Angel.Aria; }
public sealed class DefendSunna : AngelDefend { public override Angel? AngelTag => Angel.Sunna; }
public sealed class DefendNangong : AngelDefend { public override Angel? AngelTag => Angel.Nangong; }
