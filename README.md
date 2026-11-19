# Redline: Fire & Rescue

2D tactical firefighting sim (Unity 2D / C#) for Windows.

## Unity version

- **Editor:** 2022.3.62f2 (LTS) — `7670c08855a9`
- **Template:** Hub **2D** (built-in renderer)

## Open / play (greybox movement — Hito 2 slice)

1. Unity Hub → **Open** → `C:\Users\jesus\Downloads\Redline Fire & Rescue`
2. Or run:
   ```
   "C:\Program Files\Unity\Hub\Editor\2022.3.62f2\Editor\Unity.exe" -projectPath "C:\Users\jesus\Downloads\Redline Fire & Rescue"
   ```
3. Open scene **`Assets/Scenes/GreyboxMovement.unity`** (also set as Play Mode start / build scene).
4. Press **Play**.

If the scene is missing, use menu **Redline → Setup Greybox Movement Scene**.

### Controls

| Action | Keys |
|--------|------|
| Walk | A/D or ←/→ |
| Jump | Space |
| Crouch / crawl | Left Ctrl or C |
| Climb (on ladder/pipe) | W/S or ↑/↓ |

Movement is intentionally heavy (lower jump, slower crouch).

### Scripts

- `Assets/Scripts/Player/FirefighterController.cs`
- `Assets/Scripts/Camera/CameraFollow2D.cs`
- `Assets/Scripts/Level/GreyboxLevelBuilder.cs`
- `Assets/Editor/GreyboxSceneSetup.cs`

Tag required: **Climbable** (already in TagManager).

## Notes

Hito 2 greybox movement slice only — no fire sim / hydrant yet.
