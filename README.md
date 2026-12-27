# Wasteland Co-op — Unity Android prototype

A Unity 6 URP starter for a post-apocalyptic co-op survival game. The current vertical slice creates a procedural ruined-city map, a survivor controller, first/third-person camera switching, AI pursuers, collectible supply crates, and a basic Netcode for GameObjects host/client session flow.

## Engine
- Unity 6 (6000.0.35f1)
- Universal Render Pipeline
- Netcode for GameObjects 2.7.0 + Unity Transport 2.5.0

## Current prototype features
- Runtime-generated ruined city, road, concrete blocks, trees, safehouse, fog and directional lighting.
- Mobile-friendly on-screen movement and attack controls; keyboard/mouse fallback for editor testing.
- First-person / third-person camera toggle.
- Server-controlled AI enemies and supply crate spawning.
- Host/client session menu using Unity Transport on port 7777.

## Important networking limitation
This first pass uses direct Unity Transport host/client addressing. It is suitable as a LAN prototype; it is **not** yet a public internet matchmaking service. Internet co-op needs Relay/Lobby configuration, connection recovery, and device testing. Do not expose port 7777 publicly without appropriate network/security configuration.

## Open and run
1. Open this folder in Unity Hub using Unity 6.0.35f1 or a compatible Unity 6 release.
2. Allow Package Manager to resolve the packages.
3. Open any empty scene and press Play. The runtime bootstrap creates the world and menu automatically.
4. On one device choose **HOST GAME**. On another device on the same network, enter the host's local IPv4 address and choose **JOIN GAME**.
5. For Android, install Android Build Support (SDK, NDK and OpenJDK) through Unity Hub, switch platform to Android, then build an APK.

## Current limitations / honest status
This is a code-first playable prototype foundation, not a finished commercial-quality game. It currently uses procedural placeholder geometry rather than scanned character/environment assets, has basic enemy behavior, and has not been compiled or tested on a physical Android device in this environment. The Android APK and internet Relay matchmaking are not included yet. The next production pass should replace placeholders with optimized character/environment assets, add animation controllers, inventory/crafting, sound, save data, and Relay/Lobby networking.

## Performance direction
Target scalable URP settings, baked lighting for static structures, GPU instancing for foliage, pooled enemies/loot, LODs and reduced shadow distance on mid-range Android devices.
