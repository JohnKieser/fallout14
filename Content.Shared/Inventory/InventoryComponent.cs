using Robust.Shared.Prototypes;
using System.Numerics;
using Robust.Shared.Containers;
using Robust.Shared.GameStates;

namespace Content.Shared.Inventory;

[RegisterComponent, NetworkedComponent]
[Access(typeof(InventorySystem))]
public sealed partial class InventoryComponent : Component
{
    [DataField("templateId")]
    public ProtoId<InventoryTemplatePrototype> TemplateId { get; private set; } = "human";

    [DataField("speciesId")] public string? SpeciesId { get; set; }

    [DataField] public Dictionary<string, SlotDisplacementData> Displacements = [];

    public SlotDefinition[] Slots = Array.Empty<SlotDefinition>();

    public ContainerSlot[] Containers = Array.Empty<ContainerSlot>();
    /// <summary>
    /// By default, do we render generic clothing visual even if
    /// there is not a mapped visual based on species ID
    /// ie... let dog wearing clothing render clothing sprites for humans even if there isn't a dog version
    /// </summary>
    [DataField]
    public bool AllowGenericVisuals = true;
    /// <summary>
    /// Specific inventory slots we want the visuals to show for
    /// Overrides AllowGenericVisuals if it is false
    ///
    /// use case is if dogs can wear stuff but the visuals shouldnt show execpt
    /// for a few visuals like whatever goes in the head slot(hats lol)
    /// </summary>
    [DataField]
    public List<string> GenericVisualSlots = new();

    [DataDefinition]
    public sealed partial class SlotDisplacementData
    {
        [DataField(required: true)]
        public PrototypeLayerData Layer = default!;

        [DataField]
        public string? ShaderOverride = "DisplacedStencilDraw";

        /// <summary>
        /// Scale to apply to clothing layers for this slot. Used to resize clothing for species with different body sizes.
        /// </summary>
        [DataField]
        public Vector2? ClothingScale;
    }
}
