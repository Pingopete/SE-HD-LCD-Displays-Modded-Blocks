using System;
using System.Collections.Generic;
using Sandbox.Common.ObjectBuilders.Definitions;
using Sandbox.Definitions;
using Sandbox.ModAPI;
using VRage.Game;
using VRage.Game.Components;
using VRage.Utils;

namespace HDLCDDisplaysModdedBlocks
{
    [MySessionComponentDescriptor(MyUpdateOrder.NoUpdate, priority: int.MaxValue)]
    public sealed class HDLCDDisplaysModdedBlocksSession : MySessionComponentBase
    {
        const int Scale = 2;
        const int MaxTextureAxisResolution = 2048;
        const string ChatCommand = "/hdlcdmodded";

        static readonly HashSet<string> VanillaBlockIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Assembler/FoodProcessor",
            "ButtonPanel/LargeBlockConsoleModuleButtons",
            "ButtonPanel/LargeBlockInsetButtonPanel",
            "ButtonPanel/LargeBlockModularBridgeButtonPanel",
            "ButtonPanel/LargeSciFiButtonPanel",
            "ButtonPanel/LargeSciFiButtonTerminal",
            "Cockpit/BuggyCockpit",
            "Cockpit/CockpitOpen",
            "Cockpit/DBSmallBlockFighterCockpit",
            "Cockpit/LargeBlockCaptainDesk",
            "Cockpit/LargeBlockCockpit",
            "Cockpit/LargeBlockCockpitIndustrial",
            "Cockpit/LargeBlockCockpitSeat",
            "Cockpit/LargeBlockConsoleModuleScreens",
            "Cockpit/LargeBlockLabDeskSeat",
            "Cockpit/LargeBlockModularBridgeCockpit",
            "Cockpit/LargeBlockStandingCockpit",
            "Cockpit/LargeBlockSuspendedControlSeat",
            "Cockpit/OpenCockpitLarge",
            "Cockpit/OpenCockpitSmall",
            "Cockpit/RoverCockpit",
            "Cockpit/SmallBlockCapCockpit",
            "Cockpit/SmallBlockCockpit",
            "Cockpit/SmallBlockCockpitIndustrial",
            "Cockpit/SmallBlockFlushCockpit",
            "Cockpit/SmallBlockStandingCockpit",
            "Cockpit/SmallBlockSuspendedControlSeat",
            "Cockpit/SpeederCockpit",
            "Cockpit/SpeederCockpitCompact",
            "ContractBlock/ContractBlock",
            "EmotionControllerBlock/EmotionControllerLarge",
            "EmotionControllerBlock/EmotionControllerSmall",
            "FunctionalBlock/ServicesTerminal",
            "Jukebox/Jukebox",
            "Jukebox/LargeBlockInsetEntertainmentCorner",
            "Jukebox/SmallBlockJukeboxReskin",
            "LCDPanelsBlock/LabEquipment",
            "LCDPanelsBlock/LargeBlockBillboard",
            "LCDPanelsBlock/LargeBlockBillboardRound",
            "LCDPanelsBlock/LargeBlockLabDeskMicroscope",
            "LCDPanelsBlock/MedicalStation",
            "MedicalRoom/InsetRefillStation",
            "MedicalRoom/LargeMedicalRoom",
            "MedicalRoom/LargeMedicalRoomReskin",
            "MedicalRoom/LargeRefillStation",
            "MedicalRoom/SmallRefillStation",
            "MyProgrammableBlock/LargeProgrammableBlock",
            "MyProgrammableBlock/LargeProgrammableBlockReskin",
            "MyProgrammableBlock/SmallProgrammableBlock",
            "MyProgrammableBlock/SmallProgrammableBlockReskin",
            "Projector/LargeBlockConsole",
            "SafeZoneBlock/SafeZoneBlock",
            "StoreBlock/AtmBlock",
            "StoreBlock/StoreBlock",
            "SurvivalKit/SurvivalKit",
            "SurvivalKit/SurvivalKitLarge",
            "SurvivalKit/SurvivalKitLargeReskin",
            "SurvivalKit/SurvivalKitSmallReskin",
            "TextPanel/HoloLCDLarge",
            "TextPanel/HoloLCDSmall",
            "TextPanel/LargeBlockCorner_LCD_1",
            "TextPanel/LargeBlockCorner_LCD_2",
            "TextPanel/LargeBlockCorner_LCD_Flat_1",
            "TextPanel/LargeBlockCorner_LCD_Flat_2",
            "TextPanel/LargeCurvedLCDPanel",
            "TextPanel/LargeDiagonalLCDPanel",
            "TextPanel/LargeFullBlockLCDPanel",
            "TextPanel/LargeLCDPanel",
            "TextPanel/LargeLCDPanel3x3",
            "TextPanel/LargeLCDPanel5x3",
            "TextPanel/LargeLCDPanel5x5",
            "TextPanel/LargeLCDPanelWide",
            "TextPanel/LargeTextPanel",
            "TextPanel/SmallBlockConsoleModuleScreens",
            "TextPanel/SmallBlockCorner_LCD_1",
            "TextPanel/SmallBlockCorner_LCD_2",
            "TextPanel/SmallBlockCorner_LCD_Flat_1",
            "TextPanel/SmallBlockCorner_LCD_Flat_2",
            "TextPanel/SmallCurvedLCDPanel",
            "TextPanel/SmallDiagonalLCDPanel",
            "TextPanel/SmallFullBlockLCDPanel",
            "TextPanel/SmallLCDPanel",
            "TextPanel/SmallLCDPanelWide",
            "TextPanel/SmallTextPanel",
            "TextPanel/TransparentLCDLarge",
            "TextPanel/TransparentLCDSmall",
            "TurretControlBlock/LargeTurretControlBlock",
            "TurretControlBlock/SmallTurretControlBlock",
            "VendingMachine/FoodDispenser",
            "VendingMachine/VendingMachine",
        };

        static readonly List<ActiveScreenAreaPatch> ActiveScreenAreaPatches = new List<ActiveScreenAreaPatch>();
        static readonly List<ActiveTextPanelPatch> ActiveTextPanelPatches = new List<ActiveTextPanelPatch>();

        readonly List<ScreenAreaOriginal> screenAreaOriginals = new List<ScreenAreaOriginal>();
        readonly List<TextPanelOriginal> textPanelOriginals = new List<TextPanelOriginal>();
        bool chatCommandsRegistered;
        bool patchApplied;

        public override void LoadData()
        {
            try
            {
                RegisterChatCommands();
                ApplyPatch();
            }
            catch(Exception e)
            {
                Log("ERROR: Runtime LCD definition patch failed: " + e);
            }
        }

        protected override void UnloadData()
        {
            try
            {
                RevertPatch("UnloadData");
            }
            catch(Exception e)
            {
                Log("ERROR: Runtime LCD definition restore failed: " + e);
            }
            finally
            {
                UnregisterChatCommands();
                screenAreaOriginals.Clear();
                textPanelOriginals.Clear();
                patchApplied = false;
            }
        }

        void ApplyPatch()
        {
            if(patchApplied)
                return;

            int scanned = 0;
            int skippedVanilla = 0;
            int patchedDefinitions = 0;
            int patchedScreenAreas = 0;
            int patchedTextPanelTopLevel = 0;

            foreach(MyDefinitionBase definition in MyDefinitionManager.Static.GetAllDefinitions())
            {
                MyFunctionalBlockDefinition block = definition as MyFunctionalBlockDefinition;
                if(block == null)
                    continue;

                scanned++;

                if(IsVanillaBlock(block))
                {
                    skippedVanilla++;
                    continue;
                }

                int screenAreaChanges = PatchScreenAreas(block);
                int textPanelChanges = PatchTextPanelTopLevelResolution(block);

                if(screenAreaChanges > 0 || textPanelChanges > 0)
                {
                    patchedDefinitions++;
                    patchedScreenAreas += screenAreaChanges;
                    patchedTextPanelTopLevel += textPanelChanges;
                    Log("Patched " + FormatId(block.Id) + " from " + GetContextName(block.Context)
                        + " (screen areas: " + screenAreaChanges + ", text panel top-level: " + textPanelChanges + ")");
                }
            }

            patchApplied = true;

            Log("Finished. Scanned " + scanned
                + " functional block definitions; skipped " + skippedVanilla
                + " vanilla/base definitions; patched " + patchedDefinitions
                + " modded definitions, " + patchedScreenAreas
                + " screen areas, and " + patchedTextPanelTopLevel
                + " top-level text panel resolutions.");
        }

        void RevertPatch(string reason)
        {
            if(!patchApplied)
                return;

            int restoredScreenAreas = 0;
            int skippedScreenAreas = 0;
            int restoredTextPanels = 0;
            int skippedTextPanels = 0;

            for(int i = 0; i < screenAreaOriginals.Count; i++)
            {
                ScreenAreaOriginal original = screenAreaOriginals[i];
                if(original.Screen.TextureResolution == original.PatchedTextureResolution)
                {
                    original.Screen.TextureResolution = original.OriginalTextureResolution;
                    restoredScreenAreas++;
                }
                else
                {
                    skippedScreenAreas++;
                }

                RemoveActivePatch(original.Screen);
            }

            for(int i = 0; i < textPanelOriginals.Count; i++)
            {
                TextPanelOriginal original = textPanelOriginals[i];
                if(original.Definition.TextureResolution == original.PatchedTextureResolution)
                {
                    original.Definition.TextureResolution = original.OriginalTextureResolution;
                    restoredTextPanels++;
                }
                else
                {
                    skippedTextPanels++;
                }

                RemoveActivePatch(original.Definition);
            }

            patchApplied = false;
            screenAreaOriginals.Clear();
            textPanelOriginals.Clear();

            Log(reason + " restored " + restoredScreenAreas + " screen areas and " + restoredTextPanels
                + " top-level text panel resolutions; skipped " + skippedScreenAreas + " screen areas and "
                + skippedTextPanels + " top-level text panel resolutions that no longer matched this mod's patched value.");
        }

        int PatchScreenAreas(MyFunctionalBlockDefinition block)
        {
            if(block.ScreenAreas == null || block.ScreenAreas.Count == 0)
                return 0;

            int changed = 0;
            for(int i = 0; i < block.ScreenAreas.Count; i++)
            {
                ScreenArea screen = block.ScreenAreas[i];
                TextureResolutionPatch existingPatch;
                if(TryGetActivePatch(screen, out existingPatch))
                {
                    StoreOriginal(screen, existingPatch);
                    continue;
                }

                int oldResolution = screen.TextureResolution;
                int newResolution = ScaleResolution(oldResolution, screen.ScreenWidth, screen.ScreenHeight);

                if(newResolution > oldResolution)
                {
                    TextureResolutionPatch patch = new TextureResolutionPatch(oldResolution, newResolution);
                    AddActivePatch(screen, patch);
                    StoreOriginal(screen, patch);
                    screen.TextureResolution = newResolution;
                    changed++;
                }
            }

            return changed;
        }

        int PatchTextPanelTopLevelResolution(MyFunctionalBlockDefinition block)
        {
            MyTextPanelDefinition textPanel = block as MyTextPanelDefinition;
            if(textPanel == null)
                return 0;

            TextureResolutionPatch existingPatch;
            if(TryGetActivePatch(textPanel, out existingPatch))
            {
                StoreOriginal(textPanel, existingPatch);
                return 0;
            }

            int oldResolution = textPanel.TextureResolution;
            int newResolution = ScaleResolution(oldResolution, textPanel.ScreenWidth, textPanel.ScreenHeight);
            if(newResolution <= oldResolution)
                return 0;

            TextureResolutionPatch patch = new TextureResolutionPatch(oldResolution, newResolution);
            AddActivePatch(textPanel, patch);
            StoreOriginal(textPanel, patch);
            textPanel.TextureResolution = newResolution;
            return 1;
        }

        static bool TryGetActivePatch(ScreenArea screen, out TextureResolutionPatch patch)
        {
            for(int i = 0; i < ActiveScreenAreaPatches.Count; i++)
            {
                ActiveScreenAreaPatch activePatch = ActiveScreenAreaPatches[i];
                if(ReferenceEquals(activePatch.Screen, screen))
                {
                    patch = activePatch.Patch;
                    return true;
                }
            }

            patch = null;
            return false;
        }

        static bool TryGetActivePatch(MyTextPanelDefinition definition, out TextureResolutionPatch patch)
        {
            for(int i = 0; i < ActiveTextPanelPatches.Count; i++)
            {
                ActiveTextPanelPatch activePatch = ActiveTextPanelPatches[i];
                if(ReferenceEquals(activePatch.Definition, definition))
                {
                    patch = activePatch.Patch;
                    return true;
                }
            }

            patch = null;
            return false;
        }

        static void AddActivePatch(ScreenArea screen, TextureResolutionPatch patch)
        {
            ActiveScreenAreaPatches.Add(new ActiveScreenAreaPatch(screen, patch));
        }

        static void AddActivePatch(MyTextPanelDefinition definition, TextureResolutionPatch patch)
        {
            ActiveTextPanelPatches.Add(new ActiveTextPanelPatch(definition, patch));
        }

        static void RemoveActivePatch(ScreenArea screen)
        {
            for(int i = ActiveScreenAreaPatches.Count - 1; i >= 0; i--)
            {
                if(ReferenceEquals(ActiveScreenAreaPatches[i].Screen, screen))
                    ActiveScreenAreaPatches.RemoveAt(i);
            }
        }

        static void RemoveActivePatch(MyTextPanelDefinition definition)
        {
            for(int i = ActiveTextPanelPatches.Count - 1; i >= 0; i--)
            {
                if(ReferenceEquals(ActiveTextPanelPatches[i].Definition, definition))
                    ActiveTextPanelPatches.RemoveAt(i);
            }
        }

        static int ScaleResolution(int oldResolution, int screenWidth, int screenHeight)
        {
            if(oldResolution <= 0)
                return oldResolution;

            int axisMultiplier = GetLongAxisMultiplier(screenWidth, screenHeight);
            long doubledResolution = (long)oldResolution * Scale;
            long doubledLongAxis = doubledResolution * axisMultiplier;

            if(doubledLongAxis > MaxTextureAxisResolution)
            {
                long cappedResolution = MaxTextureAxisResolution / axisMultiplier;
                if(cappedResolution < doubledResolution)
                    doubledResolution = cappedResolution;
            }

            return doubledResolution > oldResolution ? (int)doubledResolution : oldResolution;
        }

        static int GetLongAxisMultiplier(int screenWidth, int screenHeight)
        {
            int max = Math.Max(screenWidth, screenHeight);
            int min = Math.Min(screenWidth, screenHeight);
            if(min <= 0 || max <= min)
                return 1;

            int ratio = max / min;
            int multiplier = 1;
            while(multiplier <= int.MaxValue / 2 && multiplier * 2 <= ratio)
                multiplier *= 2;

            return multiplier;
        }

        void StoreOriginal(ScreenArea screen, TextureResolutionPatch patch)
        {
            for(int i = 0; i < screenAreaOriginals.Count; i++)
            {
                if(ReferenceEquals(screenAreaOriginals[i].Screen, screen))
                    return;
            }

            screenAreaOriginals.Add(new ScreenAreaOriginal(screen, patch.OriginalTextureResolution, patch.PatchedTextureResolution));
        }

        void StoreOriginal(MyTextPanelDefinition definition, TextureResolutionPatch patch)
        {
            for(int i = 0; i < textPanelOriginals.Count; i++)
            {
                if(ReferenceEquals(textPanelOriginals[i].Definition, definition))
                    return;
            }

            textPanelOriginals.Add(new TextPanelOriginal(definition, patch.OriginalTextureResolution, patch.PatchedTextureResolution));
        }

        void RegisterChatCommands()
        {
            if(chatCommandsRegistered)
                return;

            if(MyAPIGateway.Utilities == null || MyAPIGateway.Utilities.IsDedicated)
                return;

            MyAPIGateway.Utilities.MessageEntered += OnMessageEntered;
            chatCommandsRegistered = true;
        }

        void UnregisterChatCommands()
        {
            if(!chatCommandsRegistered)
                return;

            if(MyAPIGateway.Utilities != null && !MyAPIGateway.Utilities.IsDedicated)
                MyAPIGateway.Utilities.MessageEntered -= OnMessageEntered;

            chatCommandsRegistered = false;
        }

        void OnMessageEntered(string messageText, ref bool sendToOthers)
        {
            if(string.IsNullOrWhiteSpace(messageText))
                return;

            string trimmed = messageText.Trim();
            if(!trimmed.StartsWith(ChatCommand, StringComparison.OrdinalIgnoreCase))
                return;

            sendToOthers = false;

            string arg = trimmed.Length > ChatCommand.Length ? trimmed.Substring(ChatCommand.Length).Trim() : "status";
            if(arg.Length == 0)
                arg = "status";

            if(arg.Equals("toggle", StringComparison.OrdinalIgnoreCase))
            {
                if(patchApplied)
                {
                    RevertPatch("Debug toggle");
                    ShowMessage("debug patch OFF. Existing LCD render textures may need a reload or block rebuild to refresh.");
                }
                else
                {
                    ApplyPatch();
                    ShowMessage("debug patch ON. Existing LCD render textures may need a reload or block rebuild to refresh.");
                }
            }
            else if(arg.Equals("on", StringComparison.OrdinalIgnoreCase))
            {
                ApplyPatch();
                ShowMessage("debug patch ON.");
            }
            else if(arg.Equals("off", StringComparison.OrdinalIgnoreCase))
            {
                RevertPatch("Debug toggle");
                ShowMessage("debug patch OFF.");
            }
            else if(arg.Equals("status", StringComparison.OrdinalIgnoreCase))
            {
                ShowMessage("debug patch is " + (patchApplied ? "ON" : "OFF")
                    + "; tracked originals: " + screenAreaOriginals.Count
                    + " screen areas, " + textPanelOriginals.Count
                    + " top-level text panels.");
            }
            else
            {
                ShowMessage("commands: " + ChatCommand + " status|toggle|on|off");
            }
        }

        static void ShowMessage(string message)
        {
            MyAPIGateway.Utilities.ShowMessage("HD LCD Displays", message);
        }

        static bool IsVanillaBlock(MyFunctionalBlockDefinition block)
        {
            if(block.Context != null && block.Context.IsBaseGame)
                return true;

            return VanillaBlockIds.Contains(FormatId(block.Id));
        }

        static string FormatId(MyDefinitionId id)
        {
            return NormalizeTypeId(id.TypeId.ToString()) + "/" + id.SubtypeName;
        }

        static string NormalizeTypeId(string typeId)
        {
            const string prefix = "MyObjectBuilder_";
            return typeId.StartsWith(prefix, StringComparison.Ordinal) ? typeId.Substring(prefix.Length) : typeId;
        }

        static string GetContextName(MyModContext context)
        {
            if(context == null)
                return "<unknown context>";

            if(context.IsBaseGame)
                return "<base game>";

            string name = context.ModName;
            string id = context.ModId;

            if(string.IsNullOrWhiteSpace(name))
                name = "<unnamed mod>";

            if(string.IsNullOrWhiteSpace(id))
                return name;

            return name + " [" + id + "]";
        }

        static void Log(string message)
        {
            MyLog.Default.WriteLine("[HD LCD Displays Modded Blocks] " + message);
        }

        sealed class ScreenAreaOriginal
        {
            public readonly ScreenArea Screen;
            public readonly int OriginalTextureResolution;
            public readonly int PatchedTextureResolution;

            public ScreenAreaOriginal(ScreenArea screen, int originalTextureResolution, int patchedTextureResolution)
            {
                Screen = screen;
                OriginalTextureResolution = originalTextureResolution;
                PatchedTextureResolution = patchedTextureResolution;
            }
        }

        sealed class TextPanelOriginal
        {
            public readonly MyTextPanelDefinition Definition;
            public readonly int OriginalTextureResolution;
            public readonly int PatchedTextureResolution;

            public TextPanelOriginal(MyTextPanelDefinition definition, int originalTextureResolution, int patchedTextureResolution)
            {
                Definition = definition;
                OriginalTextureResolution = originalTextureResolution;
                PatchedTextureResolution = patchedTextureResolution;
            }
        }

        sealed class ActiveScreenAreaPatch
        {
            public readonly ScreenArea Screen;
            public readonly TextureResolutionPatch Patch;

            public ActiveScreenAreaPatch(ScreenArea screen, TextureResolutionPatch patch)
            {
                Screen = screen;
                Patch = patch;
            }
        }

        sealed class ActiveTextPanelPatch
        {
            public readonly MyTextPanelDefinition Definition;
            public readonly TextureResolutionPatch Patch;

            public ActiveTextPanelPatch(MyTextPanelDefinition definition, TextureResolutionPatch patch)
            {
                Definition = definition;
                Patch = patch;
            }
        }

        sealed class TextureResolutionPatch
        {
            public readonly int OriginalTextureResolution;
            public readonly int PatchedTextureResolution;

            public TextureResolutionPatch(int originalTextureResolution, int patchedTextureResolution)
            {
                OriginalTextureResolution = originalTextureResolution;
                PatchedTextureResolution = patchedTextureResolution;
            }
        }
    }
}
