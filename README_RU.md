# Bhop Arena Mobile — Unity 6

Unity project folder for the mobile first-person bunny-hop prototype.

## Current source modules
- `BhopGameManager.cs`: procedural test course, run state, rewards, cases, inventory persistence.
- `BhopPlayerController.cs`: first-person CharacterController, ground/air acceleration, friction, auto-bhop, auto-walk and viewmodel.
- `BhopMobileHUD.cs`: mobile joystick, swipe look, jump, settings, case and knife controls.
- `BhopLanNetwork.cs`: direct-IP UDP host/client prototype with player transform relay.
- `BhopBootstrap.cs`: starts the generated game scene when the Main scene loads.

## Open and build
1. Install Unity Hub and Unity Editor 6000.0.x (Unity 6).
2. Include Android Build Support, Android SDK & NDK Tools, and OpenJDK.
3. In Unity Hub choose Add project from disk and select this folder.
4. Open `Assets/Scenes/Main.unity`.
5. Use File → Build Profiles → Android → Switch Platform, then Build.

## Controls
- Desktop: WASD, mouse look (click to lock cursor), Space.
- Android: left virtual joystick, swipe on the right side to look, JUMP on the right.
- HUD controls: auto-bhop, auto-walk, sensitivity, case, knife, restart.
- Network panel: enter host IP, then HOST on the host device or JOIN on clients. UDP port 4653 must be reachable.

## Limitations (not a finished commercial game)
This repository is source code only. It has not been compiled or run in Unity in this environment, and no APK is included. The 3D knife/hand meshes are placeholders. UDP direct-IP networking is an early prototype, not a public matchmaking service; it has no account system, server-authoritative movement/economy, anti-cheat, NAT traversal, or production reliability. Further Unity-side testing and asset work are required before release.
