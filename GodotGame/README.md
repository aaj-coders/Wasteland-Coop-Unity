# WASTELAND Godot Android build

This project uses Godot 4.4.1 with the GL Compatibility renderer for Android.

## Rendering and mobile performance
- The world is streamed in 56 m chunks around the local player (a 3 x 3 active chunk window).
- Chunks outside the active window are released; imported environment scenes are cached instead of repeatedly loaded.
- Godot camera-frustum culling handles off-screen mesh visibility. The player camera has a 95 m far plane and world meshes have a 100 m visibility limit.
- Directional shadow distance is limited to 38 m, and ground PBR maps are 1K JPG.

## Character
- The capsule-and-sphere placeholder is replaced by a rigged humanoid GLB.
- Included movement clips: idle, walk, jog, sprint and jump.
- A proportioned procedural fallback is retained if the imported model is unavailable.

## Controls
- Touch: left-side movement controls; drag on the right side to look.
- HUD: sprint, jump, search and camera view.
- Desktop: WASD, Shift, Space and E; right mouse drag to look.

## Current limitations
- Multiplayer remains LAN-only; internet matchmaking/Relay is not implemented.
- Android CI export and headless smoke checks do not replace testing on a physical phone. Performance and visuals still need device validation.

## Asset licenses
- `models/CHARACTER_ASSET_LICENSE.txt`: CC0 character asset.
- `textures/ASSET_LICENSE.txt`: CC0 Ground 012 PBR maps.
- `models/ASSET_LICENSE.txt`: existing environment-model license notice.
