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
            listing.Label("MAZ_AllPawnsShortcutSetting".Translate());
            listing.Label("MAZ_ModifierHelp".Translate());
            listing.Gap();

            bool oldShift = Settings.RequireShift;
            bool oldControl = Settings.RequireControl;
            bool oldAlt = Settings.RequireAlt;

            listing.CheckboxLabeled("Shift", ref Settings.RequireShift);
            listing.CheckboxLabeled("Ctrl", ref Settings.RequireControl);
            listing.CheckboxLabeled("Alt", ref Settings.RequireAlt);

            if (Settings.ModifierCount == 0)
            {
                Settings.RequireShift = oldShift;
                Settings.RequireControl = oldControl;
                Settings.RequireAlt = oldAlt;
                Messages.Message("MAZ_AtLeastOneModifier".Translate(), MessageTypeDefOf.RejectInput, false);
            }

            if (oldShift != Settings.RequireShift ||
                oldControl != Settings.RequireControl ||
                oldAlt != Settings.RequireAlt)
            {
                Settings.Write();
            }

            listing.Gap();
            listing.Label("MAZ_CurrentShortcut".Translate(Settings.ShortcutLabel));
            listing.End();
        }
    }

    public sealed class MAZSettings : ModSettings
    {
        public bool RequireShift;
        public bool RequireControl;
        public bool RequireAlt = true;

        public int ModifierCount =>
            (RequireShift ? 1 : 0) +
            (RequireControl ? 1 : 0) +
            (RequireAlt ? 1 : 0);

        public string ShortcutLabel
        {
            get
            {
                List<string> keys = new List<string>(4);
                if (RequireShift)
                {
                    keys.Add("Shift");
                }
                if (RequireControl)
                {
                    keys.Add("Ctrl");
                }
                if (RequireAlt)
                {
                    keys.Add("Alt");
                }
                keys.Add("MAZ_LeftMouseButton".Translate());
                return string.Join(" + ", keys);
            }
        }

        public bool Matches(Event currentEvent)
        {
            return currentEvent.shift == RequireShift &&
                   currentEvent.control == RequireControl &&
                   currentEvent.alt == RequireAlt;
        }

        public override void ExposeData()
        {
            Scribe_Values.Look(ref RequireShift, "requireShift", false);
            Scribe_Values.Look(ref RequireControl, "requireControl", false);
            Scribe_Values.Look(ref RequireAlt, "requireAlt", true);

            if (Scribe.mode == LoadSaveMode.PostLoadInit && ModifierCount == 0)
            {
                RequireAlt = true;
            }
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

            if (MAZMod.Settings.Matches(Event.current))
            {
                MassAreaDrawer.Draw(rect, table, allPlayerControlledPawns: true);
                return false;
            }

            if (Event.current.shift)
            {
                MassAreaDrawer.Draw(rect, table, allPlayerControlledPawns: false);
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

            __result += "\n" + "MAZ_ListedPawnsTip".Translate();
            __result += "\n" + "MAZ_AllPawnsTip".Translate(MAZMod.Settings.ShortcutLabel);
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
