using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Torpedia;
using Torpedia.ModSystem;
using Torpedia.Ui;
using Torpedia.Util;
using TorpediaML;
using Brutal.ImGuiApi;
using Brutal.Numerics;

namespace DeeperItemCategories;

public enum ItemCategoryId
{
    All = 0,
    BuildingMaterials,
    BulkyCargo,
    RawResources,
    Ore,
    Fuel,
    FuelRawMaterials,
    FoodCooked,
    FoodRawMaterials,
    Medical,
    BioAndToxins,
    DivingGear,
    Clothing,
    ToolsAndEquipment,
    RepairKits,
    FireExtinguishers,
    Flares,
    WinchAttachments,
    Weapons,
    Ammunition,
    HeavyOrdnance,
    ExplosivesCrafting,
    Supplies,
    BarrelsAndContainers,
    MissionAndResearch
}

public static class ItemCategorizer
{
    public static readonly (ItemCategoryId Id, string Label)[] AllCategories =
    {
        (ItemCategoryId.All, "All Categories"),
        (ItemCategoryId.BuildingMaterials, "Building Materials"),
        (ItemCategoryId.BulkyCargo, "Bulky / Box-Only Cargo"),
        (ItemCategoryId.RawResources, "Raw Resources"),
        (ItemCategoryId.Ore, "Ore"),
        (ItemCategoryId.Fuel, "Fuel"),
        (ItemCategoryId.FuelRawMaterials, "Fuel Raw Materials"),
        (ItemCategoryId.FoodCooked, "Food (Prepared)"),
        (ItemCategoryId.FoodRawMaterials, "Food Raw Materials"),
        (ItemCategoryId.Medical, "Medical"),
        (ItemCategoryId.BioAndToxins, "Bio-Materials & Toxins"),
        (ItemCategoryId.DivingGear, "Diving Gear"),
        (ItemCategoryId.Clothing, "Clothing"),
        (ItemCategoryId.ToolsAndEquipment, "Tools & Equipment"),
        (ItemCategoryId.RepairKits, "Repair Kits"),
        (ItemCategoryId.FireExtinguishers, "Fire Extinguishers"),
        (ItemCategoryId.Flares, "Flares"),
        (ItemCategoryId.WinchAttachments, "Winch Attachments"),
        (ItemCategoryId.Weapons, "Weapons"),
        (ItemCategoryId.Ammunition, "Ammunition (Small)"),
        (ItemCategoryId.HeavyOrdnance, "Torpedoes, Mines & Large Ammo"),
        (ItemCategoryId.ExplosivesCrafting, "Explosives (Crafting)"),
        (ItemCategoryId.Supplies, "Supplies"),
        (ItemCategoryId.BarrelsAndContainers, "Barrels & Containers"),
        (ItemCategoryId.MissionAndResearch, "Mission & Research")
    };

    public static string GetLabel(ItemCategoryId id)
    {
        foreach (var c in AllCategories)
            if (c.Id == id) return c.Label;
        return "All Categories";
    }

    public static ItemCategoryId Classify(ItemDef? def)
    {
        if (def == null) return ItemCategoryId.All;
        var res = ClassifyInternal(def);
        
        return res;
    }

    private static ItemCategoryId ClassifyInternal(ItemDef def)
    {
        string id = def.Id ?? "";
        ItemType flags = def.TypeFlags;
        bool isRaw = (flags & ItemType.RawResource) != 0;
        bool isOre = (flags & ItemType.Ore) != 0;

        // 1. Bio-Materialien & Toxine (Poison, Jelly, JellyFishDrop, JellyGel)
        if (id.Equals("Poison", StringComparison.OrdinalIgnoreCase)
            || id.StartsWith("Jelly", StringComparison.OrdinalIgnoreCase))
            return ItemCategoryId.BioAndToxins;

        // 2. Medical (inkl. VitaminsDef, falls im Grundspiel aktiv)
        if ((flags & ItemType.Medical) != 0 || def is MedKitDef || def is BandageDef || def is VitaminsDef)
            return ItemCategoryId.Medical;

        // 3. Essen (fertig vs. Rohzutaten)
        if ((flags & ItemType.Food) != 0 || def is FoodDef)
            return isRaw ? ItemCategoryId.FoodRawMaterials : ItemCategoryId.FoodCooked;

        // 4. Fiber gehört zu Raw Resources (nicht zu Fuel Raw Materials!)
        if (id.IndexOf("Fiber", StringComparison.OrdinalIgnoreCase) >= 0)
            return ItemCategoryId.RawResources;

        // 5. Brennstoffe (fertig vs. Rohstoffe wie Oil / Coal)
        if ((flags & ItemType.Fuel) != 0)
            return isRaw ? ItemCategoryId.FuelRawMaterials : ItemCategoryId.Fuel;

        // 6. Diving Gear vs. normale Kleidung
        if (def is DivingEquipmentDef)
            return ItemCategoryId.DivingGear;
        if ((flags & ItemType.Clothing) != 0)
            return ItemCategoryId.Clothing;

        // 7. Getrennte Spezial-Ausrüstung
        if (def is RepairKitDef)
            return ItemCategoryId.RepairKits;
        if (def is FireExtinguisherDef)
            return ItemCategoryId.FireExtinguishers;
        if (def is FlareDef)
            return ItemCategoryId.Flares;
        if (def is WinchClampDef || (flags & ItemType.WinchAttachment) != 0)
            return ItemCategoryId.WinchAttachments;

        // 8. Torpedoes, Mines & Large Ammunition zusammen in einer Kategorie
        if (def is TorpedoDef
            || def is NavalMineDef
            || (flags & ItemType.LargeAmmunition) != 0
            || id.IndexOf("Torpedo", StringComparison.OrdinalIgnoreCase) >= 0
            || id.IndexOf("Mine", StringComparison.OrdinalIgnoreCase) >= 0
            || id.IndexOf("DepthCharge", StringComparison.OrdinalIgnoreCase) >= 0)
            return ItemCategoryId.HeavyOrdnance;

        // 9. Crafting-Explosives separat
        if (def is ExplosiveDef || (flags & ItemType.Explosive) != 0 || id.Equals("Explosive", StringComparison.OrdinalIgnoreCase))
            return ItemCategoryId.ExplosivesCrafting;

        // 10. Handwaffen & kleine Munition (Harpunen)
        if (def is WeaponDef)
            return ItemCategoryId.Weapons;
        if (def is AmmunitionDef || (flags & ItemType.Ammunition) != 0)
            return ItemCategoryId.Ammunition;

        // 11. Erze
        if (isOre)
            return ItemCategoryId.Ore;

        // 12. Mission & Forschung
        if ((flags & ItemType.Mission) != 0 || def is MessageBottleDef || def is ResearchBeaconDef)
            return ItemCategoryId.MissionAndResearch;

        // 13. Fässer & Behälter
        if ((flags & ItemType.Barrel) != 0 || def is BarrelDef || def is BuoyDef || def is CoinStrongboxDef)
            return ItemCategoryId.BarrelsAndContainers;

        // 14. Allgemeine Werkzeuge & Ausrüstung
        if (def is EquipmentDef || (flags & ItemType.Equipment) != 0)
            return ItemCategoryId.ToolsAndEquipment;

        // 15. Sperrige / Box-only Fracht (z. B. Computer mit NotStorable) vs. normale Baumaterialien
        if ((flags & ItemType.BuildMaterial) != 0)
            return def.NotStorable ? ItemCategoryId.BulkyCargo : ItemCategoryId.BuildingMaterials;

        // 16. Unverarbeitete Rohstoffe
        if (isRaw || def is ResourceDef)
            return ItemCategoryId.RawResources;

        // 17. Vorräte (Supplies - bleibt exakt wie im Grundspiel!)
        return ItemCategoryId.Supplies;
    }

    public static bool Matches(ItemDef? def, ItemCategoryId selected)
    {
        if (selected == ItemCategoryId.All) return true;
        return Classify(def) == selected;
    }
}
public class DeeperItemCategoriesMod : ITorpediaMod
{
    internal static ModContext Context = null!;
    internal static ItemCategoryId StorageSelectedCategory = ItemCategoryId.All;

    // Multi-Select-Filter für Vessel Information -> RESOURCES und Port Trader (leer = alle anzeigen)
    internal static readonly HashSet<ItemCategoryId> VesselEnabledCategories = new();
    internal static readonly HashSet<ItemCategoryId> TraderEnabledCategories = new();

    private static StorageController? _activeFilterStorage;
    private static float2 _filterPanelPos;
    private static float2 _filterPanelSize;
    private static int _lastFilterFrame = -1;

    private static float2 _vesselWinPos;
    private static float2 _vesselWinSize;
    private static int _lastVesselFrame = -1;

    private static float2 _traderWinPos;
    private static float2 _traderWinSize;
    private static int _lastTraderFrame = -1;

    public void OnLoad(ModContext context)
    {
        Context = context;
        TryPatch(context.Harmony, typeof(ItemDefOnDataLoadPatch));
        
        TryPatch(context.Harmony, typeof(StorageUiFilterColumnPatch));
        TryPatch(context.Harmony, typeof(StorageUiFilterRowPatch));
        TryPatch(context.Harmony, typeof(VesselUiResourceListPatch));
        TryPatch(context.Harmony, typeof(TableSearchMatchesPatch));
        TryPatch(context.Harmony, typeof(VesselWindowKeepHeightPatch));
        
        TryPatch(context.Harmony, typeof(TraderUiDrawGoodsPatch));
        TryPatch(context.Harmony, typeof(TraderUiShowsPatch));
    }

    private static void TryPatch(Harmony harmony, Type patchType)
    {
        try
        {
            harmony.CreateClassProcessor(patchType).Patch();
            Context.Log("Patched: " + patchType.Name);
        }
        catch (Exception ex)
        {
            Context.LogWarning("Patch skipped " + patchType.Name + ": " + ex.Message);
        }
    }

    internal static void OnStorageFilterFrame(StorageController storage)
    {
        int frame = ImGui.GetFrameCount();
        _activeFilterStorage = storage;
        _filterPanelPos = ImGui.GetWindowPos();
        _filterPanelSize = ImGui.GetWindowSize();

        if (_lastFilterFrame != frame)
        {
            _lastFilterFrame = frame;
            DrawDockedStorageCategoriesWindow();
        }
    }

    internal static void OnVesselResourcesFrame()
    {
        int frame = ImGui.GetFrameCount();
        _vesselWinPos = ImGui.GetWindowPos();
        _vesselWinSize = ImGui.GetWindowSize();

        if (_lastVesselFrame != frame)
        {
            _lastVesselFrame = frame;
            DrawDockedMultiSelectWindow("##DeeperVesselCategoriesPanel", _vesselWinPos, _vesselWinSize, VesselEnabledCategories, 16f);
        }
    }

    internal static void OnTraderGoodsFrame()
    {
        int frame = ImGui.GetFrameCount();
        _traderWinPos = ImGui.GetWindowPos();
        _traderWinSize = ImGui.GetWindowSize();

        if (_lastTraderFrame != frame)
        {
            _lastTraderFrame = frame;
            DrawDockedMultiSelectWindow("##DeeperTraderCategoriesPanel", _traderWinPos, _traderWinSize, TraderEnabledCategories, 4f);
        }
    }

    internal static bool IsCategoryShownInMultiSelect(ItemCategoryId cat, HashSet<ItemCategoryId> enabledSet)
    {
        if (enabledSet.Count == 0) return true;
        return enabledSet.Contains(cat);
    }

    // 1. Angedocktes Seiten-Panel für Kisten-FILTER (genau wie bisher!)
    private static void DrawDockedStorageCategoriesWindow()
    {
        var storage = _activeFilterStorage;
        if (storage == null) return;

        var io = ImGui.GetIO();
        float panelW = 385f;
        float panelH = MathF.Max(220f, MathF.Min(_filterPanelSize.Y, 500f));

        float posX = _filterPanelPos.X + _filterPanelSize.X + 4f;
        if (posX + panelW > io.DisplaySize.X - 8f)
            posX = MathF.Max(8f, _filterPanelPos.X - panelW - 4f);

        ImGui.SetNextWindowPos(new float2(posX, _filterPanelPos.Y), ImGuiCond.Always);
        ImGui.SetNextWindowSize(new float2(panelW, panelH), ImGuiCond.Always);

        ImGui.PushStyleColor(ImGuiCol.WindowBg, 0xF21E1C1A);
        ImGui.PushStyleColor(ImGuiCol.Border, 0xFF4A443E);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new float2(8f, 8f));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, 3f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 1f);

        ImGuiWindowFlags flags = ImGuiWindowFlags.NoTitleBar
            | ImGuiWindowFlags.NoResize
            | ImGuiWindowFlags.NoMove
            | ImGuiWindowFlags.NoCollapse
            | ImGuiWindowFlags.NoSavedSettings;

        if (ImGui.Begin("##DeeperStorageCategoriesSidePanel", flags))
        {
            ImGui.PushStyleColor(ImGuiCol.Text, 0xFFF0A830);
            ImGui.Text("CATEGORIES");
            ImGui.PopStyleColor();
            ImGui.Dummy(new float2(0f, 4f));

            foreach (var cat in ItemCategorizer.AllCategories)
            {
                GetCategoryStats(storage, cat.Id, out int totalCount, out int enabledCount);
                if (cat.Id != ItemCategoryId.All && totalCount == 0)
                    continue;

                bool isSelected = (StorageSelectedCategory == cat.Id);
                string label = $"{cat.Label} ({totalCount})##sideCat_{cat.Id}";

                if (isSelected)
                {
                    ImGui.PushStyleColor(ImGuiCol.Header, 0xFF4A3D28);
                    ImGui.PushStyleColor(ImGuiCol.Text, 0xFFFFD070);
                }

                float selectW = panelW - 58f;
                if (ImGui.Selectable(label, isSelected, ImGuiSelectableFlags.None, new float2(selectW, 26f)))
                {
                    StorageSelectedCategory = (isSelected && cat.Id != ItemCategoryId.All)
                        ? ItemCategoryId.All
                        : cat.Id;
                }

                if (isSelected)
                    ImGui.PopStyleColor(2);

                ImGui.SameLine(panelW - 44f);
                bool allChecked = (totalCount > 0 && enabledCount == totalCount);
                bool partialChecked = (enabledCount > 0 && enabledCount < totalCount);

                ImGui.PushStyleColor(ImGuiCol.FrameBg, 0xFF2B2825);
                ImGui.PushStyleColor(ImGuiCol.CheckMark, partialChecked ? 0xFF888888 : 0xFFF0A830);

                bool checkState = allChecked || partialChecked;
                if (ImGui.Checkbox("##chkCat_" + cat.Id, ref checkState))
                {
                    bool targetState = !allChecked;
                    if (cat.Id == ItemCategoryId.All)
                    {
                        if (targetState) storage.EnableAllFilters();
                        else storage.DisableAllFilters();
                    }
                    else
                    {
                        SetCategoryEnabledInStorage(storage, cat.Id, targetState);
                    }
                }
                ImGui.PopStyleColor(2);
            }
        }
        ImGui.End();

        ImGui.PopStyleVar(3);
        ImGui.PopStyleColor(2);
    }

    // 2. Angedocktes Multi-Select-Panel für Vessel Information -> RESOURCES und Port Trader
    private static void DrawDockedMultiSelectWindow(string winId, float2 anchorPos, float2 anchorSize, HashSet<ItemCategoryId> enabledSet, float gapX)
    {
        var io = ImGui.GetIO();
        float panelW = 365f;
        float panelH = 480f;

        float posX = anchorPos.X + anchorSize.X + gapX;
        if (posX + panelW > io.DisplaySize.X - 8f)
            posX = MathF.Max(8f, anchorPos.X - panelW - 4f);

        ImGui.SetNextWindowPos(new float2(posX, anchorPos.Y), ImGuiCond.Always);
        ImGui.SetNextWindowSize(new float2(panelW, panelH), ImGuiCond.Always);

        ImGui.PushStyleColor(ImGuiCol.WindowBg, 0xF21E1C1A);
        ImGui.PushStyleColor(ImGuiCol.Border, 0xFF4A443E);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new float2(8f, 8f));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, 3f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 1f);

        ImGuiWindowFlags flags = ImGuiWindowFlags.NoTitleBar
            | ImGuiWindowFlags.NoResize
            | ImGuiWindowFlags.NoMove
            | ImGuiWindowFlags.NoCollapse
            | ImGuiWindowFlags.NoSavedSettings;

        if (ImGui.Begin(winId, flags))
        {
            ImGui.PushStyleColor(ImGuiCol.Text, 0xFFF0A830);
            ImGui.Text("FILTER CATEGORIES");
            ImGui.PopStyleColor();
            ImGui.Dummy(new float2(0f, 4f));

            bool allActive = (enabledSet.Count == 0);
            float selectW = panelW - 58f;

            // Zeile 1: All Categories (setzt alle Einzelhäkchen zurück / zeigt alles)
            if (ImGui.Selectable("All Categories##msAll_" + winId, allActive, ImGuiSelectableFlags.None, new float2(selectW, 26f)))
            {
                enabledSet.Clear();
            }
            ImGui.SameLine(panelW - 44f);
            ImGui.PushStyleColor(ImGuiCol.FrameBg, 0xFF2B2825);
            ImGui.PushStyleColor(ImGuiCol.CheckMark, 0xFFF0A830);
            bool allChk = allActive;
            if (ImGui.Checkbox("##msChkAll_" + winId, ref allChk))
            {
                enabledSet.Clear();
            }
            ImGui.PopStyleColor(2);

            // Einzelne Kategorien mit Mehrfach-Häkchen
            foreach (var cat in ItemCategorizer.AllCategories)
            {
                if (cat.Id == ItemCategoryId.All) continue;

                bool isChecked = enabledSet.Contains(cat.Id);
                if (isChecked)
                {
                    ImGui.PushStyleColor(ImGuiCol.Header, 0xFF4A3D28);
                    ImGui.PushStyleColor(ImGuiCol.Text, 0xFFFFD070);
                }

                if (ImGui.Selectable(cat.Label + "##msOpt_" + winId + "_" + cat.Id, isChecked, ImGuiSelectableFlags.None, new float2(selectW, 26f)))
                {
                    if (isChecked) enabledSet.Remove(cat.Id);
                    else enabledSet.Add(cat.Id);
}
if (isChecked)
ImGui.PopStyleColor(2);
ImGui.SameLine(panelW - 44f);
ImGui.PushStyleColor(ImGuiCol.FrameBg, 0xFF2B2825);
ImGui.PushStyleColor(ImGuiCol.CheckMark, 0xFFF0A830);
bool chk = isChecked;
if (ImGui.Checkbox("##msChk_" + winId + "_" + cat.Id, ref chk))
{
if (chk) enabledSet.Add(cat.Id);
else enabledSet.Remove(cat.Id);
}
ImGui.PopStyleColor(2);
}
}
ImGui.End();
ImGui.PopStyleVar(3);
ImGui.PopStyleColor(2);
}
private static readonly PropertyInfo? FilterCountProp = AccessTools.Property(typeof(StorageController), "FilterCount");
private static readonly MethodInfo? ReadFilterMethod = AccessTools.Method(typeof(StorageController), "ReadFilter", new[] { typeof(int) });
private static void GetCategoryStats(StorageController storage, ItemCategoryId category, out int totalCount, out int enabledCount)
{
totalCount = 0;
enabledCount = 0;
if (FilterCountProp == null || ReadFilterMethod == null) return;
int total = (int)(FilterCountProp.GetValue(storage) ?? 0);
for (int i = 0; i < total; i++)
{
if (ReadFilterMethod.Invoke(storage, new object[] { i }) is StorageFilter filter
&& ItemCategorizer.Matches(filter.Def, category))
{
totalCount++;
if (filter.Enabled) enabledCount++;
}
}
}
private static void SetCategoryEnabledInStorage(StorageController storage, ItemCategoryId category, bool enabled)
{
if (FilterCountProp == null || ReadFilterMethod == null) return;
int total = (int)(FilterCountProp.GetValue(storage) ?? 0);
for (int i = 0; i < total; i++)
{
if (ReadFilterMethod.Invoke(storage, new object[] { i }) is StorageFilter filter
&& ItemCategorizer.Matches(filter.Def, category))
{
storage.SetFilterEnabled(filter.Item, enabled);
}
}
}
}
[HarmonyPatch(typeof(StorageUi), nameof(StorageUi.DrawFilterColumn))]
internal static class StorageUiFilterColumnPatch
{
static void Postfix(StorageController __0)
{
DeeperItemCategoriesMod.OnStorageFilterFrame(__0);
}
}
[HarmonyPatch(typeof(StorageUi), "DrawFilterRow")]
internal static class StorageUiFilterRowPatch
{
static bool Prefix(StorageFilter __1)
{
return ItemCategorizer.Matches(__1.Def, DeeperItemCategoriesMod.StorageSelectedCategory);
}
}
[HarmonyPatch(typeof(ItemDef), nameof(ItemDef.OnDataLoad))]
internal static class ItemDefOnDataLoadPatch
{
    static void Postfix(ItemDef __instance)
    {
        if (__instance != null)
            ItemCategorizer.Classify(__instance);
    }
}

[HarmonyPatch(typeof(VesselUi), "DrawResourceList")]
internal static class VesselUiResourceListPatch
{
    internal static bool IsDrawingResources = false;

    static void Prefix()
    {
        IsDrawingResources = true;
    }

    static void Postfix()
    {
        IsDrawingResources = false;
        DeeperItemCategoriesMod.OnVesselResourcesFrame();
    }
}

[HarmonyPatch(typeof(TableSearch), nameof(TableSearch.Matches), new[] { typeof(ThingDef) })]
internal static class TableSearchMatchesPatch
{
    static void Postfix(ThingDef __0, ref bool __result)
    {
        if (!__result || !VesselUiResourceListPatch.IsDrawingResources)
            return;

        if (DeeperItemCategoriesMod.VesselEnabledCategories.Count == 0)
            return;

        if (__0 is ItemDef itemDef)
        {
            var cat = ItemCategorizer.Classify(itemDef);
            if (!DeeperItemCategoriesMod.IsCategoryShownInMultiSelect(cat, DeeperItemCategoriesMod.VesselEnabledCategories))
            {
                __result = false;
            }
        }
    }
}
[HarmonyPatch(typeof(HudWindow), "FitHeight", MethodType.Getter)]
internal static class VesselWindowKeepHeightPatch
{
    private static float _lockedHeight = 0f;

    static void Postfix(HudWindow __instance, ref float __result)
    {
        if (__instance == null || __instance.GetType().FullName != "Torpedia.Ui.VesselUi+Window")
            return;

        if (__result > _lockedHeight)
            _lockedHeight = __result;
        else if (_lockedHeight > 0f && DeeperItemCategoriesMod.VesselEnabledCategories.Count > 0)
            __result = _lockedHeight;
    }
}

[HarmonyPatch(typeof(TraderUi), "DrawGoods")]
internal static class TraderUiDrawGoodsPatch
{
    static void Postfix()
    {
        DeeperItemCategoriesMod.OnTraderGoodsFrame();
    }
}

[HarmonyPatch(typeof(TraderUi), "Shows")]
internal static class TraderUiShowsPatch
{
    private static readonly Type? RowType = typeof(TraderUi).Assembly.GetType("Torpedia.Ui.TraderRow");
    private static readonly FieldInfo? DefField = RowType?.GetField("<Def>k__BackingField", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
        ?? RowType?.GetField("Def", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

    static bool Prefix([HarmonyArgument(0)] object rowBoxed, ref bool __result)
    {
        if (DeeperItemCategoriesMod.TraderEnabledCategories.Count == 0 || DefField == null || rowBoxed == null)
            return true;

        var def = DefField.GetValue(rowBoxed) as ItemDef;
        var cat = ItemCategorizer.Classify(def);
        if (!DeeperItemCategoriesMod.IsCategoryShownInMultiSelect(cat, DeeperItemCategoriesMod.TraderEnabledCategories))
        {
            __result = false;
            return false;
        }
        return true;
    }
}










