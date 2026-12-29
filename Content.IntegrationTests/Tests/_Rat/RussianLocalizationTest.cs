using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Robust.Shared.Localization;
using Robust.Shared;
using Content.Client.Options.UI;
using Content.Shared.Roles;
using Content.Shared.Localizations;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests;

public sealed class RussianLocalizationTest : GameTest
{
    private static readonly ProtoId<JobPrototype> PassengerJob = "Passenger";
    [SidedDependency(Side.Server)] private ILocalizationManager _localization = null!;
    [SidedDependency(Side.Server)] private IPrototypeManager _prototypes = null!;

    [Test]
    public void UsesRussianByDefault()
    {
        Assert.That(_localization.DefaultCulture?.Name, Is.EqualTo("ru-RU"));
        Assert.That(_localization.GetString("generic-confirm"), Is.EqualTo("Подтвердить"));
    }

    [Test]
    public async Task DisplayTextAcceptsIdsAndLiterals()
    {
        await Server.WaitAssertion(() =>
        {
            Assert.That(LocalizedText.Get("generic-confirm"), Is.EqualTo("Подтвердить"));
            Assert.That(LocalizedText.Get("Готовый текст"), Is.EqualTo("Готовый текст"));
            Assert.That(LocalizedText.Get(null), Is.Empty);
        });
    }

    [Test]
    public async Task JobNameIsLocalized()
    {
        await Server.WaitAssertion(() =>
        {
            Assert.That(_prototypes.Index(PassengerJob).LocalizedName, Is.EqualTo("Пассажир"));
        });
    }

    [Test]
    public async Task SwitchOpenOptionsAndRejectUnknownCulture()
    {
        await Client.WaitAssertion(() =>
        {
            var loc = Client.ResolveDependency<ILocalizationManager>();
            using var menu = new OptionsMenu();
            var initial = menu.Title;
            try
            {
                Client.CfgMan.SetCVar(CVars.LocCultureName, "en-US");
                menu.ReloadLocalization();
                Assert.That(menu.Title, Is.EqualTo(loc.GetString("ui-options-title")));
                Assert.That(menu.Title, Is.Not.EqualTo(initial));
                Client.CfgMan.SetCVar(CVars.LocCultureName, "invalid-culture");
                Assert.That(Client.CfgMan.GetCVar(CVars.LocCultureName), Is.EqualTo("en-US"));
            }
            finally
            {
                Client.CfgMan.SetCVar(CVars.LocCultureName, "ru-RU");
            }
            menu.ReloadLocalization();
            Assert.That(menu.Title, Is.EqualTo(initial));
        });
    }
}
