using Content.Shared.NPC.Prototypes;
using Content.Shared.NPC.Systems;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared.NPC.Components;

[RegisterComponent, NetworkedComponent, Access(typeof(NpcFactionSystem))]
public sealed partial class NpcFactionMemberComponent : Component
{
    /// <summary>
    /// Factions this entity is a part of.
    /// </summary>
    [DataField]
    public HashSet<ProtoId<NpcFactionPrototype>> Factions = new();
    /// <summary>
    /// If false, removes elements from HostileFactions that match with Factions for the entity
    /// Useful if you want to stack 2 factions onto an entity
    /// Not the same as FactionPrototypes which does it for the entire faction since it is stuck to the prototype
    /// </summary>
    [DataField]
    public bool AllowSelfHate = false;
    /// <summary>
    /// If true, friendly factions can give orders to this NPC.
    /// </summary>
    [DataField]
    public bool FriendlyOrderable = false;
    /// <summary>
    /// Cached friendly factions.
    /// </summary>
    [ViewVariables]
    public readonly HashSet<ProtoId<NpcFactionPrototype>> FriendlyFactions = new();

    /// <summary>
    /// Cached hostile factions.
    /// </summary>
    [ViewVariables]
    public readonly HashSet<ProtoId<NpcFactionPrototype>> HostileFactions = new();

    /// <summary>
    /// Base factions that get added onto factions if it gets empty.
    /// Gets removed if any other non-basefaction gets added
    /// Persist on the component
    /// </summary>
    [ViewVariables]
    public readonly HashSet<ProtoId<NpcFactionPrototype>> BaseFactions = new();

    // Nyano - Summary - Begin modified code block: support for specific entities to be friendly.
    /// <summary>
    /// Permanently friendly specific entities. Our summoner, etc.
    /// Would like to separate. Could I do that by extending this method, maybe?
    /// </summary>
    public HashSet<EntityUid> ExceptionalFriendlies = new();
    public HashSet<EntityUid> ExceptionalHostiles = new();
    public HashSet<EntityUid> ExceptionalIgnored = new();
    // Nyano - End modified code block.


}
