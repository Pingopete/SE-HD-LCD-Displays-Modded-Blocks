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

        readonly List<ScreenAreaOriginal> screenAreaOriginals = new List<ScreenAreaOriginal>();
        readonly List<TextPanelOriginal> textPanelOriginals = new List<TextPanelOriginal>();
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
            UnregisterChatCommands();
            screenAreaOriginals.Clear();
            textPanelOriginals.Clear();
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

        void RevertPatch()
        {
            if(!patchApplied)
                return;

            for(int i = 0; i < screenAreaOriginals.Count; i++)
            {
                ScreenAreaOriginal original = screenAreaOriginals[i];
                original.Screen.TextureResolution = original.TextureResolution;
            }

            for(int i = 0; i < textPanelOriginals.Count; i++)
            {
                TextPanelOriginal original = textPanelOriginals[i];
                original.Definition.TextureResolution = original.TextureResolution;
            }

            patchApplied = false;
            Log("Debug toggle restored " + screenAreaOriginals.Count + " screen areas and " + textPanelOriginals.Count + " top-level text panel resolutions.");
        }

        int PatchScreenAreas(MyFunctionalBlockDefinition block)
        {
            if(block.ScreenAreas == null || block.ScreenAreas.Count == 0)
                return 0;

            int changed = 0;
            for(int i = 0; i < block.ScreenAreas.Count; i++)
            {
                ScreenArea screen = block.ScreenAreas[i];
                int oldResolution = screen.TextureResolution;
                int newResolution = ScaleResolution(oldResolution, screen.ScreenWidth, screen.ScreenHeight);

                if(newResolution > oldResolution)
                {
                    StoreOriginal(screen);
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

            int oldResolution = textPanel.TextureResolution;
            int newResolution = ScaleResolution(oldResolution, textPanel.ScreenWidth, textPanel.ScreenHeight);
            if(newResolution <= oldResolution)
                return 0;

            StoreOriginal(textPanel);
            textPanel.TextureResolution = newResolution;
            return 1;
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

        void StoreOriginal(ScreenArea screen)
        {
            for(int i = 0; i < screenAreaOriginals.Count; i++)
            {
                if(ReferenceEquals(screenAreaOriginals[i].Screen, screen))
                    return;
            }

            screenAreaOriginals.Add(new ScreenAreaOriginal(screen, screen.TextureResolution));
        }

        void StoreOriginal(MyTextPanelDefinition definition)
        {
            for(int i = 0; i < textPanelOriginals.Count; i++)
            {
                if(ReferenceEquals(textPanelOriginals[i].Definition, definition))
                    return;
            }

            textPanelOriginals.Add(new TextPanelOriginal(definition, definition.TextureResolution));
        }

        void RegisterChatCommands()
        {
            if(MyAPIGateway.Utilities == null || MyAPIGateway.Utilities.IsDedicated)
                return;

            MyAPIGateway.Utilities.MessageEntered += OnMessageEntered;
        }

        void UnregisterChatCommands()
        {
            if(MyAPIGateway.Utilities == null || MyAPIGateway.Utilities.IsDedicated)
                return;

            MyAPIGateway.Utilities.MessageEntered -= OnMessageEntered;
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
                    RevertPatch();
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
                RevertPatch();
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
            public readonly int TextureResolution;

            public ScreenAreaOriginal(ScreenArea screen, int textureResolution)
            {
                Screen = screen;
                TextureResolution = textureResolution;
            }
        }

        sealed class TextPanelOriginal
        {
            public readonly MyTextPanelDefinition Definition;
            public readonly int TextureResolution;

            public TextPanelOriginal(MyTextPanelDefinition definition, int textureResolution)
            {
                Definition = definition;
                TextureResolution = textureResolution;
            }
        }
    }
}
