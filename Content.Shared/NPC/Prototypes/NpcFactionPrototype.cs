using Robust.Shared.Serialization.Manager;
using Robust.Shared.Serialization.Markdown;
using Robust.Shared.Serialization.Markdown.Mapping;
using Robust.Shared.Serialization.Markdown.Validation;
using Robust.Shared.Serialization.Markdown.Value;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom.Prototype.Array;
using Robust.Shared.Serialization.TypeSerializers.Interfaces;


namespace Content.Shared.NPC.Prototypes;

/// <summary>
/// Contains data about this faction's relations with other factions.
/// </summary>
[Prototype("npcFaction"),TypeSerializer]
public sealed partial class NpcFactionPrototype : IPrototype, IInheritingPrototype, ITypeReader<NpcFactionPrototype, MappingDataNode>
{
    [Dependency] private IPrototypeManager _proto = default!;

    [ParentDataField(typeof(AbstractPrototypeIdArraySerializer<NpcFactionPrototype>))]
    public string[]? Parents { get; private set; }

    [NeverPushInheritance]
    [AbstractDataField]
    public bool Abstract { get; private set; }

    [ViewVariables]
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField]
    public bool FriendlyOverwrites = true;

    [DataField]
    public bool AllowSelfHate = false;

    [DataField,AlwaysPushInheritance]
    public List<ProtoId<NpcFactionPrototype>> BaseFactions = new();

    [DataField,AlwaysPushInheritance]
    public List<ProtoId<NpcFactionPrototype>> Friendly = new();

    [DataField,AlwaysPushInheritance]
    public List<ProtoId<NpcFactionPrototype>> Hostile = new();




    public NpcFactionPrototype Read(
        ISerializationManager serializationManager,
        MappingDataNode node,
        IDependencyCollection dependencies,
        SerializationHookContext hookCtx,
        ISerializationContext? context = null,
        ISerializationManager.InstantiationDelegate<NpcFactionPrototype>? instanceProvider = null
    )
    {
        var parents = node.ContainsKey("parent") ? serializationManager.ReadArray<string>(node.Get<DataNode>("parent"),hookCtx, notNullableOverride: true) : null;


        var friends = node.ContainsKey("friendly") ? serializationManager.Read<List<ProtoId<NpcFactionPrototype>>>(node.Get("friendly"),notNullableOverride: true)
            : new List<ProtoId<NpcFactionPrototype>>();
        var hostiles = node.ContainsKey("hostile") ? serializationManager.Read<List<ProtoId<NpcFactionPrototype>>>(node.Get("hostile"),notNullableOverride: true)
            : new List<ProtoId<NpcFactionPrototype>>();
        var baseFactions = node.ContainsKey("baseFactions") ? serializationManager.Read<List<ProtoId<NpcFactionPrototype>>>(node.Get("baseFactions"),notNullableOverride: true)
            : new List<ProtoId<NpcFactionPrototype>>();

        var abstrct = node.ContainsKey("abstract") && node.Get<ValueDataNode>("abstract").AsBool();
        var fRem = !node.ContainsKey("friendlyOverwrites") || node.Get<ValueDataNode>("friendlyOverwrites").AsBool();
        var selfHate = node.ContainsKey("allowSelfHate") && node.Get<ValueDataNode>("abstract").AsBool();
        var id = node.Get<ValueDataNode>("id").Value;

        if (!selfHate)
            hostiles.Remove(id);
        if (fRem)
        {
            foreach (var fren in friends)
                hostiles.Remove(fren);
        }
        else
        {
            foreach (var hostile in hostiles)
                friends.Remove(hostile);
        }

        var npcFact = new NpcFactionPrototype
        {
            Parents = parents,
            Abstract = abstrct,
            ID = id,
            FriendlyOverwrites = fRem,
            AllowSelfHate = selfHate,
            BaseFactions = baseFactions,
            Friendly = friends,
            Hostile = hostiles,
        };

        return npcFact;
    }

    public ValidationNode Validate(ISerializationManager serializationManager, MappingDataNode node,
        IDependencyCollection dependencies,
        ISerializationContext? context = null)
    {
        if (_proto.TryGetKindFrom<NpcFactionPrototype>(out _) && node.TryGetValue("id", out var dataNode) && _proto.HasMapping<NpcFactionPrototype>(((ValueDataNode)dataNode).Value))
            return new ValidatedValueNode(node);
        if(!node.TryGetValue("id", out var dataNode2))
            return new ErrorNode(node, $"{nameof(NpcFactionPrototype)} doesnt have an id");

        return new ErrorNode(node, $"No {nameof(NpcFactionPrototype)} with id {((ValueDataNode)dataNode2).Value} found ");
    }
}

/// <summary>
/// Cached data for the faction prototype. Is modified at runtime, whereas the prototype is not.
/// </summary>
public record struct FactionData
{
    [ViewVariables]
    public bool AllowSelfHate;
    [ViewVariables]
    public HashSet<ProtoId<NpcFactionPrototype>> BaseFactions;

    [ViewVariables]
    public HashSet<ProtoId<NpcFactionPrototype>> Friendly;

    [ViewVariables]
    public HashSet<ProtoId<NpcFactionPrototype>> Hostile;
}
