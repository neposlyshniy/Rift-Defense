# AGENTS.md

<!-- KitWright Unity managed project skills -->
<!-- KitWright Unity project skill versions: unity-mcp-workflow@1.0.1 -->

# KitWright MCP for Unity Project Guidance

This section is managed by KitWright MCP for Unity. Everything between the begin and end markers is regenerated on each sync; edit outside this block.

## Installed project skills

- `unity-mcp-workflow` v1.0.1 - Efficient workflow for using Unity MCP to edit, import, compile, inspect, and test Unity projects.

## Codex workflow rules

- Prefer project-local KitWright skills under `.codex/skills/`.
- Use `execute_code` as the primary Unity automation tool. For new snippets, include `using KitWright.Editor.Tools.Scripting;`, implement `IKitWrightCommand`, and use `ctx.RegisterObjectCreation` / `RegisterObjectModification` / `DestroyObject` so changes participate in Undo automatically.
- Confirm the Unity project root, active scene, and real object/prefab/asset path before edits. Treat user-provided object names as hints, not paths.
- Inspect Unity objects through MCP before changing user-named scene or prefab targets. Carry the returned `instanceId` into follow-up calls (`find_method=by_id`) instead of re-resolving by name.
- Tool returns are structured JSON (`{success, message, data}` / `{success: false, code, error, data}`). Branch on `code`, not free-form text.
- Set component fields with `set_component_properties` — it picks up `[SerializeField] private` fields and accepts Object references as `{"fileID": <instanceId>}` or `{"assetPath": "Assets/..."}`.
- Read editor state through dedicated tools (`get_selection`, `get_prefab_stage`, `get_tags`, `get_layers`, `get_build_settings`); use `execute_menu_item` before falling back to ad-hoc `execute_code`.
- Never edit `.unity`, `.prefab`, or `.asset` files with shell text tools or patches; use Unity MCP / Editor APIs for scenes, prefabs, and ScriptableObject assets.
- Save only the scene or prefab assets intentionally modified, then read back exact values.
- With default `core` exposure, use the focused workflow tools. With default `full` exposure, prefer specific MCP tools for simple editor operations.
- `execute_code` refreshes the asset database and waits for compilation before running. For other tools that depend on freshly compiled code, still call `request_recompile` after external script edits.
- In `execute_code`, null-guard every lookup and return explicit missing path/object/component messages; do not run self-healing fallback loops.
- For Unity object references, do not use `??=` for lazy rebinding; use explicit `if (field == null) field = Resolve();`.
- After code or resource edits, exit Play Mode if needed and call `request_recompile` first; it returns the compile errors unless it reports that Unity started importing or recompiling. Only then call `wait_for_compilation(force_refresh=false)`, which returns them too. Do not follow either with `get_compilation_errors`, and never use `force_refresh=false` without a `request_recompile` before it: on its own it reads the state from before the edits.
- Editing several `.cs` files: write them with your own file tools, then call `request_recompile` once. `create_script`, `edit_script`, `patch_script`, `edit_script_members` and `write_file` each refresh the asset database.
- Group independent reads into one `batch_execute` call instead of one round-trip each.
- `request_recompile` is rejected while Unity is in Play Mode. Call `exit_play_mode` first, then retry.
- `enter_play_mode` and a recompile reload the domain. In broker mode (the default) requests are held across the reload, so make the next call directly, with no poll loop. If the connection is refused instead (direct mode), poll the JSON-RPC `ping` method over HTTP (with native tools only, `get_reload_recovery_status`) until it answers. Never probe with `tools/list`: it returns the whole tool catalog.
- If recompilation triggers a domain reload or interrupts a request, treat the result as unknown until `get_reload_recovery_status`, compilation checks, and MCP readback confirm it.
- Avoid changing `Library/`, `Temp/`, `Logs/`, or `obj/`.

## Project

- Project root: the folder that contains `Assets/` and `ProjectSettings/`.
- Product name: `Rift Defense`

## Notes

- Re-run `KitWright > Project Skills` after changing selected skills or platforms.
<!-- /KitWright Unity managed project skills -->

## Frame rate policy

- Target 60 FPS on Android, including after application resume. Keep VSync disabled and ARSession.matchFrameRateRequested false so the AR provider does not override the render target.
- Do not introduce automatic FPS caps based on smartphone model. Consider modern smartphones as well as Pocophone F1; development is not limited to Pocophone F1 performance.

## Playable game (0.4.0)

- Preserve the existing AR diagnostics and full-footprint boundary checks. Gameplay is under `Assets/RiftDefense/Game/Runtime`; balance and asset references are in `Game/Config/RiftBalance.asset` and `RiftCatalog.asset`.
- AR roots deliberately start inactive in SampleScene. The menu starts the session; do not auto-enable them while "repairing" references. The build validator includes intentionally inactive AR components.
- Enable EnhancedTouchSupport before subscribing to Enhanced Touch callbacks, and balance each owned Enable/Disable pair. Construction remains alive while the AR placement root is disabled in menus.
- Use boundary-local XZ vertices for geometry; ARPlane.center in the installed API is a world-space Vector3. Anchors are never directly moved to rotate or scale a placed child.
- Layer 29 is reserved for the menu model; layer 30 belongs to XR Simulation. Keep the menu camera isolated from the simulated environment.
- Third-party provenance is in ASSETS.md. The GLB reader is editor-only; do not add a runtime GLB package for already converted models.
- The build output stays `Builds/Android/RiftDefense-AR-Test.apk`; generated builds remain ignored by Git. Do not push to GitHub without explicit user permission.


## iOS adaptation

- Preserve both Android ARCore and iOS ARKit loaders. iOS uses Metal/ARM64/IL2CPP Release; no LiDAR requirement.
- Native plane validity must not depend on rendering caches. Limited planes may be displayed, but placement still requires Tracking and complete footprint checks.
- Keep 60 FPS target and VSync disabled on both platforms. Do not select camera configurations to force 60 camera FPS.
- iOS exports to Builds/iOS/Xcode; the final native artifact must be Builds/iOS/RiftDefense.ipa. A source ZIP is never an IPA.
- Cloud workflow commits/uploads/runs require explicit user authorization and verified free quota/no paid overage. Never create repositories, push, or use Apple credentials without authorization.
- ARProviderDiagnostics is read-only provider telemetry. Its ARKit worldMappingStatus is available only from a real ARKit subsystem; do not simulate device measurements.


## Rift Defense 0.5.0

- Start directly in bounded placement; no mandatory scan stage. Pause/settings block placement interaction while AR tracking continues.
- Keep selection presentation on the core preview supporting plane; native polygon/tracking checks remain independent of visibility.
- Camera permission uses AVFoundation status on iOS plus fresh-frame evidence; pending prompt is not a denial. Never restore the WebCam check for ARKit.
- Portal frame is captured from the initial camera at core confirmation, never follows later camera motion. Distance thresholds live in RiftBalance.
- Custom UI Graphics require CanvasRenderer. Recheck all panels and both safe landscape layouts after UI changes.
- Music is downloaded/licensed, not synthesized. Preserve Master/Music/Effects routing, phase loudness matching, 12-voice budget and -9 dB master headroom.
- Cloud export assets have unique names; do not delete the previous working input/IPA. Verify free quota and hard zero paid Actions budget before every dispatch; workflow free_quota_confirmed is not a replacement for that check.

## Rift Defense 0.5.1 visual regression rules

- Health bar Transform scales are physical dimensions: original width * 0.72, height 0.014 * 0.55, depth 0.002. Never replace them with dimensionless reduction factors (0.72,0.55,1).
- Keep health bars inactive in prefabs and Awake, including the uninitialized core placement preview. Enable them only through existing damage/selection presentation.
- Body damage flash excludes health bar renderers. Clear MaterialPropertyBlocks and transient timers on disable/reinitialization; preserve child model geometry and AR Anchor transforms.
- Settings must not display a target-FPS label. Keep the 60 FPS policy and measured FPS in technical diagnostics.
- Keep the previous backup explicitly requested by the owner; for 0.5.2 this is Builds/iOS/RiftDefense-0.5.1-Backup.ipa. Remove the older 0.5.0 IPA only after verified 0.5.2 replacement. Current build is Builds/iOS/RiftDefense.ipa. Older IPA deletion is allowed only after verified replacement and the owner's explicit instruction; never delete Git history or source.

## Clean iOS install folder

- Builds/iOS is the user-facing install folder. After a successful build, leave only RiftDefense.ipa (current) and the explicitly requested previous-version backup IPA there.
- Move ZIP inputs/artifacts, Xcode exports, logs and JSON metadata to the sibling Builds/iOS-Service/<version> directory after verification; update report links. Preserve all sources and Git history.
- Build tools still use Builds/iOS as a temporary staging location. For each new version, regenerate export and archive metadata first, then tidy after receiving the verified IPA. Archived metadata may contain historical paths and must not be blindly reused.

## Rift Defense 0.5.2

- Difficulty profiles multiply immutable 0.5.1 enemy/reward baselines; preserve prices, start energy, refunds, waves and boss logic. Default Normal, saved selection, current session difficulty fixed at confirmation.
- Magazine 20; reload 1.2 seconds. Preserve weapon damage/rate/assets. Reload pose uses normalized progress; existing clip tempo is 1.6/reloadSeconds.
- Portal layouts sample bounded angle/radius/height in the original confirmed arena frame. Enforce conservative geometry separation and core/camera/turret clearance, including later construction. Do not teleport open anchors; await old portal closure before a new wave layout.

