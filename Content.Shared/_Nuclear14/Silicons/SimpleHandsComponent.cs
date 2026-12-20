using Robust.Shared.GameObjects;
using Robust.Shared.Serialization.Manager.Attributes;

namespace Content.Shared._Nuclear14.Silicons;

/// <summary>
/// Gives an entity a fixed number of persistent hand slots on MapInit.
/// This is to allow entities like simple mobs to have hands
/// without needing to worry about shitmed body part system
///
/// For borgs these slots remain present regardless of which module (if any) is selected,
/// allowing the borg to carry and manipulate items at all times.
/// </summary>
[RegisterComponent]
public sealed partial class SimpleHandsComponent : Component
{
    [DataField]
    public int HandCount = 2;
    /// <summary>
    /// id for hand. Number apppended ie... "hand-#"
    /// </summary>
    [DataField]
    public string BaseHandName = "hand";
}
