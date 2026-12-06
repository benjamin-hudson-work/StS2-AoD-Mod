using System.Collections.Generic;
using AngelsOfDelusion.Angels;
using AngelsOfDelusion.Extensions;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace AngelsOfDelusion.Pets;

/// <summary>
/// Sunna or Nangong Yu. A pet like Osty/Byrdpip: own Creature, own HP bar. Enemies attack whichever
/// Angel is in front (see <see cref="AngelFormation"/>), so a pet only gets hit while she's in front.
/// </summary>
public abstract class AngelPet : CustomPetModel, ILocalizationProvider
{
    protected AngelPet() : base(true) { }

    public abstract Angel Angel { get; }

    /// <summary>Max HP this Angel starts the run with.</summary>
    public abstract int BaseMaxHp { get; }

    protected abstract string SpriteFile { get; }

    public override int MinInitialHp => BaseMaxHp;
    public override int MaxInitialHp => BaseMaxHp;
    public override bool IsHealthBarVisible => true;

    public override NCreatureVisuals? CreateCustomVisuals() => AngelArt.CreateVisuals(SpriteFile);

    public List<(string, string)>? Localization => new MonsterLoc(Angel.DisplayName(), new (string, string)[0]);
}

/// <summary>
/// Sunna, the second Angel. An animated Spine skeleton (rig_middle/, see docs/ANIMATION.md) rather than a PNG.
/// </summary>
public sealed class AngelMiddle : AngelPet
{
    public override Angel Angel => Angel.Sunna;
    public override int BaseMaxHp => 25;
    protected override string SpriteFile => AngelArt.Middle;

    public override string CustomVisualPath => ModAssets.Scene("angel_middle.tscn");
    public override NCreatureVisuals? CreateCustomVisuals() => null;
}

/// <summary>
/// Nangong Yu, the third Angel. An animated Spine skeleton (rig_back/, see docs/ANIMATION.md) rather than a PNG.
/// </summary>
public sealed class AngelBack : AngelPet
{
    public override Angel Angel => Angel.Nangong;
    public override int BaseMaxHp => 25;
    protected override string SpriteFile => AngelArt.Back;

    public override string CustomVisualPath => ModAssets.Scene("angel_back.tscn");
    public override NCreatureVisuals? CreateCustomVisuals() => null;
}
