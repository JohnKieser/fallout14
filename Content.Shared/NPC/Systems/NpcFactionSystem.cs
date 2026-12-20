using Content.Shared.NPC.Components;
using Content.Shared.NPC.Events;
using Content.Shared.NPC.Prototypes;
using Content.Shared.Stealth;
using System.Collections.Frozen;
using System.Runtime.CompilerServices;


namespace Content.Shared.NPC.Systems;

/// <summary>
///     Outlines faction relationships with each other.
///     F14: refactored. All factions relations and ally/enemy exceptions are handled here
///
///     _factions stores all "global" but still mutable faction relations data
///     NpcFactionMemberComponent is mainly used to check faction relations
///     It is meant to be very mutable
///
///     general rules applied if comps are refreshed every change
///     are that any overlaps between friendly and hostile factions
///     are removed, so at most any mixes between 2+ factions makes you neutral
///
///     the custom serializer can have friendlies overwrite hostiles and vice versa
///     and by default it doesnt allow a faction to to have itself as hostiles(can be changed)
///
///     neutrallity is if you are NOT in both hostile and friendly sets
///     relations are seen 1-way
///     ex) A allied to B, but B doesnt care and only knows that A is hostile in its own POV
///
///     Hostiles: kill whoever is here
///     Neutral: Do not care
///     Friendly: Should care if attacked(retalation system may need to be reworked still)
///
/// </summary>
public sealed partial class NpcFactionSystem : EntitySystem
{
    [Robust.Shared.IoC.Dependency] private EntityLookupSystem _lookup = default!;
    [Robust.Shared.IoC.Dependency] private IPrototypeManager _proto = default!;
    [Robust.Shared.IoC.Dependency] private SharedStealthSystem _stealth = default!;
    [Robust.Shared.IoC.Dependency] private SharedTransformSystem _xform = default!;

    private const float NpcDetectionVisibility = 0.15f;

    /// <summary>
    /// To avoid prototype mutability we store an intermediary data class that gets used instead.
    /// refered to as global or cached faction relations
    /// </summary>
    private FrozenDictionary<string, FactionData> _factions = FrozenDictionary<string, FactionData>.Empty;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<NpcFactionMemberComponent, ComponentStartup>(OnFactionStartup);
        SubscribeLocalEvent<PrototypesReloadedEventArgs>(OnProtoReload);


        // InitializeCore();
        InitializeItems();
        ResetAllFactions();
    }

    private void OnProtoReload(PrototypesReloadedEventArgs obj)
    {
        if (obj.WasModified<NpcFactionPrototype>())
            ResetAllFactions();
    }
    /// <summary>
    /// major reset of factions, resetting the 'global' or cached data back to what is written in yaml
    /// then refresh is called on all ents with NpcFactionMemberComponent
    /// doesnt reset an entity back to its original faction, need another comp for that
    /// </summary>
    private void ResetAllFactions()
    {
        _factions = _proto.EnumeratePrototypes<NpcFactionPrototype>().ToFrozenDictionary(
            faction => faction.ID,
            faction => new FactionData
            {
                AllowSelfHate = faction.AllowSelfHate,
                BaseFactions = faction.BaseFactions.ToHashSet(),
                Friendly = faction.Friendly.ToHashSet(),
                Hostile = faction.Hostile.ToHashSet()
            });

        var query = AllEntityQuery<NpcFactionMemberComponent>();
        while (query.MoveNext(out var uid, out var comp))
            RefreshEntityFactions((uid, comp));
    }
    private void OnFactionStartup(Entity<NpcFactionMemberComponent> ent, ref ComponentStartup args)
    {
        RefreshEntityFactions(ent);
    }

    /// <summary>
    /// Refreshes the cached factions for this component.
    /// BaseFaction is not refreshed since it is meant to be a fallback
    /// if ent as no factions. Prevents ents being untargettable by NPCs
    /// </summary>
    private void RefreshEntityFactions(Entity<NpcFactionMemberComponent> ent)
    {
        ent.Comp.FriendlyFactions.Clear();
        ent.Comp.HostileFactions.Clear();

        if(ent.Comp.Factions.Count == 0)
            ent.Comp.Factions.UnionWith(ent.Comp.BaseFactions);

        // get rid of baseFaction once any none basefaction is added
        if (!ent.Comp.Factions.IsSubsetOf(ent.Comp.BaseFactions))
            ent.Comp.Factions.ExceptWith(ent.Comp.BaseFactions);

        foreach (var faction in ent.Comp.Factions)
        {
            // shouldnt be false
            if (!_factions.TryGetValue(faction, out var factionData))
                continue;

            ent.Comp.FriendlyFactions.UnionWith(factionData.Friendly);
            ent.Comp.HostileFactions.UnionWith(factionData.Hostile);
            // need to do this for factionMembersComp added via AddComponentSpecial
            if(ent.Comp.BaseFactions.Count == 0)
                ent.Comp.BaseFactions.UnionWith(factionData.BaseFactions);
        }

        var intersect = new HashSet<ProtoId<NpcFactionPrototype>>(ent.Comp.FriendlyFactions);
        intersect.IntersectWith(ent.Comp.HostileFactions);
        ent.Comp.FriendlyFactions.ExceptWith(intersect);
        ent.Comp.HostileFactions.ExceptWith(intersect);
        if (!ent.Comp.AllowSelfHate)
            ent.Comp.HostileFactions.ExceptWith(ent.Comp.Factions);
    }

    /// <summary>
    /// Returns whether an entity is a member of a faction.
    /// </summary>
    public bool IsMember(Entity<NpcFactionMemberComponent?> ent, string faction)
    {
        if (!Resolve(ent, ref ent.Comp, false))
            return false;

        return ent.Comp.Factions.Contains(faction);
    }

    /// <summary>
    /// Returns whether an entity is a member of any listed faction.
    /// If the list is empty this returns false.
    /// </summary>
    public bool IsMemberOfAny(Entity<NpcFactionMemberComponent?> ent, IEnumerable<ProtoId<NpcFactionPrototype>> factions)
    {
        if (!Resolve(ent, ref ent.Comp, false))
            return false;

        foreach (var faction in factions)
        {
            if (ent.Comp.Factions.Contains(faction))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Adds this entity to the particular faction.
    /// </summary>
    public void AddFaction(Entity<NpcFactionMemberComponent?> ent, string faction, bool dirty = true)
    {
        if (faction == string.Empty)
            return;
        if (!_proto.HasIndex<NpcFactionPrototype>(faction))
        {
            Log.Error($"Unable to find faction {faction}");
            return;
        }

        ent.Comp ??= EnsureComp<NpcFactionMemberComponent>(ent);
        if (!ent.Comp.Factions.Add(faction))
            return;

        RaiseLocalEvent(ent.Owner, new NpcFactionAddedEvent(faction));

        if (dirty)
            RefreshEntityFactions((ent, ent.Comp));
    }

    /// <summary>
    /// Adds this entity to the particular factions.
    /// </summary>
    public void AddFactions(Entity<NpcFactionMemberComponent?> ent, HashSet<ProtoId<NpcFactionPrototype>> factions, bool dirty = true)
    {
        ent.Comp ??= EnsureComp<NpcFactionMemberComponent>(ent);

        foreach (var faction in factions)
        {
            if (!_proto.HasIndex(faction))
            {
                Log.Error($"Unable to find faction {faction}");
                continue;
            }

            RaiseLocalEvent(ent.Owner, new NpcFactionAddedEvent(faction));

            ent.Comp.Factions.Add(faction);
        }

        if (dirty)
            RefreshEntityFactions((ent, ent.Comp));
    }

    /// <summary>
    /// Removes this entity from set faction.
    /// </summary>
    public void RemoveFaction(Entity<NpcFactionMemberComponent?> ent, string faction, bool dirty = true)
    {
        if (faction == string.Empty)
            return;
        if (!_proto.HasIndex<NpcFactionPrototype>(faction))
        {
            Log.Error($"Unable to find faction {faction}");
            return;
        }

        if (!Resolve(ent, ref ent.Comp, false))
            return;

        if (!ent.Comp.Factions.Remove(faction))
            return;

        // i guess this is here
        RaiseLocalEvent(ent.Owner, new NpcFactionRemovedEvent(faction));

        if (dirty)
            RefreshEntityFactions((ent, ent.Comp));
    }

    /// <summary>
    /// Remove this entity from all factions.
    /// note: entities with no factions are neutral/ignored for everyone
    /// most FactionProtos have a baseFaction to fallback to so at least hostile NPCs will target them
    /// </summary>
    public void ClearFactions(Entity<NpcFactionMemberComponent?> ent, bool dirty = true)
    {
        if (!Resolve(ent, ref ent.Comp, false))
            return;

        ent.Comp.Factions.Clear();

        if (dirty)
            RefreshEntityFactions((ent, ent.Comp));
    }


    /// <summary>
    /// Check if faction of source sees target as friend.
    /// Considers exceptions
    /// </summary>
    /// <param name="source">usually an npc</param>
    /// <param name="target">target whose factions we are checking</param>
    /// <returns>true if target's faction is in friends set</returns>
    public bool IsEntityFriendly(Entity<NpcFactionMemberComponent?> source, Entity<NpcFactionMemberComponent?> target)
    {
        if (!Resolve(source, ref source.Comp, false) || !Resolve(target, ref target.Comp, false))
            return false;

        return IsEntityFriendly(source.Comp,(target.Owner,target.Comp));
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool IsEntityFriendly(NpcFactionMemberComponent source, Entity<NpcFactionMemberComponent> target)
    {
        return (source.FriendlyFactions.Overlaps(target.Comp.Factions) ||
            source.ExceptionalFriendlies.Contains(target)) &&
            !source.ExceptionalIgnored.Contains(target);
    }
    /// <summary>
    /// Check if faction of source sees target as hostile.
    /// Considers exceptions
    /// </summary>
    /// <param name="source">usually an npc</param>
    /// <param name="target">target whose factions we are checking</param>
    /// <returns>true if target's faction is in hostile set</returns>
    public bool IsEntityHostile(Entity<NpcFactionMemberComponent?> source, Entity<NpcFactionMemberComponent?> target)
    {
        if (!Resolve(source, ref source.Comp, false) || !Resolve(target, ref target.Comp, false) )
            return false;

        return IsEntityHostile(source.Comp, (target.Owner,target.Comp));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool IsEntityHostile(NpcFactionMemberComponent source, Entity<NpcFactionMemberComponent> target)
    {
        return (source.HostileFactions.Overlaps(target.Comp.Factions) ||
            source.ExceptionalHostiles.Contains(target)) &&
            !source.ExceptionalIgnored.Contains(target);
    }

    /// <summary>
    /// For testing. very explicit full reset that removes even baseFactions and exceptions
    /// This will supply whatever the comp has as a faction at the time
    /// This wont reset an entity back to its "original" faction. Need another comp for that
    /// </summary>
    public void FullFactionReset()
    {
        _factions = _proto.EnumeratePrototypes<NpcFactionPrototype>().ToFrozenDictionary(
            faction => faction.ID,
            faction => new FactionData
            {
                AllowSelfHate = faction.AllowSelfHate,
                BaseFactions = faction.BaseFactions.ToHashSet(),
                Friendly = faction.Friendly.ToHashSet(),
                Hostile = faction.Hostile.ToHashSet()
            });

        var query = AllEntityQuery<NpcFactionMemberComponent>();
        while (query.MoveNext(out var uid, out var comp))
            FullResetEntityFaction((uid, comp));
    }
    private void FullResetEntityFaction(Entity<NpcFactionMemberComponent> ent)
    {
        ent.Comp.FriendlyFactions.Clear();
        ent.Comp.HostileFactions.Clear();
        ent.Comp.BaseFactions.Clear();

        ent.Comp.ExceptionalFriendlies.Clear();
        ent.Comp.ExceptionalHostiles.Clear();
        ent.Comp.ExceptionalIgnored.Clear();

        foreach (var faction in ent.Comp.Factions)
        {
            // shouldnt be false
            if (!_factions.TryGetValue(faction, out var factionData))
                continue;

            ent.Comp.FriendlyFactions.UnionWith(factionData.Friendly);
            ent.Comp.HostileFactions.UnionWith(factionData.Hostile);
            ent.Comp.BaseFactions.UnionWith(factionData.BaseFactions);

        }

        var intersect = new HashSet<ProtoId<NpcFactionPrototype>>(ent.Comp.FriendlyFactions);
        intersect.IntersectWith(ent.Comp.HostileFactions);
        ent.Comp.FriendlyFactions.ExceptWith(intersect);
        ent.Comp.HostileFactions.ExceptWith(intersect);
        if (!ent.Comp.AllowSelfHate)
            ent.Comp.HostileFactions.ExceptWith(ent.Comp.Factions);


    }

}
