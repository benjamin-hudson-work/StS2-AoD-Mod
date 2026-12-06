using System.Collections.Generic;
using System.Threading.Tasks;
using AngelsOfDelusion.Angels;
using AngelsOfDelusion.Character;
using AngelsOfDelusion.Pets;
using BaseLib.Abstracts;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace AngelsOfDelusion.Relics;

/// <summary>
/// Starter relic, and the engine behind the Angels:
/// - brings Sunna and Nangong Yu into every combat as pets, remembering each one's HP between fights
///   (a KO'd Angel comes back at 1 HP next combat);
/// - keeps the formation order (<see cref="AngelFormation"/>) and swaps the tagged Angel to the front
///   before an Aria / Sunna / Nangong card is played;
/// - sends enemy hits to whoever is in front. Block always sits on Aria's creature, and the game uses the
///   owner's Block for her pets too, so all Block covers whoever is in front.
/// </summary>
[Pool(typeof(AngelsRelicPool))]
public sealed class AngelsHalo : CustomRelicModel
{
    private int _middleHp = -1;
    private int _backHp = -1;

    public override RelicRarity Rarity => RelicRarity.Starter;
    public override bool SpawnsPets => true;
    public override bool AddsPet => true;

    // No art yet: borrow Bound Phylactery's icon.
    protected override string IconBaseName => "bound_phylactery";

    /// <summary>The formation this combat, front first. Not saved: every combat starts Aria, Sunna, Nangong Yu.</summary>
    public List<Angel> Order { get; } = new(AngelInfo.All);

    /// <summary>Sunna's HP carried between combats; -1 = full.</summary>
    [SavedProperty]
    public int MiddleHp
    {
        get => _middleHp;
        set { AssertMutable(); _middleHp = value; }
    }

    /// <summary>Nangong Yu's HP carried between combats; -1 = full.</summary>
    [SavedProperty]
    public int BackHp
    {
        get => _backHp;
        set { AssertMutable(); _backHp = value; }
    }

    public override async Task BeforeCombatStart()
    {
        Order.Clear();
        Order.AddRange(AngelInfo.All);
        await Summon<AngelMiddle>(MiddleHp);
        await Summon<AngelBack>(BackHp);
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        foreach (Creature pet in Owner.Creature.Pets)
        {
            switch (pet.Monster)
            {
                case AngelMiddle: MiddleHp = pet.CurrentHp; break;
                case AngelBack: BackHp = pet.CurrentHp; break;
            }
        }
        return Task.CompletedTask;
    }

    // ---- Swapping ----

    /// <summary>A card tagged for one Angel brings her to the front before it resolves. All cards don't swap.</summary>
    public override async Task BeforeCardPlayed(CardPlay cardPlay)
    {
        CardModel card = cardPlay.Card;
        if (card.Owner != Owner || card.IsAllAngels()) return;
        var angels = card.AngelsOf();
        if (angels.Count > 0)
            await AngelFormation.BringToFront(Owner, angels[0]);
    }

    /// <summary>When the front Angel is KO'd, the next Angel in line steps up.</summary>
    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, bool wasRemovalPrevented, float deathAnimLength)
    {
        if (creature.PetOwner == Owner && creature.Monster is AngelPet)
            await AngelFormation.PromoteIfFrontDown(Owner);
    }

    // ---- Who gets hit ----

    private Creature? RedirectTarget()
    {
        if (AngelFormation.Front(Owner) == Angel.Aria) return null;
        return AngelFormation.FrontCreature(Owner) is { IsAlive: true } front ? front : null;
    }

    /// <summary>Damage aimed at Aria (enemies always aim at the player) lands on the front Angel instead, after Block.</summary>
    public override Creature ModifyUnblockedDamageTarget(Creature target, decimal amount, ValueProp props, Creature? dealer)
    {
        if (target == Owner.Creature && RedirectTarget() is { } front) return front;
        return target;
    }

    /// <summary>If the front Angel is KO'd by a hit, the leftover damage doesn't spill over onto Aria.</summary>
    public override decimal ModifyHpLostAfterOsty(Creature target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target == Owner.Creature && AngelFormation.Front(Owner) != Angel.Aria) return 0m;
        return amount;
    }

    private async Task Summon<T>(int savedHp) where T : AngelPet
    {
        var model = (T)ModelDb.Monster<T>().ToMutable();
        Creature pet = Owner.Creature.CombatState!.CreateCreature(model, Owner.Creature.Side, null);
        if (savedHp >= 0)
        {
            pet.SetCurrentHpInternal(savedHp <= 0 ? 1 : System.Math.Min(savedHp, pet.MaxHp));
        }
        await PlayerCmd.AddPet(pet, Owner);
    }

    public override List<(string, string)>? Localization => new RelicLoc(
        Title: "Angels' Halo",
        Description: "At the start of each combat, Sunna and Nangong Yu join Aria. Each has her own HP, which carries between combats. The Angel in front takes enemy attacks and is covered by your [gold]Block[/gold].",
        Flavor: "Three hearts, one halo.");
}
