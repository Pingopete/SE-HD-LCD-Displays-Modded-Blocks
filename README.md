# HD LCD Displays Modded Blocks

Optional scripted companion mod for HD LCD Displays.

This mod does not define or replace any blocks. On session load, it scans loaded non-vanilla functional block definitions with existing LCD screen areas and doubles their render texture resolution up to a conservative cap.

Use this together with the vanilla-only HD LCD Displays SBC mod when you want both vanilla and third-party LCD blocks patched. Use only the vanilla HD LCD Displays mod on servers that avoid scripted mods.

Current behavior:

- Skips base-game definitions.
- Skips known vanilla LCD-capable block IDs, even if another local mod has replaced them.
- Patches only existing `TextureResolution` values.
- Does not add, remove, or rename screen areas.
- Does not touch models, mount points, components, build stages, or block categories.
- Caps the final long texture axis at `2048` while preserving the existing screen aspect ratio.

Runtime safety:

- Restores patched definition values during `UnloadData()`.
- Tracks patched definitions in runtime-only static lists to avoid double-applying if the same game process creates another session component while previous runtime definition changes are still visible.
- Does not write entity storage, world storage, save data, or source SBC files.

Debug chat commands:

- `/hdlcdmodded status`
- `/hdlcdmodded toggle`
- `/hdlcdmodded on`
- `/hdlcdmodded off`

The debug toggle restores or reapplies definition values. Already-created LCD render textures may need a world reload or block rebuild to fully refresh.
