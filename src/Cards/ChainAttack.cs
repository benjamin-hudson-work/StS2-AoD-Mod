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
/// All three Angels strike one after another (Aria, Sunna, then Nangong Yu, each with her attack animation
/// if she has one), then you pick an Angel to move to the front.
/// </summary>
public sealed class ChainAttack : AngelsCard
{
    public ChainAttack() : base(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy) { }

    public override bool AllAngels => true;

    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DamageVar(3m, ValueProp.Move) };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        ArgumentNullException.ThrowIfNull(cardPlay.Target, "cardPlay.Target");
        foreach (Angel angel in AngelInfo.All)
        {
            var hit = DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(cardPlay.Target);
            await AnimatedBy(hit, angel)
                .WithHitFx("vfx/vfx_attack_slash")
                .Execute(choiceContext);
        }
        await AngelChoice.ChooseFront(choiceContext, Owner);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(1m);

    public override List<(string, string)>? Localization => new CardLoc(
        "Chain Attack",
        "Deal {Damage:diff()} damage 3 times.\nChoose an Angel to move to the front.");
}
