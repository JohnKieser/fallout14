using Content.Shared.Hands.Components;
using Content.Shared.Hands.EntitySystems;
using Robust.Shared.GameObjects;

namespace Content.Shared._Nuclear14.Silicons;

public sealed class SimpleHandsSystem : EntitySystem
{
    [Dependency] private readonly SharedHandsSystem _hands = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<SimpleHandsComponent, MapInitEvent>(OnMapInit);
    }

    private void OnMapInit(Entity<SimpleHandsComponent> ent, ref MapInitEvent args)
    {
        if (!TryComp<HandsComponent>(ent, out var hands))
            return;

        for (var i = 0; i < ent.Comp.HandCount; i++)
        {
            _hands.AddHand(ent, $"{ent.Comp.BaseHandName}-{i}", HandLocation.Middle, hands);
        }
    }
}
