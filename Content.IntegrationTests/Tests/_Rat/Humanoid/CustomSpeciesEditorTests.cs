using Content.Client.Lobby;
using Content.Client.Lobby.UI;
using Content.Client.Players.PlayTimeTracking;
using Content.Client._Rat.Lobby.UI;
using Content.IntegrationTests.Fixtures;
using Content.Shared.Humanoid;
using Content.Shared.Humanoid.Markings;
using Content.Shared.Preferences;
using Robust.Client.Player;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Configuration;
using Robust.Shared.ContentPack;
using Robust.Shared.GameObjects;
using Robust.Shared.Log;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Rat.Humanoid;

public sealed class CustomSpeciesEditorTests : GameTest
{
    [TestCase("Reptilian")]
    [TestCase("Moth")]
    public async Task OptionalTailLayerStaysEmptyAfterImport(string species)
    {
        await Server.WaitAssertion(() =>
        {
            var profile = HumanoidCharacterProfile.DefaultWithSpecies(species);
            profile.CustomSpecies = new CustomSpeciesProfile();
            profile.Appearance.Markings["Torso"].Remove(HumanoidVisualLayers.Tail);
            using var stream = new System.IO.MemoryStream();
            using (var writer = new System.IO.StreamWriter(stream, leaveOpen: true))
                profile.ToDataNode().Write(writer);
            stream.Position = 0;
            var imported = HumanoidCharacterProfile.FromStream(stream, ServerSession!);
            Assert.That(imported.CustomSpecies, Is.Not.Null);
            Assert.That(imported.Appearance.Markings["Torso"].ContainsKey(HumanoidVisualLayers.Tail), Is.False);
        });
    }

    [TestCase(1)]
    [TestCase(2)]
    public async Task LegacyExportWithoutCustomData(int version)
    {
        await Server.WaitAssertion(() =>
        {
            var yaml = $"version: {version}\nforkId: test\nprofile:\n  name: Alex Test\n  species: Human\n" +
                "  flavorText: ''\n  age: 30\n  appearance:\n" +
                (version == 1 ? "    hair: ''\n    facialHair: ''\n    markings: []" : "    markings: {}");
            using var stream = new System.IO.MemoryStream(System.Text.Encoding.UTF8.GetBytes(yaml));
            var profile = HumanoidCharacterProfile.FromStream(stream, ServerSession!);
            Assert.That(profile.CustomSpecies, Is.Null);
            Assert.That(profile.Species.Id, Is.EqualTo("Human"));
        });
    }

    [Test]
    public async Task SwitchProfileModes()
    {
        await Client.WaitAssertion(() =>
        {
            var editor = new HumanoidProfileEditor(
                Client.ResolveDependency<IClientPreferencesManager>(),
                Client.ResolveDependency<IConfigurationManager>(),
                Client.ResolveDependency<IEntityManager>(),
                Client.ResolveDependency<IFileDialogManager>(),
                Client.ResolveDependency<ILogManager>(),
                Client.ResolveDependency<IPlayerManager>(),
                Client.ResolveDependency<IPrototypeManager>(),
                Client.ResolveDependency<IResourceManager>(),
                Client.ResolveDependency<JobRequirementsManager>(),
                Client.ResolveDependency<MarkingManager>());
            var human = HumanoidCharacterProfile.DefaultWithSpecies("Human");
            var custom = human.Clone();
            custom.CustomSpecies = new CustomSpeciesProfile { Name = "Лис", Parts = { ["Head"] = "Moth" } };
            editor.SetProfile(custom, 0);
            var palette = editor.FindControl<SpeciesPalette>("SkinPalette");
            Assert.That(palette.Visible, Is.True);
            Assert.That(palette.FindControl<BoxContainer>("Details").Visible, Is.False);
            palette.Expand(true);
            Assert.That(palette.FindControl<BoxContainer>("Details").Visible, Is.True);
            editor.FindControl<Slider>("BodyWidth").Value = 87;
            editor.FindControl<Slider>("BodyHeight").Value = 112;
            Assert.That(editor.Profile!.CustomSpecies!.Width, Is.EqualTo(87));
            Assert.That(editor.Profile.CustomSpecies.Height, Is.EqualTo(112));
            palette.FindControl<LineEdit>("Hex").SetText("#1d3d63", invokeEvent: true);
            Assert.That(editor.Profile!.Appearance.SkinColor.ToHexNoAlpha(), Is.EqualTo("#1D3D63"));
            editor.FindControl<LineEdit>("SpeciesName").SetText("[bad]", invokeEvent: true);
            Assert.That(editor.FindControl<Button>("SaveButton").Disabled, Is.True);
            editor.FindControl<LineEdit>("SpeciesName").SetText("Лис", invokeEvent: true);
            Assert.That(editor.FindControl<LineEdit>("SpeciesName").Text, Is.EqualTo("Лис"));
            editor.FindControl<LineEdit>("PartSearch").SetText("Moth", invokeEvent: true);
            Assert.That(editor.FindControl<GridContainer>("PartItems").ChildCount, Is.EqualTo(1));
            Assert.That(editor.FindControl<BoxContainer>("PartRows").ChildCount, Is.EqualTo(10));
            editor.FindControl<LineEdit>("CatalogSearch").SetText("MothWingsDefault", invokeEvent: true);
            Assert.That(editor.FindControl<GridContainer>("CatalogItems").ChildCount, Is.Positive);
            editor.FindControl<LineEdit>("CatalogSearch").SetText("", invokeEvent: true);
            var grid = editor.FindControl<GridContainer>("CatalogItems");
            Assert.That(editor.FindControl<BoxContainer>("Filters").ChildCount, Is.EqualTo(9));
            Assert.That(grid.Columns, Is.EqualTo(3));
            Assert.That(grid.ChildCount, Is.InRange(16, 48));
            editor.SetProfile(human, 1);
            Assert.That(palette.Visible, Is.False);
            Assert.That(editor.FindControl<LineEdit>("SpeciesName").Text, Is.Empty);
            editor.Orphan();
        });
    }
}
