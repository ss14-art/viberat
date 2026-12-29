using Content.Shared.Administration.Logs;
using Content.Shared.Chat;
using Content.Shared.Database;
using Content.Shared.GameTicking.Components;
using Content.Shared.GameTicking.Rules;
using Content.Shared.Localizations;
using Content.Shared.Station.Systems;
using Content.Shared.StationEvents.Components;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Player;

namespace Content.Shared.StationEvents.Events;

/// <summary>
/// An abstract entity system inherited by all station events for their behavior.
/// </summary>
public abstract partial class StationEventSystem<T> : GameRuleSystem<T> where T : IComponent
{
    [Dependency] protected ISharedAdminLogManager AdminLogManager = default!;
    [Dependency] protected SharedChatSystem ChatSystem = default!;
    [Dependency] protected SharedAudioSystem Audio = default!;
    [Dependency] protected StationSystem Station = default!;

    protected ISawmill Sawmill = default!;

    public override void Initialize()
    {
        base.Initialize();

        Sawmill = LogManager.GetSawmill("stationevents");
    }

    /// <inheritdoc/>
    // rat-edit start
    protected override void Added(Entity<T, GameRuleComponent> ent, ref GameRuleAddedEvent args)
        => AnnounceAdded(ent, ref args, null);

    // Derived events can supply an already formatted announcement without overwriting the prototype key.
    protected void AnnounceAdded(Entity<T, GameRuleComponent> ent, ref GameRuleAddedEvent args, string? announcement)
    // rat-edit end
    {
        base.Added(ent, ref args);

        if (!TryComp<StationEventComponent>(ent, out var stationEvent))
            return;

        AdminLogManager.Add(LogType.EventAnnounced, $"Event added / announced: {ToPrettyString(ent)}");

        // we don't want to send to players who aren't in game (i.e. in the lobby)
        Filter allPlayersInGame = Filter.Empty().AddWhere(GameTicker.UserHasJoinedGame);

        // rat-edit start
        if (announcement == null && stationEvent.StartAnnouncement != null)
            announcement = LocalizedText.Get(stationEvent.StartAnnouncement);
        if (announcement != null)
            ChatSystem.DispatchFilteredAnnouncement(allPlayersInGame, announcement, playSound: false, colorOverride: stationEvent.StartAnnouncementColor);
        // rat-edit end

        Audio.PlayGlobal(stationEvent.StartAudio, allPlayersInGame, true);
    }

    /// <inheritdoc/>
    protected override void Started(Entity<T, GameRuleComponent> ent, ref GameRuleStartedEvent args)
    {
        base.Started(ent, ref args);

        if (!TryComp<StationEventComponent>(ent, out var stationEvent))
            return;

        AdminLogManager.Add(LogType.EventStarted, LogImpact.High, $"Event started: {ToPrettyString(ent)}");

        if (stationEvent.Duration != null)
        {
            var duration = stationEvent.MaxDuration == null
                ? stationEvent.Duration
                : TimeSpan.FromSeconds(RobustRandom.NextDouble(stationEvent.Duration.Value.TotalSeconds,
                    stationEvent.MaxDuration.Value.TotalSeconds));
            stationEvent.EndTime = Timing.CurTime + duration;
        }
    }

    /// <inheritdoc/>
    protected override void Ended(Entity<T> rule, ref GameRuleEndedEvent args)
    {
        base.Ended(rule, ref args);

        if (!TryComp<StationEventComponent>(rule, out var stationEvent))
            return;

        AdminLogManager.Add(LogType.EventStopped, $"Event ended: {ToPrettyString(rule)}");

        // we don't want to send to players who aren't in game (i.e. in the lobby)
        Filter allPlayersInGame = Filter.Empty().AddWhere(GameTicker.UserHasJoinedGame);

        if (stationEvent.EndAnnouncement != null)
            ChatSystem.DispatchFilteredAnnouncement(allPlayersInGame, LocalizedText.Get(stationEvent.EndAnnouncement), playSound: false, colorOverride: stationEvent.EndAnnouncementColor);

        Audio.PlayGlobal(stationEvent.EndAudio, allPlayersInGame, true);
    }

    /// <summary>
    ///     Called every tick when this event is running.
    ///     Events are responsible for their own lifetime, so this handles starting and ending after time.
    /// </summary>
    /// <inheritdoc/>
    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = EntityQueryEnumerator<StationEventComponent, GameRuleComponent>();
        while (query.MoveNext(out var uid, out var stationEvent, out var ruleData))
        {
            if (!GameTicker.IsGameRuleAdded((uid, ruleData)))
                continue;

            if (!GameTicker.IsGameRuleActive((uid, ruleData)) && !HasComp<DelayedStartRuleComponent>(uid))
            {
                GameTicker.StartGameRule((uid, ruleData));
            }
            else if (stationEvent.EndTime != null && Timing.CurTime >= stationEvent.EndTime && GameTicker.IsGameRuleActive((uid, ruleData)))
            {
                GameTicker.EndGameRule((uid, ruleData));
            }
        }
    }
}
