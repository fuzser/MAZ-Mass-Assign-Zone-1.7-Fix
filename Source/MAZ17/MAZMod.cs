using HarmonyLib;
using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace MAZMassAssignZone
{
    public sealed class MAZMod : Mod
    {
        internal static MAZSettings Settings = new MAZSettings();

        public MAZMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<MAZSettings>();
            new Harmony("worldleader.mazmassassignzone").PatchAll(Assembly.GetExecutingAssembly());
        }

        public override string SettingsCategory()
        {
            return "MAZ_SettingsCategory".Translate();
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            Listing_Standard listing = new Listing_Standard();
            listing.Begin(inRect);
            listing.Label("MAZ_ModifierHelp".Translate());
            listing.Gap();

            bool oldListedShift = Settings.ListedRequireShift;
            bool oldListedControl = Settings.ListedRequireControl;
            bool oldListedAlt = Settings.ListedRequireAlt;
            bool oldAllShift = Settings.AllRequireShift;
            bool oldAllControl = Settings.AllRequireControl;
            bool oldAllAlt = Settings.AllRequireAlt;

            listing.Label("MAZ_ListedPawnsShortcutSetting".Translate());
            DrawModifierChoices(
                listing,
                ref Settings.ListedRequireShift,
                ref Settings.ListedRequireControl,
                ref Settings.ListedRequireAlt);
            listing.Label("MAZ_CurrentListedShortcut".Translate(Settings.ListedShortcutLabel));
            listing.GapLine();

            listing.Label("MAZ_AllPawnsShortcutSetting".Translate());
            DrawModifierChoices(
                listing,
                ref Settings.AllRequireShift,
                ref Settings.AllRequireControl,
                ref Settings.AllRequireAlt);
            listing.Label("MAZ_CurrentAllShortcut".Translate(Settings.AllShortcutLabel));

            bool changed =
                oldListedShift != Settings.ListedRequireShift ||
                oldListedControl != Settings.ListedRequireControl ||
                oldListedAlt != Settings.ListedRequireAlt ||
                oldAllShift != Settings.AllRequireShift ||
                oldAllControl != Settings.AllRequireControl ||
                oldAllAlt != Settings.AllRequireAlt;

            if (changed &&
                (Settings.ListedModifierCount == 0 || Settings.AllModifierCount == 0))
            {
                RestorePreviousShortcuts();
                Messages.Message("MAZ_AtLeastOneModifier".Translate(), MessageTypeDefOf.RejectInput, false);
            }
            else if (changed && Settings.ShortcutsConflict)
            {
                RestorePreviousShortcuts();
                Messages.Message("MAZ_ShortcutsMustDiffer".Translate(), MessageTypeDefOf.RejectInput, false);
            }
            else if (changed)
            {
                Settings.Write();
            }

            listing.End();

            void RestorePreviousShortcuts()
            {
                Settings.ListedRequireShift = oldListedShift;
                Settings.ListedRequireControl = oldListedControl;
                Settings.ListedRequireAlt = oldListedAlt;
                Settings.AllRequireShift = oldAllShift;
                Settings.AllRequireControl = oldAllControl;
                Settings.AllRequireAlt = oldAllAlt;
            }
        }

        private static void DrawModifierChoices(
            Listing_Standard listing,
            ref bool requireShift,
            ref bool requireControl,
            ref bool requireAlt)
        {
            listing.CheckboxLabeled("Shift", ref requireShift);
            listing.CheckboxLabeled("Ctrl", ref requireControl);
            listing.CheckboxLabeled("Alt", ref requireAlt);
        }
    }

    public sealed class MAZSettings : ModSettings
    {
        public bool ListedRequireShift = true;
        public bool ListedRequireControl;
        public bool ListedRequireAlt;
        public bool AllRequireShift;
        public bool AllRequireControl;
        public bool AllRequireAlt = true;

        public int ListedModifierCount => CountModifiers(
            ListedRequireShift,
            ListedRequireControl,
            ListedRequireAlt);

        public int AllModifierCount => CountModifiers(
            AllRequireShift,
            AllRequireControl,
            AllRequireAlt);

        public bool ShortcutsConflict =>
            ListedRequireShift == AllRequireShift &&
            ListedRequireControl == AllRequireControl &&
            ListedRequireAlt == AllRequireAlt;

        public string ListedShortcutLabel => BuildShortcutLabel(
            ListedRequireShift,
            ListedRequireControl,
            ListedRequireAlt);

        public string AllShortcutLabel => BuildShortcutLabel(
            AllRequireShift,
            AllRequireControl,
            AllRequireAlt);

        public bool MatchesListed(Event currentEvent) => Matches(
            currentEvent,
            ListedRequireShift,
            ListedRequireControl,
            ListedRequireAlt);

        public bool MatchesAll(Event currentEvent) => Matches(
            currentEvent,
            AllRequireShift,
            AllRequireControl,
            AllRequireAlt);

        public override void ExposeData()
        {
            Scribe_Values.Look(ref ListedRequireShift, "listedRequireShift", true);
            Scribe_Values.Look(ref ListedRequireControl, "listedRequireControl", false);
            Scribe_Values.Look(ref ListedRequireAlt, "listedRequireAlt", false);

            // Preserve the all-pawns shortcut saved by version 1.9.0.
            Scribe_Values.Look(ref AllRequireShift, "requireShift", false);
            Scribe_Values.Look(ref AllRequireControl, "requireControl", false);
            Scribe_Values.Look(ref AllRequireAlt, "requireAlt", true);

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                RepairInvalidSettings();
            }
        }

        private void RepairInvalidSettings()
        {
            if (ListedModifierCount == 0)
            {
                ListedRequireShift = true;
            }

            if (AllModifierCount == 0)
            {
                AllRequireAlt = true;
            }

            if (!ShortcutsConflict)
            {
                return;
            }

            bool listedIsAltOnly = ListedRequireAlt &&
                                   !ListedRequireShift &&
                                   !ListedRequireControl;
            AllRequireShift = false;
            AllRequireControl = listedIsAltOnly;
            AllRequireAlt = !listedIsAltOnly;
        }

        private static int CountModifiers(bool shift, bool control, bool alt) =>
            (shift ? 1 : 0) + (control ? 1 : 0) + (alt ? 1 : 0);

        private static bool Matches(
            Event currentEvent,
            bool requireShift,
            bool requireControl,
            bool requireAlt) =>
            currentEvent.shift == requireShift &&
            currentEvent.control == requireControl &&
            currentEvent.alt == requireAlt;

        private static string BuildShortcutLabel(bool shift, bool control, bool alt)
        {
            List<string> keys = new List<string>(4);
            if (shift)
            {
                keys.Add("Shift");
            }
            if (control)
            {
                keys.Add("Ctrl");
            }
            if (alt)
            {
                keys.Add("Alt");
            }
            keys.Add("MAZ_LeftMouseButton".Translate());
            return string.Join(" + ", keys);
        }
    }

    [HarmonyPatch(typeof(PawnColumnWorker_AllowedArea), nameof(PawnColumnWorker_AllowedArea.DoHeader))]
    internal static class AllowedAreaHeaderPatch
    {
        [HarmonyPrefix]
        private static bool Prefix(Rect rect, PawnTable table)
        {
            if (Find.CurrentMap == null || Event.current == null)
            {
                return true;
            }

            // Listed-pawn mode wins defensively if a hand-edited config somehow
            // makes both shortcuts identical, preventing an accidental map-wide edit.
            if (MAZMod.Settings.MatchesListed(Event.current))
            {
                MassAreaDrawer.Draw(rect, table, allPlayerControlledPawns: false);
                return false;
            }

            if (MAZMod.Settings.MatchesAll(Event.current))
            {
                MassAreaDrawer.Draw(rect, table, allPlayerControlledPawns: true);
                return false;
            }

            return true;
        }
    }

    [HarmonyPatch(typeof(PawnColumnWorker_AllowedArea), "GetHeaderTip")]
    internal static class AllowedAreaHeaderTipPatch
    {
        [HarmonyPostfix]
        private static void Postfix(ref string __result)
        {
            string vanillaMassAssignTip = "AllowedAreaShiftClickTip".Translate();
            string suffix = "\n" + vanillaMassAssignTip;
            if (__result.EndsWith(suffix, StringComparison.Ordinal))
            {
                __result = __result.Substring(0, __result.Length - suffix.Length);
            }

            __result += "\n" + "MAZ_ListedPawnsTip".Translate(MAZMod.Settings.ListedShortcutLabel);
            __result += "\n" + "MAZ_AllPawnsTip".Translate(MAZMod.Settings.AllShortcutLabel);
        }
    }

    internal static class MassAreaDrawer
    {
        internal static void Draw(Rect rect, PawnTable table, bool allPlayerControlledPawns)
        {
            IEnumerable<Area> areas = Find.CurrentMap.areaManager.AllAreas
                .Where(area => area.AssignableAsAllowed());
            int columnCount = areas.Count() + 1;
            float columnWidth = rect.width / columnCount;
            Rect buttonRect = new Rect(rect.x, rect.y, columnWidth, rect.height);

            Text.WordWrap = false;
            Text.Font = GameFont.Tiny;

            if (DrawAreaButton(buttonRect, null, allPlayerControlledPawns))
            {
                AssignArea(null, table, allPlayerControlledPawns);
            }

            buttonRect.x += columnWidth;
            foreach (Area area in areas)
            {
                if (DrawAreaButton(buttonRect, area, allPlayerControlledPawns))
                {
                    AssignArea(area, table, allPlayerControlledPawns);
                }
                buttonRect.x += columnWidth;
            }

            Text.WordWrap = true;
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
        }

        private static void AssignArea(Area? area, PawnTable table, bool allPlayerControlledPawns)
        {
            IEnumerable<Pawn> pawns = allPlayerControlledPawns
                ? Find.CurrentMap.mapPawns.PawnsInFaction(Faction.OfPlayer)
                : table.PawnsListForReading;

            foreach (Pawn pawn in pawns)
            {
                if (pawn.Faction == Faction.OfPlayer &&
                    pawn.playerSettings != null &&
                    pawn.playerSettings.SupportsAllowedAreas)
                {
                    pawn.playerSettings.AreaRestrictionInPawnCurrentMap = area;
                }
            }
        }

        private static bool DrawAreaButton(Rect rect, Area? area, bool allPlayerControlledPawns)
        {
            rect = rect.ContractedBy(1f);
            GUI.DrawTexture(rect, area == null ? BaseContent.GreyTex : area.ColorTexture);

            if (allPlayerControlledPawns)
            {
                GUI.DrawTexture(
                    rect,
                    BaseContent.WhiteTex,
                    ScaleMode.StretchToFill,
                    true,
                    0f,
                    Color.yellow,
                    2f,
                    0f);
            }

            Text.Anchor = TextAnchor.MiddleLeft;
            Rect labelRect = rect.ContractedBy(3f);
            string label = AreaUtility.AreaAllowedLabel_Area(area);
            Widgets.Label(labelRect, label);
            TooltipHandler.TipRegion(rect, label);

            if (!Mouse.IsOver(rect))
            {
                return false;
            }

            area?.MarkForDraw();
            if (!Input.GetMouseButtonDown(0))
            {
                return false;
            }

            SoundDefOf.Designate_DragStandard_Changed.PlayOneShotOnCamera();
            GUI.DrawTexture(
                rect,
                BaseContent.WhiteTex,
                ScaleMode.StretchToFill,
                true,
                0f,
                new Color(1f, 1f, 1f, 0.5f),
                0f,
                0f);
            return true;
        }
    }
}
