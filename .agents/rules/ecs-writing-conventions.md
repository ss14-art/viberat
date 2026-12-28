How entity systems, components, events, and prototypes are written here, including the current engine-supported generator patterns.

For symbol access and assembly boundaries, see `architecture-and-ownership.md` and `coding-and-api-design.md`. This file covers how ECS code reads.

## System structure

```csharp
namespace Content.Shared.Foo;

public sealed partial class FooSystem : EntitySystem
{
    [Dependency] private SharedContainerSystem _container = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<FooComponent, MapInitEvent>(OnMapInit, after: [typeof(InitialBodySystem)]);
    }
}
```

- `namespace` is `Content.Shared/Server/Client.<Domain>`, never shortened.
- `sealed partial`, one system per concern.
- A type declaring `[Dependency]` fields must be `partial`; every containing type must also be `partial`. Injected fields must not be `readonly`. The engine analyzer reports violations, so do not preserve an older `readonly` form merely because it appears nearby.
- Prefer `[Dependency] private` fields in systems rather than repeated `IoCManager.Resolve<T>()` calls. `EntityQuery<T>` may be injected through `[Dependency]` when a cached query is appropriate; do not also assign it through `GetEntityQuery<T>()` in `Initialize`.
- Match the field name to what the surrounding files use. `_timing`, `_popup`, `_audio`, and `_transform` are the established names. Full table of frequent dependencies, field-name variants, and common `using` namespaces: `.agents/skills/csharp-style/references/dependency-injection.md`.
- For a fixed local-event handler whose signature is supported by the generator, `[SubscribeLocalEvent]` is preferred to a matching manual registration in `Initialize`; retain `before:`/`after:` ordering in the attribute. Do not add both forms.
- Keep explicit `SubscribeLocalEvent` registration when the subscription is conditional, dynamically managed, or otherwise has a lifecycle/order contract the generated subscription cannot preserve. Do not mechanically rewrite existing explicit subscriptions.
- `Initialize` calls `base.Initialize()` first.
- Handlers are `private void On<Thing><Event>`.
- Systems hold no state. Per-entity state belongs in a component.

## Public method signature

All `EntityUid` and `Entity<T?>` parameters come first, then gameplay arguments. The first statement in the body resolves:

```csharp
/// <summary>
/// Sets the stack count.
/// </summary>
public void SetCount(Entity<StackComponent?> stack, int count)
{
    if (!Resolve(stack, ref stack.Comp))
        return;

    stack.Comp.Count = count;
}
```

Over 600 call sites in this repository already use `if (!Resolve(...))`. Use the `?` on the component type to mark it optional, and pass `logMissing: false` when a missing component is an expected outcome rather than an error.

`Resolve` also verifies in `DEBUG` that a non-null component actually belongs to the entity. Do not replace it with a manual `TryGetComponent`.

Reach for `Resolve` overloads for 2 to 4 components. For more components on one entity, make several calls.

## Method Events versus system methods

A system method is the public API. An event is the mechanism underneath it, and only when decoupling is genuinely needed.

```csharp
// Public API on the owning system
public void ChangeDamage(EntityUid uid, DamageSpecifier kind, FixedPoint2 amount)
{
    var ev = new DamageChangeEvent(kind, amount);
    RaiseLocalEvent(ref ev, uid);
}
```

Do not raise a new event merely to reach into another system's component.

## Events

- Prefer `record struct` for new events; use a class when the event must derive from a framework class such as `CancellableEntityEventArgs`.
- For by-reference events, use `[ByRefEvent]` and raise with `ref`:
  ```csharp
  var ev = new AnchorAttemptEvent(target, user);
  RaiseLocalEvent(target, ref ev);
  ```
- Use `readonly record struct` when the event carries no intent to mutate. 155 events in this repository do.
- Handlers for `[ByRefEvent]` payloads take `ref <Event> args`, including `readonly record struct` events.
- Name the event for what happened, with a timing or direction prefix when useful: `BeforeAnchorAttemptEvent`, `DamageChangedEvent`, `AnchorAttemptFailedEvent`.
- `[ByRefEvent]` on a network event additionally needs `[NetSerializable]`.

Modernization: `readonly record struct` where nothing mutates. `record struct` over a hand-written struct gets `Equals`, `GetHashCode`, and pattern matching for free.

## Components

Components hold data and no behavior.

```csharp
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class StackComponent : Component
{
    [DataField, AutoNetworkedField]
    public int Count;
}
```

- `DataField` members use fields, not properties, unless the prototype requires a computed shape.
- Add `required: true` only when the field has no sensible default.
- Do not add setter logic. Use a system method and `[Access(...)]` to restrict mutation (or read/write) to the owning type(s) when the component is shared and the boundary is worth enforcing.
- Use `fieldDeltas: true` on `AutoGenerateComponentState` when fields change independently at different rates. With three or more independently-changing fields it can cut traffic substantially. Call `DirtyField(uid, comp, nameof(...))` instead of `Dirty` so only that field is sent.
- Mark transient runtime-only marker components with `[UnsavedComponent]`. Guard `Terminating(uid)` in removal, unparent, and unbuckle handlers (deletion fires `EntParentChanged`/`Unbuckled` before shutdown); `TryGetMind`'s visitor fallback is not an ownership query, so termination handlers must inspect the container's own `Mind` reference. For long-lived client controllers/UI, attach on `PlayerJoinedServer` rather than `ClientRunLevel.Connected` (which precedes entity-system startup) and detach/rebind across disconnect. In `Update(float)` loops, check timers or changed state before `TryComp` lookups or `Dirty()` calls, and avoid N+1 DB queries on connect or O(N×M) per-player list rebuilds.

Existing code uses the `[DataField] public List<ProtoId<T>> Field = new();` shape. Keep it; `[DataField] public List<ProtoId<T>> Field { get; } = default!;` is equivalent here.



## Prototype ID fields

Never cache a resolved prototype. Resolve it when needed and store the ID:

```csharp
[DataField]
public List<ProtoId<DamageDefinitionPrototype>> Types = new();
```

`ProtoId<T>` and `EntProtoId` are validated at load, so a typo fails fast. Bare strings for prototype references are not.

## Inheriting prototypes

`IInheritingPrototype` plus `[ParentDataField]`, `[NeverPushInheritance]`, and `[AbstractDataField]` is the established shape, as in `Content.Shared/Polymorph/PolymorphPrototype.cs`. Composable prototype hierarchies read better than a wide flat ID list.

Prefer prototypes over enums for anything data-driven or content-extensible. Enums force a code change to add a variant; a prototype does not.

## Extension methods

Do not add extension methods on `EntityUid`, components, or systems. The existing `EntityUid` extensions are legacy. Behavior belongs on the owning system so the call site is discoverable.

## C# language features in ECS code

Use `.agents/skills/csharp-style/SKILL.md` for current supported language features. In ECS code, keep `[DataField]` and other attribute-driven members in the shape required by their serializers and framework APIs; newer property syntax does not make a field-based contract interchangeable with a property. Do not modernize unrelated ECS code as a side effect.

## Anchoring

Use `TransformComponent` anchoring through system helpers. `PhysicsComponent` static-body anchoring is acceptable only when you can defend the specific reason, in the PR description.
