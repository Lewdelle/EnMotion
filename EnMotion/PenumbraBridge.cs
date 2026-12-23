using Dalamud.Plugin;
using Dalamud.Plugin.Ipc;

namespace EnMotion;

public static class PenumbraBridge
{
    private const string GetCollectionForObjectLabel = "Penumbra.GetCollectionForObject.V5";

    private const string GetChangedItemsForCollectionLabel = "Penumbra.GetChangedItemsForCollection";
    private const string GetModListLabel = "Penumbra.GetModList";
    private const string GetChangedItemsLabel = "Penumbra.GetChangedItems.V5";
    private const string ResolvePlayerPathsLabel = "Penumbra.ResolvePlayerPaths";

    private const string ModSettingChangedLabel = "Penumbra.ModSettingChanged.V5";
    private const string ModAddedLabel = "Penumbra.ModAdded";
    private const string ModDeletedLabel = "Penumbra.ModDeleted";
    private const string ModMovedLabel = "Penumbra.ModMoved";
    private const string ModDirectoryChangedLabel = "Penumbra.ModDirectoryChanged";
    private const string EnabledChangeLabel = "Penumbra.EnabledChange";
    private const string InitializedLabel = "Penumbra.Initialized";
    private const string DisposedLabel = "Penumbra.Disposed";

    // Penumbra meldet Ereignisse auch außerhalb des Zeichen-Threads, deshalb nur Interlocked.
    private static long changeTicks;
    private static readonly List<Action> unsubscribers = [];

    // ModSettingChange in Penumbra.Api: bis 5 gespeicherte Einstellungen, 8 sind vorläufige wie unsere eigenen.
    private const int LastSavedSettingChange = 5;
    private static int savedSettingsChanged;

    public static bool TakeSavedSettingsChange() => Interlocked.Exchange(ref savedSettingsChanged, 0) == 1;

    private static IDalamudPluginInterface Api => EnMotion.Plugin.PluginInterface;

    public static void Subscribe()
    {
        // Das erste Argument ist ein Enum aus Penumbra.Api, hier genügt der int-Wert.
        Listen<int, Guid, string, bool>(ModSettingChangedLabel, (type, _, _, _) =>
        {
            if (type <= LastSavedSettingChange)
                Interlocked.Exchange(ref savedSettingsChanged, 1);

            Mark();
        });
        Listen<string>(ModAddedLabel, _ => Mark());
        Listen<string>(ModDeletedLabel, _ => Mark());
        Listen<string, string>(ModMovedLabel, (_, _) => Mark());
        Listen<string, bool>(ModDirectoryChangedLabel, (_, _) => Mark());
        Listen<bool>(EnabledChangeLabel, _ => Mark());
        Listen(InitializedLabel, () => Mark(immediate: true));
        Listen(DisposedLabel, () => Mark());
    }

    public static void Unsubscribe()
    {
        foreach (var unsubscribe in unsubscribers)
            unsubscribe();

        unsubscribers.Clear();
    }

    private static void Listen(string label, Action action)
    {
        var gate = Api.GetIpcSubscriber<object>(label);
        gate.Subscribe(action);
        unsubscribers.Add(() => gate.Unsubscribe(action));
    }

    private static void Listen<T1>(string label, Action<T1> action)
    {
        var gate = Api.GetIpcSubscriber<T1, object>(label);
        gate.Subscribe(action);
        unsubscribers.Add(() => gate.Unsubscribe(action));
    }

    private static void Listen<T1, T2>(string label, Action<T1, T2> action)
    {
        var gate = Api.GetIpcSubscriber<T1, T2, object>(label);
        gate.Subscribe(action);
        unsubscribers.Add(() => gate.Unsubscribe(action));
    }

    private static void Listen<T1, T2, T3, T4>(string label, Action<T1, T2, T3, T4> action)
    {
        var gate = Api.GetIpcSubscriber<T1, T2, T3, T4, object>(label);
        gate.Subscribe(action);
        unsubscribers.Add(() => gate.Unsubscribe(action));
    }

    // Tick 1 liegt vor jeder Ruhezeit, damit ist die Änderung sofort fällig.
    private static void Mark(bool immediate = false) =>
        Interlocked.Exchange(ref changeTicks, immediate ? 1 : DateTime.UtcNow.Ticks);

    public static bool TryTakeChange(TimeSpan quiet)
    {
        var ticks = Interlocked.Read(ref changeTicks);
        if (ticks == 0 || DateTime.UtcNow.Ticks - ticks < quiet.Ticks)
            return false;

        return Interlocked.CompareExchange(ref changeTicks, 0, ticks) == ticks;
    }

    public static void ClearChange() => Interlocked.Exchange(ref changeTicks, 0);

    public static string? LastError => lastError?.ToString();

    private static LocText? lastError;

    private static void Fail(Exception e) => lastError = new LocText(e.GetType().Name + ": " + e.Message, e.GetType().Name + ": " + e.Message);

    public static Dictionary<string, object?> GetActiveChangedItems()
    {
        try
        {
            // Objektindex 0 ist der eigene Charakter; der Sammlungstyp "Yourself" ist meist nicht belegt.
            var (valid, _, effective) = Api
                .GetIpcSubscriber<int, (bool, bool, (Guid Id, string Name))>(GetCollectionForObjectLabel)
                .InvokeFunc(0);

            if (!valid)
            {
                lastError = new LocText("no character loaded", "kein Charakter geladen");
                return [];
            }

            return Api
                .GetIpcSubscriber<Guid, Dictionary<string, object?>>(GetChangedItemsForCollectionLabel)
                .InvokeFunc(effective.Id);
        }
        catch (Exception e)
        {
            Fail(e);
            return [];
        }
    }

    // Rückgabewerte sind PenumbraApiEc als int, Failed steht für eine Ausnahme beim Aufruf.
    private const string SetTemporaryModSettingsPlayerLabel = "Penumbra.SetTemporaryModSettingsPlayer.V5";
    private const string RemoveTemporaryModSettingsPlayerLabel = "Penumbra.RemoveTemporaryModSettingsPlayer.V5";
    private const string RemoveAllTemporaryModSettingsPlayerLabel = "Penumbra.RemoveAllTemporaryModSettingsPlayer.V5";
    private const string GetCurrentModSettingsWithTempLabel = "Penumbra.GetCurrentModSettingsWithTemp";

    // Negativ heißt: Penumbra sperrt die Einstellung nicht. Die Zahl ist "EMOT" in ASCII.
    public const int TemporaryKey = -0x454D4F54;

    public const string TemporarySource = "EnMotion";

    public const int Failed = -1;

    public static Guid? GetOwnCollection()
    {
        try
        {
            var (valid, _, effective) = Api
                .GetIpcSubscriber<int, (bool, bool, (Guid Id, string Name))>(GetCollectionForObjectLabel)
                .InvokeFunc(0);

            if (valid)
                return effective.Id;

            lastError = new LocText("no character loaded", "kein Charakter geladen");
            return null;
        }
        catch (Exception e)
        {
            Fail(e);
            return null;
        }
    }

    public static string? GetModRoot()
    {
        try
        {
            return Api.GetIpcSubscriber<string>("Penumbra.GetModDirectory").InvokeFunc();
        }
        catch (Exception e)
        {
            Fail(e);
            return null;
        }
    }

    public static (int Code, bool Enabled, int Priority, IReadOnlyDictionary<string, IReadOnlyList<string>> Options)
        GetModSetting(Guid collection, string modDirectory, string modName, bool ignoreTemporary = false)
    {
        try
        {
            var (code, settings) = Api
                .GetIpcSubscriber<Guid, string, string, bool, bool, int,
                    (int, (bool, int, Dictionary<string, List<string>>, bool, bool)?)>(GetCurrentModSettingsWithTempLabel)
                .InvokeFunc(collection, modDirectory, modName, false, ignoreTemporary, 0);

            if (code != 0 || settings is not { } s)
                return (code != 0 ? code : Failed, false, 0, new Dictionary<string, IReadOnlyList<string>>());

            var options = s.Item3.ToDictionary(kv => kv.Key, kv => (IReadOnlyList<string>)kv.Value);
            return (0, s.Item1, s.Item2, options);
        }
        catch (Exception e)
        {
            Fail(e);
            return (Failed, false, 0, new Dictionary<string, IReadOnlyList<string>>());
        }
    }

    public static int SetTemporary(string modDirectory, string modName, int priority,
        IReadOnlyDictionary<string, IReadOnlyList<string>> options)
    {
        try
        {
            return Api
                .GetIpcSubscriber<int, string, string,
                    (bool, bool, int, IReadOnlyDictionary<string, IReadOnlyList<string>>), string, int, int>(
                    SetTemporaryModSettingsPlayerLabel)
                .InvokeFunc(0, modDirectory, modName, (false, true, priority, options), TemporarySource, TemporaryKey);
        }
        catch (Exception e)
        {
            Fail(e);
            return Failed;
        }
    }

    public static int RemoveTemporary(string modDirectory, string modName)
    {
        try
        {
            return Api
                .GetIpcSubscriber<int, string, string, int, int>(RemoveTemporaryModSettingsPlayerLabel)
                .InvokeFunc(0, modDirectory, modName, TemporaryKey);
        }
        catch (Exception e)
        {
            Fail(e);
            return Failed;
        }
    }

    public static int RemoveAllTemporary()
    {
        try
        {
            return Api
                .GetIpcSubscriber<int, int, int>(RemoveAllTemporaryModSettingsPlayerLabel)
                .InvokeFunc(0, TemporaryKey);
        }
        catch (Exception e)
        {
            Fail(e);
            return Failed;
        }
    }

    public static Dictionary<string, string> GetMods()
    {
        try
        {
            return Api.GetIpcSubscriber<Dictionary<string, string>>(GetModListLabel).InvokeFunc();
        }
        catch (Exception e)
        {
            Fail(e);
            return [];
        }
    }

    public static Dictionary<string, object?> GetChangedItems(string modDirectory, string modName)
    {
        try
        {
            return Api
                .GetIpcSubscriber<string, string, Dictionary<string, object?>>(GetChangedItemsLabel)
                .InvokeFunc(modDirectory, modName);
        }
        catch (Exception e)
        {
            Fail(e);
            return [];
        }
    }

    public static string[] Resolve(string[] gamePaths)
    {
        try
        {
            var (forward, _) = Api
                .GetIpcSubscriber<string[], string[], (string[], string[][])>(ResolvePlayerPathsLabel)
                .InvokeFunc(gamePaths, []);

            return forward;
        }
        catch (Exception e)
        {
            Fail(e);
            return [];
        }
    }

    public static bool IsAvailable
    {
        get
        {
            try
            {
                Api.GetIpcSubscriber<Dictionary<string, string>>(GetModListLabel).InvokeFunc();
                return true;
            }
            catch (Exception e)
            {
                lastError = new LocText("Penumbra not reachable: " + e.GetType().Name, "Penumbra nicht erreichbar: " + e.GetType().Name);
                return false;
            }
        }
    }
}
