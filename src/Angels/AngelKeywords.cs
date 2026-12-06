using System.Collections.Generic;
using System.Linq;
using BaseLib.Patches.Content;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;

namespace AngelsOfDelusion.Angels;

/// <summary>
/// Angel tags. Each is a card keyword shown at the start of the description (like Innate), with a tooltip.
/// BaseLib fills in the enum values and registers them; loc keys are ANGELSOFDELUSION-ARIA etc.
/// </summary>
public static class AngelKeywords
{
    [CustomEnum(null)] [KeywordProperties(AutoKeywordPosition.Before)] public static CardKeyword Aria;
    [CustomEnum(null)] [KeywordProperties(AutoKeywordPosition.Before)] public static CardKeyword Sunna;
    [CustomEnum(null)] [KeywordProperties(AutoKeywordPosition.Before)] public static CardKeyword Nangong;
    [CustomEnum(null)] [KeywordProperties(AutoKeywordPosition.Before)] public static CardKeyword All;

    public static CardKeyword For(Angel angel) => angel switch
    {
        Angel.Aria => Aria,
        Angel.Sunna => Sunna,
        _ => Nangong,
    };

    /// <summary>True if the card has the All tag.</summary>
    public static bool IsAllAngels(this CardModel card) => card.Keywords.Contains(All);

    /// <summary>
    /// The Angels a card counts as: its own tag(s), or all three for an All card. Empty if untagged.
    /// </summary>
    public static IReadOnlyList<Angel> AngelsOf(this CardModel card) =>
        card.IsAllAngels() ? AngelInfo.All : AngelInfo.All.Where(a => card.Keywords.Contains(For(a))).ToList();

    internal static readonly (string Name, string Title, string Description)[] Text =
    {
        ("ARIA", "Aria", "When played, Aria swaps places with the Angel in front."),
        ("SUNNA", "Sunna", "When played, Sunna swaps places with the Angel in front."),
        ("NANGONG", "Nangong", "When played, Nangong Yu swaps places with the Angel in front."),
        ("ALL", "All", "Counts as an Aria, Sunna and Nangong card. Every Angel joins in, and no one swaps."),
    };
}

/// <summary>Adds the tags' titles and tooltips to the card_keywords table (BaseLib only does this for models).</summary>
[HarmonyPatch(typeof(ModelDb), "Init")]
public static class AngelKeywordLocPatch
{
    private static readonly System.Reflection.FieldInfo Translations = AccessTools.Field(typeof(LocTable), "_translations");

    [HarmonyPostfix]
    public static void Postfix()
    {
        if (Translations.GetValue(LocManager.Instance.GetTable("card_keywords")) is not Dictionary<string, string> table) return;
        foreach (var (name, title, description) in AngelKeywords.Text)
        {
            table[$"{MainFile.ModId.ToUpperInvariant()}-{name}.title"] = title;
            table[$"{MainFile.ModId.ToUpperInvariant()}-{name}.description"] = description;
        }
    }
}
