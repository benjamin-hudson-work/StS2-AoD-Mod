using System.Collections.Generic;
using System.Linq;
using AngelsOfDelusion.Pets;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;

namespace AngelsOfDelusion.Angels;

/// <summary>The three Angels. Aria is the player creature; Sunna and Nangong Yu are pets.</summary>
public enum Angel
{
    Aria,
    Sunna,
    Nangong,
}

public static class AngelInfo
{
    public static readonly Angel[] All = { Angel.Aria, Angel.Sunna, Angel.Nangong };

    public static string DisplayName(this Angel angel) => angel switch
    {
        Angel.Aria => "Aria",
        Angel.Sunna => "Sunna",
        _ => "Nangong Yu",
    };

    /// <summary>The creature playing this Angel in the current combat, or null outside combat.</summary>
    public static Creature? CreatureOf(this Player player, Angel angel)
    {
        if (angel == Angel.Aria) return player.Creature;
        return player.Creature.Pets.FirstOrDefault(p => p.Monster is AngelPet pet && pet.Angel == angel);
    }

    /// <summary>Which Angel a creature is, or null if it isn't one of them.</summary>
    public static Angel? AngelOf(this Creature creature)
    {
        if (creature.IsPlayer) return creature.Player?.Character is Character.AngelsCharacter ? Angel.Aria : null;
        return creature.Monster is AngelPet pet ? pet.Angel : null;
    }

    public static IEnumerable<Angel> Alive(this Player player) =>
        All.Where(a => player.CreatureOf(a) is { IsAlive: true });
}
