using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AngelsOfDelusion.Character;
using BaseLib.Abstracts;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace AngelsOfDelusion.Angels;

/// <summary>
/// "Choose an Angel to move to the front." Uses the game's choose-a-card screen (synced in multiplayer),
/// offering one choice card per living Angel.
/// </summary>
public static class AngelChoice
{
    public static async Task ChooseFront(PlayerChoiceContext context, Player player)
    {
        var alive = player.Alive().ToList();
        if (alive.Count <= 1) return; // nobody to swap with

        var combat = player.Creature.CombatState!;
        var options = alive.Select(a => (CardModel)(a switch
        {
            Angel.Aria => combat.CreateCard<ChooseAria>(player),
            Angel.Sunna => combat.CreateCard<ChooseSunna>(player),
            _ => combat.CreateCard<ChooseNangong>(player),
        })).ToList();

        if (await CardSelectCmd.FromChooseACardScreen(context, options, player) is AngelChoiceCard chosen)
            await AngelFormation.BringToFront(player, chosen.Angel);
    }
}

/// <summary>A choice shown by <see cref="AngelChoice"/>. Never in the deck, rewards or library.</summary>
[Pool(typeof(AngelsCardPool))]
public abstract class AngelChoiceCard : CustomCardModel
{
    protected AngelChoiceCard() : base(-1, CardType.Skill, CardRarity.Token, TargetType.None, showInCardLibrary: false) { }

    public abstract Angel Angel { get; }

    public override bool CanBeGeneratedInCombat => false;
    public override string PortraitPath => MissingPortraitPath;
    public override string BetaPortraitPath => MissingPortraitPath;

    public override List<(string, string)>? Localization =>
        new CardLoc(Angel.DisplayName(), $"Move {Angel.DisplayName()} to the front.");
}

public sealed class ChooseAria : AngelChoiceCard { public override Angel Angel => Angel.Aria; }
public sealed class ChooseSunna : AngelChoiceCard { public override Angel Angel => Angel.Sunna; }
public sealed class ChooseNangong : AngelChoiceCard { public override Angel Angel => Angel.Nangong; }
