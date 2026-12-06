using System.Collections.Generic;
using System.Linq;
using AngelsOfDelusion.Angels;
using AngelsOfDelusion.Character;
using BaseLib.Abstracts;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace AngelsOfDelusion.Cards;

/// <summary>
/// Base for the Angels' cards. Set <see cref="AngelTag"/> (or <see cref="AllAngels"/>) to tag a card: the tag
/// shows as a keyword at the start of its description, and Angels' Halo swaps that Angel to the front
/// before the card resolves. Untagged cards don't swap anyone.
/// </summary>
[Pool(typeof(AngelsCardPool))]
public abstract class AngelsCard : CustomCardModel
{
    protected AngelsCard(int cost, CardType type, CardRarity rarity, TargetType target)
        : base(cost, type, rarity, target) { }

    /// <summary>The Angel this card belongs to, or null for an untagged (or All) card.</summary>
    public virtual Angel? AngelTag => null;

    /// <summary>True for an All card: counts as every Angel's card, everyone animates, no one swaps.</summary>
    public virtual bool AllAngels => false;

    public override IEnumerable<CardKeyword> CanonicalKeywords
    {
        get
        {
            var keywords = base.CanonicalKeywords.ToList();
            if (AllAngels) keywords.Add(AngelKeywords.All);
            else if (AngelTag is { } angel) keywords.Add(AngelKeywords.For(angel));
            return keywords;
        }
    }

    // No card art yet: use the game's "beta" placeholder portrait.
    public override string PortraitPath => MissingPortraitPath;
    public override string BetaPortraitPath => MissingPortraitPath;

    /// <summary>Seconds into Sunna's / Nangong Yu's "attack" animation when the hit lands.</summary>
    protected const float PetAttackDelay = 0.3f;

    /// <summary>
    /// Makes this Angel play her attack animation for the hit, if she has one and is standing.
    /// The damage still comes from the player, so Strength and the like apply as usual.
    /// </summary>
    protected AttackCommand AnimatedBy(AttackCommand attack, Angel angel)
    {
        Creature? creature = Owner.CreatureOf(angel);
        if (creature is not { IsAlive: true }) return attack.WithNoAttackerAnim();
        if (angel == Angel.Aria) return attack; // FromCard already plays the player's Attack animation

        var spine = NCombatRoom.Instance?.GetCreatureNode(creature)?.Visuals.SpineBody;
        return spine != null && spine.HasAnimation("attack")
            ? attack.WithAttackerAnim("Attack", PetAttackDelay, creature)
            : attack.WithNoAttackerAnim();
    }

    /// <summary>Animated by this card's own Angel (Aria for untagged cards, as before).</summary>
    protected AttackCommand AnimatedByTag(AttackCommand attack) => AnimatedBy(attack, AngelTag ?? Angel.Aria);
}
