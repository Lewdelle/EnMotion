using Dalamud.Game.ClientState.Conditions;
using Dalamud.Interface.Windowing;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using EnMotion.Core;
using EnMotion.Ui;

namespace EnMotion;

public sealed class Plugin : IDalamudPlugin
{
    [PluginService] internal static IDalamudPluginInterface PluginInterface { get; private set; } = null!;
    [PluginService] internal static IDataManager Data { get; private set; } = null!;
    [PluginService] internal static IPluginLog Log { get; private set; } = null!;
    [PluginService] internal static ITextureProvider Textures { get; private set; } = null!;
    [PluginService] internal static IFramework Framework { get; private set; } = null!;
    [PluginService] internal static ICommandManager Commands { get; private set; } = null!;
    [PluginService] internal static IChatGui Chat { get; private set; } = null!;
    [PluginService] internal static ICondition Condition { get; private set; } = null!;
    [PluginService] internal static IClientState ClientState { get; private set; } = null!;

    private readonly Configuration config;
    private readonly Favourites favourites = new();
    private readonly PoseFavourites poseFavourites = new();
    private readonly MainWindow window;
    private readonly ButtonWindow button;
    private WelcomeWindow welcomeWindow = null!;
    private ChangelogWindow changelogWindow = null!;
    private readonly Welcome welcome;
    private readonly WindowSystem windows = new("EnMotion");

    public Plugin()
    {
        // DalamudReflector braucht das zum Installieren im Dependencies-Tab.
        ECommons.ECommonsMain.Init(PluginInterface, this);

        // Null heißt Neuinstallation.
        var savedConfig = PluginInterface.GetPluginConfig();
        config = savedConfig as Configuration ?? new Configuration();
        Loc.Init(PluginInterface, config.Language);
        favourites.Load(config.Favourites);
        poseFavourites.Load(config.PoseFavourites);

        Ui.Widgets.Init(Textures);
        var version = PluginInterface.Manifest.AssemblyVersion.ToString(3);
        var dependencies = new Dependencies(PluginInterface, Log, EnMotionDependencies.Groups);
        window = new MainWindow(config, favourites, poseFavourites, Speichern, version, dependencies,
                                EnMotionAbout.Create(version),
                                () => welcomeWindow.IsOpen = true, () => changelogWindow.IsOpen = true, Log);
        windows.AddWindow(window);

        var fullVersion = PluginInterface.Manifest.AssemblyVersion.ToString();
        var saveLanguage = new Action<string>(code =>
        {
            config.Language = code;
            Speichern();
        });
        welcome = new Welcome(ClientState, fullVersion, savedConfig is not null, config.LastSeenVersion, seen =>
        {
            config.LastSeenVersion = seen;
            Speichern();
        });
        changelogWindow = new ChangelogWindow("EnMotion", EnMotionChangelog.Entries, welcome.IsNew, saveLanguage);
        welcomeWindow = new WelcomeWindow(EnMotionWelcome.Create(version, config, Speichern, window.WechselAnsichtVonAussen),
            dependencies, () => window.IsOpen = true, () => changelogWindow.IsOpen = true, saveLanguage);
        windows.AddWindow(welcomeWindow);
        windows.AddWindow(changelogWindow);
        var repoMoveWindow = new RepoMoveWindow(new RepoMover(Log));
        windows.AddWindow(repoMoveWindow);
        window.Opened = repoMoveWindow.OpenIfNeeded;
        button = new ButtonWindow(config, window.Toggle, Speichern);

        PluginInterface.UiBuilder.Draw += Zeichnen;

        // Ohne OpenMainUi mahnt der Plugin-Installer.
        PluginInterface.UiBuilder.OpenConfigUi += EinstellungenOeffnen;
        PluginInterface.UiBuilder.OpenMainUi += Oeffnen;

        // Dalamud übernimmt den Hilfetext nur bei der Anmeldung.
        BefehlAnmelden();
        Loc.Changed += BefehlAnmelden;

        // Ohne diesen Puls bleibt ein während eines Emotes gewünschter Posenwechsel liegen.
        Framework.Update += Puls;

        PenumbraBridge.Subscribe();

        welcome.Start(() => welcomeWindow.IsOpen = true, () => changelogWindow.IsOpen = true);

        if (!PenumbraBridge.IsAvailable)
        {
            Chat.PrintError($"[EnMotion] {Loc.T(
                $"Penumbra is required: {PenumbraBridge.LastError}",
                $"Penumbra wird benötigt: {PenumbraBridge.LastError}")}");
        }
    }

    private void BefehlAnmelden()
    {
        Commands.RemoveHandler("/enmotion");
        Commands.AddHandler("/enmotion", new Dalamud.Game.Command.CommandInfo((_, _) => Oeffnen())
        {
            HelpMessage = EnMotionAbout.ToggleEffect.ToString(),
        });
    }

    private void Zeichnen()
    {
        if (Condition[ConditionFlag.BetweenAreas] || Condition[ConditionFlag.BetweenAreas51])
            return;

        // IsOpen bleibt unberührt, damit die Fenster nach dem Kampf wiederkommen.
        if (config.HideInCombat && Condition[ConditionFlag.InCombat])
            return;

        windows.Draw();

        if (ClientState.IsLoggedIn)
            button.Draw();
    }

    private static void Puls(IFramework _)
    {
        PoseController.Tick();
        ModVariants.FollowSavedSettings();
    }

    private void Oeffnen() => window.Toggle();

    private void EinstellungenOeffnen() => window.ToggleSettings();

    private void Speichern()
    {
        config.Favourites = [.. favourites.Ids];
        config.PoseFavourites = poseFavourites.ToEntries();
        PluginInterface.SavePluginConfig(config);
    }

    public void Dispose()
    {
        welcome.Dispose();
        Loc.Changed -= BefehlAnmelden;
        Loc.Dispose();
        Commands.RemoveHandler("/enmotion");
        windows.RemoveAllWindows();

        PluginInterface.UiBuilder.Draw -= Zeichnen;
        PluginInterface.UiBuilder.OpenConfigUi -= EinstellungenOeffnen;
        PluginInterface.UiBuilder.OpenMainUi -= Oeffnen;
        Framework.Update -= Puls;
        PenumbraBridge.Unsubscribe();
        ModVariants.ResetAll();

        Speichern();
        ECommons.ECommonsMain.Dispose();
    }
}
