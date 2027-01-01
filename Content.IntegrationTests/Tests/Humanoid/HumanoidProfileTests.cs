#nullable enable
using System.Collections.Generic;
using System.Linq;
using Content.Client.Body;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.IntegrationTests.Utility;
using Content.Shared.Body;
using Content.Shared.Chat.Prototypes;
using Content.Shared.Humanoid;
using Content.Shared.Humanoid.Markings;
using Content.Shared.Humanoid.Prototypes;
using Content.Shared.Preferences;
using Content.Shared.Speech.Components;
using Robust.Shared.Enums;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests.Humanoid;

[TestOf(typeof(HumanoidProfileSystem))]
public sealed class HumanoidProfileTests : GameTest
{
    private static readonly EntProtoId BaseSpecies = "MobHuman";
    private static readonly ProtoId<SpeciesPrototype> SlimePerson = "SlimePerson";
    public static readonly ProtoId<EmoteSoundsPrototype> SlimeVoice = "FemaleSlime";

    private static string[] _species = GameDataScrounger.PrototypesOfKind<SpeciesPrototype>();

    [SidedDependency(Side.Server)] private BodySystem _bodySystem = default!;
    [SidedDependency(Side.Server)] private HumanoidProfileSystem _humanoidProfile = default!;
    [SidedDependency(Side.Server)] private MarkingManager _markingManager = default!;
    [SidedDependency(Side.Server)] private SharedVisualBodySystem _visualBody = default!;

    // rat-edit start
    // A donor must change only the visible organ. The base physiology and prototype remain intact.
    [Test]
    public async Task CustomSpeciesValidation()
    {
        await Server.WaitAssertion(() =>
        {
            var profile = HumanoidCharacterProfile.DefaultWithSpecies("Human");
            var custom = new CustomSpeciesProfile
            {
                Name = "  Астра   Лис ",
                Parts = { ["Head"] = "Moth", ["Heart"] = "Moth", ["Eyes"] = "Missing" },
            };
            profile.CustomSpecies = custom;
            custom.Width = -100;
            custom.Height = 5000;
            custom.Validate(profile.Species, SProtoMan, _markingManager);
            Assert.That(custom.Width, Is.EqualTo(CustomSpeciesProfile.MinSize));
            Assert.That(custom.Height, Is.EqualTo(CustomSpeciesProfile.MaxSize));
            Assert.That(custom.Name, Is.EqualTo("Астра Лис"));
            Assert.That(custom.Parts.Count, Is.EqualTo(1));
            Assert.That(CustomSpeciesProfile.NormalizeName("[red]test"), Is.Empty);
            Assert.That(CustomSpeciesProfile.NormalizeName(new string('x', 33)), Is.Empty);
            Assert.That(custom.Matches(profile.Clone().CustomSpecies), Is.True);
            var color = Robust.Shared.Maths.Color.Blue;
            var appearance = profile.Appearance.WithSkinColor(color);
            profile.Appearance = HumanoidCharacterAppearance.EnsureValid(appearance, profile.Species, profile.Sex, true);
            Assert.That(profile.Appearance.SkinColor, Is.EqualTo(color));
            Assert.That(HumanoidCharacterAppearance.EnsureValid(appearance, profile.Species, profile.Sex).SkinColor, Is.Not.EqualTo(color));
            ProtoId<MarkingPrototype> wings = "MothWingsDefault";
            Assert.That(_markingManager.CanBeApplied(MarkingManager.CustomGroup, profile.Sex, SProtoMan.Index(wings)), Is.True);
            profile.Appearance.Markings["Torso"][HumanoidVisualLayers.Tail] = [SProtoMan.Index(wings).AsMarking()];
            using var stream = new System.IO.MemoryStream();
            using (var writer = new System.IO.StreamWriter(stream, leaveOpen: true))
                profile.ToDataNode().Write(writer);
            stream.Position = 0;
            var imported = HumanoidCharacterProfile.FromStream(stream, ServerSession!);
            Assert.That(custom.Matches(imported.CustomSpecies), Is.True);
            Assert.That(imported.Appearance.SkinColor, Is.EqualTo(color));
            Assert.That(imported.Appearance.Markings["Torso"][HumanoidVisualLayers.Tail].Single().MarkingId, Is.EqualTo(wings));
            // Moth requires wings on standard profiles. A custom body can explicitly omit them.
            var bare = HumanoidCharacterAppearance.EnsureValid(new HumanoidCharacterAppearance(), "Moth", profile.Sex, true);
            Assert.That(bare.Markings["Torso"].ContainsKey(HumanoidVisualLayers.Tail), Is.False);
            var standard = HumanoidCharacterAppearance.EnsureValid(new HumanoidCharacterAppearance(), "Moth", profile.Sex);
            Assert.That(standard.Markings["Torso"][HumanoidVisualLayers.Tail], Is.Not.Empty);
            var budget = SProtoMan.Index(CustomSpeciesBudgetPrototype.Default);
            Assert.That(budget.Balance(["Narcolepsy", "Pacifist", "Hemophilia", "Accentless"], SProtoMan),
                Is.EqualTo(budget.Points + budget.MaxBonus - 2));
            LoadDependencies(out var body, out _);
            _visualBody.ApplyProfileTo(body, profile);
            var scale = SEntMan.System<Content.Shared.Sprite.SharedScaleVisualsSystem>();
            Assert.That(scale.GetSpriteScale(body), Is.EqualTo(new System.Numerics.Vector2(0.8f, 1.2f)));
            _bodySystem.TryGetOrgansWithComponent<VisualOrganComponent>(body, out var organs);
            var head = organs.Single(o => o.Comp.Layer is HumanoidVisualLayers.Head).Comp;
            Assert.That(head.Data.RsiPath, Does.Contain("Moth"));
            Assert.That(SComp<HumanoidProfileComponent>(body).Species.Id, Is.EqualTo("Human"));
            profile.CustomSpecies = null;
            _visualBody.ApplyProfileTo(body, profile);
            Assert.That(head.Data.RsiPath, Does.Contain("Human"));
            Assert.That(scale.GetSpriteScale(body), Is.EqualTo(System.Numerics.Vector2.One));
        });
    }
    // rat-edit end

    [Test]
    public async Task EnsureValidLoading()
    {
        await Server.WaitAssertion(() =>
        {
            LoadDependencies(out var body, out var humanoidComponent);

            _humanoidProfile.ApplyProfileTo(body,
                new HumanoidCharacterProfile()
                .WithSex(Sex.Female)
                .WithAge(67)
                .WithGender(Gender.Neuter)
                .WithSpecies(SlimePerson)
                .WithVoice(SlimeVoice));

            var voiceComponent = SComp<VocalComponent>(body);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(humanoidComponent.Age, Is.EqualTo(67));
                Assert.That(humanoidComponent.Sex, Is.EqualTo(Sex.Female));
                Assert.That(humanoidComponent.Gender, Is.EqualTo(Gender.Neuter));
                Assert.That(humanoidComponent.Species, Is.EqualTo(SlimePerson));
                Assert.That(humanoidComponent.Voice, Is.EqualTo(SlimeVoice));
            }

            var speciesProto = SProtoMan.Index(humanoidComponent.Species);

            Assert.That(speciesProto.DefaultSoundsBySex[(int)Sex.Female], Is.EqualTo(voiceComponent.EmoteSounds));
        });
    }

    [Test]
    [TestOf(typeof(HumanoidCharacterProfile)), TestOf(typeof(VisualBodyComponent))]
    [Description("Tests that the game can generate a completely random profile with a completely random species and apply it to a blank body.")]
    public async Task EnsureValidRandom()
    {
        await Server.WaitAssertion(() =>
        {
            LoadDependencies(out var body, out var humanoidComponent);

            var profile = HumanoidCharacterProfile.Random();
            _humanoidProfile.ApplyProfileTo(body, profile);
            _visualBody.ApplyProfileTo(body, profile);

            AssertValidProfile((body, humanoidComponent), profile);
        });
    }

    [Test]
    [TestOf(typeof(HumanoidCharacterProfile)), TestOf(typeof(VisualBodyComponent))]
    [TestCaseSource(nameof(_species))]
    [Description("Tests that every species is able to randomly generate a valid appearance without issues.")]
    public async Task EnsureValidRandomSpecies(string species)
    {
        await Server.WaitAssertion(() =>
        {
            LoadDependencies(out var body, out var humanoidComponent);

            var proto = SProtoMan.Index<SpeciesPrototype>(species);
            var profile = HumanoidCharacterProfile.RandomWithSpecies(species);
            _humanoidProfile.ApplyProfileTo(body, profile);
            _visualBody.ApplyProfileTo(body, profile);

            Assert.That(humanoidComponent.Age, Is.LessThanOrEqualTo(proto.MaxAge), $"Expected age is above the maximum age limit! Current: {humanoidComponent.Age} Max: {proto.MaxAge}");
            Assert.That(humanoidComponent.Age, Is.GreaterThanOrEqualTo(proto.MinAge), $"Expected age is below the minimum age limit! Current: {humanoidComponent.Age} Min: {proto.MinAge}");
            Assert.That(proto.Sexes, Does.Contain(humanoidComponent.Sex), $"Character has sex not found in the species prototype! Current: {humanoidComponent.Sex}");
            Assert.That(humanoidComponent.Species, Is.EqualTo(species), $"Species does not match! Expected: {species} Current: {humanoidComponent.Species}");
            var strategy = SProtoMan.Index(proto.SkinColoration).Strategy;
            Assert.That(strategy.VerifyClampedSkinColor(profile.Appearance.SkinColor, out var reason), Is.True, $"Failed to verify the skin color ({profile.Appearance.SkinColor}) from strategy {strategy}. Reason: {reason}");

            AssertValidProfile((body, humanoidComponent), profile);
        });
    }

    private void LoadDependencies(out EntityUid body, out HumanoidProfileComponent humanoidComponent)
    {
        body = SSpawn(BaseSpecies);
        humanoidComponent = SComp<HumanoidProfileComponent>(body);
    }

    private void AssertValidProfile(Entity<HumanoidProfileComponent> body, HumanoidCharacterProfile profile)
    {
        _bodySystem.TryGetOrgansWithComponent<VisualOrganComponent>(body.Owner, out var organs);

        using (Assert.EnterMultipleScope())
        {
            foreach (var (uid, visualOrgan) in organs)
            {
                Assert.That(visualOrgan.Profile.Sex, Is.EqualTo(profile.Sex), $"Organ {uid} has invalid sex appearance! Expected: {profile.Sex} Current: {visualOrgan.Profile.Sex}");
                Assert.That(visualOrgan.Profile.EyeColor, Is.EqualTo(profile.Appearance.EyeColor), $"Organ {uid} has invalid eye color! Expected: {profile.Appearance.EyeColor} Current: {visualOrgan.Profile.EyeColor}");
                Assert.That(visualOrgan.Profile.SkinColor, Is.EqualTo(profile.Appearance.SkinColor), $"Organ {uid} has invalid skin color! Expected: {profile.Appearance.SkinColor} Current: {visualOrgan.Profile.SkinColor}");
            }
        }

        _bodySystem.TryGetOrgansWithComponent<VisualOrganMarkingsComponent>(body.Owner, out var markings);

        foreach (var (uid, markingOrgan) in markings)
        {
            // Needed to avoid access restrictions
            var data = markingOrgan.MarkingData;
            var groupProto = SProtoMan.Index(data.Group);
            var counts = new Dictionary<HumanoidVisualLayers, int>();
            var freeMarkings = new List<Marking>();
            CEntMan.TryGetComponent<VisualBodyClientComponent>(uid, out var clientComp);
            var markingList = clientComp?.AppliedMarkingsByTarget.GetValueOrDefault(body.Owner) ?? [];

            foreach (var marking in markingList)
            {
                var markingProto = SProtoMan.Index(marking.MarkingId);
                var markingColorCount = markingProto.GetColorCount();

                Assert.That(markingColorCount, Is.EqualTo(marking.MarkingColors.Count), $"Organ {uid} has invald amount of marking sprites! Expected: {marking.MarkingColors.Count} Current: {markingColorCount}");
                Assert.That(_markingManager.CanBeApplied(data.Group, profile.Sex, markingProto), Is.True, $"Marking {markingProto.ID} cannot be applied to group {data.Group.Id} with sex {profile.Sex}");
                Assert.That(data.Layers, Does.Contain(markingProto.BodyPart), $"Organ {uid} marking visual layers do not contain an entry for {markingProto.BodyPart}");
                if (!markingProto.ForcedColoring && groupProto.Appearances.GetValueOrDefault(markingProto.BodyPart)?.MatchSkin != true)
                    freeMarkings.Add(marking);

                if (!groupProto.Limits.TryGetValue(markingProto.BodyPart, out var limits))
                    continue;

                var count = counts.GetValueOrDefault(markingProto.BodyPart);
                Assert.That(count, Is.LessThanOrEqualTo(limits.Limit));
                counts[markingProto.BodyPart] = count + 1;
            }

            if (freeMarkings.Count == markingList.Count)
                continue;

            // Go through the whole list a second time just for the colors!
            foreach (var marking in markingList)
            {
                if (freeMarkings.Contains(marking))
                    continue;

                var markingProto = Server.ProtoMan.Index(marking.MarkingId);

                Assert.That(marking.MarkingColors,
                    Is.EqualTo(MarkingColoring.GetMarkingLayerColors(markingProto, profile.Appearance.SkinColor, profile.Appearance.EyeColor, markingList)));

                if (markingProto.SexRestriction != null)
                    Assert.That(markingProto.SexRestriction, Is.EqualTo(profile.Sex), $"Marking {markingProto.ID} has invalid sex restriction! Expected: {profile.Sex} Current: {markingProto.SexRestriction}");
            }
        }
    }

    [Test]
    [TestOf(typeof(VocalComponent))]
    [TestCaseSource(nameof(_species))]
    [Description($"Tests that a species has corresponding UI entries for their {nameof(VocalComponent)}, as well as sex mappings for their voice entry in {nameof(SpeciesPrototype)}")]
    public async Task EnsureValidVoices(string species)
    {
        await Server.WaitAssertion(() =>
        {
            var proto = SProtoMan.Index<SpeciesPrototype>(species);

            // Species like skeletons don't need UI entries
            if (!proto.RoundStart)
                return;

            var voiceProtos = proto.Voices;
            var sexedProtos = proto.DefaultSoundsBySex.ToHashSet();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(sexedProtos.IsSubsetOf(voiceProtos), $"Species with modified `{nameof(SpeciesPrototype.DefaultSoundsBySex)}` should have an entry added to the `voice` field in the `{nameof(SpeciesPrototype)}`");
                Assert.That(voiceProtos.Union(sexedProtos).Any(), $"Species should have sex mappings for at least one voice set in {nameof(SpeciesPrototype)}");
                Assert.That(proto.DefaultSoundsBySex, Has.Length.EqualTo(3), $"Species should declare a {nameof(SpeciesPrototype.DefaultSoundsBySex)} for every sex");
            }
        });
    }
}
