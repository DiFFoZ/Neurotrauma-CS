using Barotrauma.LuaCs.Events;
using MoonSharp.Interpreter;
using System.Xml.Linq;
#pragma warning disable CS0618

namespace Neurotrauma;

public static class Hooks
{
    public static void Register()
    {
        var subscriber = new EventSubscriber();
        var events = Initialization.Instance.EventService;
        events.Subscribe<IEventUpdate>(subscriber);
        events.Subscribe<IEventChangeFallDamage>(subscriber);
        events.Subscribe<IEventCharacterCreated>(subscriber);
        events.Subscribe<IEventCharacterDeath>(subscriber);
        events.Subscribe<IEventGiveCharacterJobItems>(subscriber);
        events.Subscribe<IEventRoundStarted>(subscriber);
        events.Subscribe<IEventItemCreated>(subscriber);
        events.Subscribe<IEventRoundEnded>(subscriber);

        AddLuaHook("character.CPRSuccess", "NTCS.CPRSuccess", OnCPRSuccess);
        AddLuaHook("character.CPRFailed", "NTCS.CPRFailed", OnCPRFailure);
        AddLuaHook("NTCS.CauseScreams", "NTCS.CauseScreams", OnScreamTriggered);
        AddLuaHook("NTCS.SpawnMedicalStarterCrate", "NTCS.SpawnMedicalStarterCrate", OnMedStarterCrateSpawn);
        AddLuaHook("NT.multiscalpel.incision", "NTCS.multiscalpel.incision", OnMultiscalpelIncision);
        AddLuaHook("NT.multiscalpel.bandage", "NTCS.multiscalpel.bandage", OnMultiscalpelBandage);
        AddLuaHook("NT.multiscalpel.speedflex", "NTCS.multiscalpel.speedflex", OnMultiscalpelSpeedflex);
        AddLuaHook("OnInsertedIntoBloodAnalyzer", "NTCS.BloodAnalyzer", OnBloodAnalyzer);
        AddLuaHook("surgerytable.update", "NTCS.SurgeryTable", OnSurgeryTableUpdate);
        AddLuaHook("NT.RotOrgan", "NTCS.RotOrgan", OnOrganRot);
        AddLuaHook("NTCS.DragFast", "NTCS.DragFast", OnFastDrag);
        AddLuaHook("NTCS.setvisualsym", "NTCS.setvisualsym", SetVisualSym);
    }

    public static void AddLuaHook(string name, string id, LuaCsFunc callback)
    {
        // Lua events are not called via our event service, using main event service instead
        LuaCsSetup.Instance.EventService.Add(name, id, callback);
    }

    private sealed class EventSubscriber :
        IEventUpdate,
        IEventChangeFallDamage,
        IEventCharacterCreated,
        IEventCharacterDeath,
        IEventGiveCharacterJobItems,
        IEventRoundStarted,
        IEventItemCreated,
        IEventRoundEnded
    {
        public void OnUpdate(double fixedDeltaTime)
        {
            Hooks.OnThinkUpdate();
        }

        public float? OnChangeFallDamage(float impactDamage, Character character, Vector2 impactPos, Vector2 velocity)
        {
            Hooks.OnFallDamageReceived([impactDamage, character, impactPos, velocity]);
            return 0;
        }

        public void OnCharacterCreated(Character character)
        {
            Hooks.OnCharacterCreated([character]);
        }

        public void OnCharacterDeath(Character character, Affliction causeOfDeathAffliction, CauseOfDeathType causeOfDeathType)
        {
            Hooks.OnCharacterDeath([character, causeOfDeathAffliction, causeOfDeathType]);
        }

        public void OnGiveCharacterJobItems(Character character, WayPoint spawnPoint, bool isPvPMode)
        {
            OnGiveJobItems([character, spawnPoint, isPvPMode]);
        }

        public void OnRoundStart()
        {
            Hooks.OnRoundStart([]);
        }

        public void OnItemCreated(Item item)
        {
            Hooks.OnItemCreated([item]);
        }

        public void OnRoundEnd()
        {
            Hooks.OnRoundEnd([]);
        }
    }

    // All functions that should trigger every tick.
    public static object? OnThinkUpdate(params object[] args)
    {
        NTHumanUpdate.ThinkUpdate();
        return null;
    }

    // All functions that should trigger when falldamage is received.
    public static object? OnFallDamageReceived(params object[] args)
    {
        NTFallDamage.OnChangeFallDamage((float)args[0], (Character)args[1], (Vector2)args[2], (Vector2)args[3]);
        // LuaCs only reads a Lua number here, not null or an int.
        return DynValue.NewNumber(0);
    }

    // All functions that should trigger on character creation.
    public static object? OnCharacterCreated(params object[] args)
    {
        CharacterEvents.OnCharacterCreated(args);
        NTBloodTypes.AddBloodAndImmunityToCharacter(args);
        HF.GiveTraumaticShockImmunity(args);
        return null;
    }

    // All functions that should trigger on character death.
    public static object? OnCharacterDeath(params object[] args)
    {
        CharacterEvents.OnCharacterDeath(args);
        return null;
    }

    // All functions that should trigger on successful CPR application.
    public static object? OnCPRSuccess(params object[] args)
    {
        CPR.OnCPRSuccess(args);
        return null;
    }

    // All functions that should trigger on failed CPR application.
    public static object? OnCPRFailure(params object[] args)
    {
        CPR.OnCPRFailure(args);
        return null;
    }

    // All functions that should trigger when Screams get triggered.
    public static object? OnScreamTriggered(params object[] args)
    {
        Screaming.DoScreaming(args);
        return null;
    }

    // All functions that should trigger when Screams get triggered.
    public static object? OnMedStarterCrateSpawn(params object[] args)
    {
        LootCrates.OnMedStarterCrateSpawn(args);
        return null;
    }

    // All functions that should trigger when Screams get triggered.
    public static object? OnGiveJobItems(params object[] args)
    {
        LootCrates.OnGiveJobItems(args);
        return null;
    }

    // All functions that should trigger when the multiscalpel performs an incision.
    public static object? OnMultiscalpelIncision(params object[] args)
    {
        var item = args[2] as Item;
        if (item != null) NTMultiscalpel.SetMultiscalpelFunction(item, "incision");
        return null;
    }

    // All functions that should trigger when the multiscalpel applies bandages.
    public static object? OnMultiscalpelBandage(params object[] args)
    {
        var item = args[2] as Item;
        if (item != null) NTMultiscalpel.SetMultiscalpelFunction(item, "bandage");
        return null;
    }

    // All functions that should trigger when the multiscalpel uses speedflex.
    public static object? OnMultiscalpelSpeedflex(params object[] args)
    {
        var item = args[2] as Item;
        if (item != null) NTMultiscalpel.SetMultiscalpelFunction(item, "speedflex");
        return null;
    }

    // All functions that should trigger when a blood analyzer is used.
    public static object? OnBloodAnalyzer(params object[] args)
    {
        NTBloodTypes.OnBloodAnalyzer(args);
        return null;
    }

    // All functions that should trigger when a surgery table updates.
    public static object? OnSurgeryTableUpdate(params object[] args)
    {
        NTSurgeryTable.OnSurgeryTableUpdate(args);
        return null;
    }

    // All functions that should trigger when a round starts.
    public static object? OnRoundStart(params object[] args)
    {
        NTItemsData.RefreshCondition();
        NTHumanOptimizer.OptimizeHumans();
        return null;
    }

    // All functions that should trigger when an item is created.
    public static object? OnItemCreated(params object[] args)
    {
        NTItemsData.TryFixCondition(args);
        return null;
    }

    // All functions that should trigger when an organ rots.
    public static object? OnOrganRot(params object[] args)
    {
        NTItemsData.RotOrgan(args);
        return null;
    }

    public static object? SetVisualSym(params object[] args)
    {
        Character? AffectedCharacter = args[2] as Character;
        XElement? element = args[5] as XElement;

        if (element == null || AffectedCharacter == null)
        {
            return null;
        }

        string VisualSymID = element.GetAttributeString("id", "default value");
        double VisualSymStrength = Convert.ToDouble(element.GetAttributeString("strength", "default value"));

        HF.SetVisualSymptom(AffectedCharacter, VisualSymID, (float)VisualSymStrength);

        return null;
    }

    // All functions that should trigger when an item has FastDrag.
    public static object? OnFastDrag(params object[] args)
    {
        Bodybags.DragFast(args);
        return null;
    }

    // All functions that should trigger when a round ends.
    public static object? OnRoundEnd(params object[] args)
    {
        NTHuman.DeadNTHumans.Clear();
        return null;
    }
}