using Content.Shared.Item;
using Content.Shared.Whitelist;

namespace Content.Shared._Misfits.Silicon;

/// <summary>
/// Keeps player robot hands usable for utility items while refusing floor weapons.
/// </summary>
public sealed partial class ItemPickupBlockerSystem : EntitySystem
{
    [Dependency] private EntityWhitelistSystem _whitelist = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ItemPickupBlockerComponent, PickupAttemptEvent>(OnPickupAttempt);
    }

    private void OnPickupAttempt(EntityUid uid, ItemPickupBlockerComponent comp, PickupAttemptEvent args)
    {
        if (args.Cancelled)
            return;

        bool whitelist = comp.WhitelistDefault || _whitelist.IsWhitelistPass(comp.Whitelist, args.Item);

        bool pass = (comp.WhitelistOverridesBlacklist && whitelist) ||
                      (whitelist && !_whitelist.IsBlacklistPass(comp.Blacklist, args.Item));

        if (!pass)
            args.Cancel();

    }
}
