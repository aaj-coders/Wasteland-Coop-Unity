# WASTELAND — Android survival build

This repository contains the original Unity prototype and a Godot 4.4.1 Android build path under `GodotGame/`.

## Current playable slice
- Third-person survivor movement with touch controls and keyboard fallback.
- Explore an abandoned valley with licensed CC0 environment models.
- Collect food, water and medical supplies from crates.
- Manage health, hunger, thirst and sprint stamina.
- Avoid roaming infected and reach the extraction beacon after collecting five supplies.
- Solo mode and direct-IP LAN host/join prototype (same Wi-Fi network).

## Android APK
GitHub Actions workflow: **Build WASTELAND Android APK**. Run it manually from Actions or push changes under `GodotGame/` or the licensed model folder. The workflow stages the existing CC0 GLB models, imports the Godot project, runs a headless smoke test, exports an ARM64 debug APK and uploads it as an artifact.

## Honest multiplayer scope
The included multiplayer is direct-IP LAN networking, not public matchmaking. It needs two devices on the same Wi-Fi network and the host's local IP address. Public internet matchmaking needs a relay/lobby service and additional testing.

## Assets
The GLB models are from Kenney's Tiny Game Engine asset collection and are licensed CC0 1.0 Universal. See `GodotGame/models/ASSET_LICENSE.txt` in the CI-staged project or the original license file under `Assets/StreamingAssets/WastelandModels/`.

## Build status
An APK is considered ready only after the GitHub Actions Android export succeeds and the APK artifact is present. A successful export is not a substitute for physical-device playtesting.
