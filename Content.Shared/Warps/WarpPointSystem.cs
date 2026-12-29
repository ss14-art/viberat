using Content.Shared.Examine;
using Content.Shared.Ghost.Components;
using Content.Shared.Pinpointer; // rat-edit

namespace Content.Shared.Warps;

public sealed partial class WarpPointSystem : EntitySystem
{
    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<WarpPointComponent, ExaminedEvent>(OnWarpPointExamine);
    }

    // rat-edit start
    public string GetDisplayLocation(EntityUid uid, WarpPointComponent component)
    {
        if (component.Location is not { } location)
            return Name(uid);

        // Configurable beacons copy their displayed (or player-edited) label into Location.
        // Ordinary warp points instead store a localization key.
        if (HasComp<ConfigurableNavMapBeaconComponent>(uid) &&
            TryComp<NavMapBeaconComponent>(uid, out var beacon) &&
            beacon.Text == location.Id)
            return location.Id;

        return Loc.GetString(location.Id);
    }
    // rat-edit end

    private void OnWarpPointExamine(EntityUid uid, WarpPointComponent component, ExaminedEvent args)
    {
        if (!HasComp<GhostComponent>(args.Examiner))
            return;

        var loc = GetDisplayLocation(uid, component); // rat-edit
        args.PushText(Loc.GetString("warp-point-component-on-examine-success", ("location", loc)));
    }
}
