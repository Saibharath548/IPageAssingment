# Drone vs Enemy Combat Simulation (Prototype)

A functional 3D Unity 6 (`6000.0.59f2`, URP + `com.unity.ai.navigation`) combat prototype where a player-controlled quadcopter drone flies over a tactical arena, fires missiles, and engages patrolling enemy soldiers and destructible targets.

---

## Controls

| Action | Input |
|---|---|
| Move Forward / Backward | `W` / `S` |
| Strafe Left / Right | `A` / `D` |
| Ascend / Descend | `E` / `Q` |
| Yaw / Turn | `Left` / `Right` Arrow keys (or hold `Right Mouse Button` + move mouse) |
| Fire Missile | `Spacebar` |
| Restart Mission | `R` |

---

## Features Implemented

### 1. Player Drone (`DroneController`, `DroneWeapon`, `DroneCameraFollow`)
- Smooth 3D `Rigidbody` flight with `WASD + Q/E` vertical control, yaw rotation, arena boundary clamping, and visual banking/tilt.
- Animated spinning rotors, thruster particle trail, and speed-modulated hover motor audio (`DroneHover.wav`).
- Missile launcher firing on `Spacebar` with cooldown, launch particle burst, and launch SFX (`MissileLaunch.wav`).
- Smooth third-person follow camera (`DroneCameraFollow`) tracking behind and slightly above the drone.

### 2. Missile System (`Missile`)
- `Rigidbody`-driven missile (`ContinuousDynamic` collision detection) with thruster particle trail.
- Ignores owner colliders and trigger detection zones.
- Explodes on collision with enemies, targets, or obstacles, applying direct + splash radius damage, spawning `ExplosionVFX` particles, and playing `Explosion.wav`.

### 3. Enemy AI (`EnemyAI`)
- Stylized 3D soldier prefab (`EnemySoldier`) with `NavMeshAgent`, `CapsuleCollider`, `SphereCollider` detection zone, `Health`, and weapon pivot/muzzle.
- Patrols assigned waypoints using Unity's `NavMesh` (`NavMeshSurface` baked on the arena).
- Detects the player drone when it enters detection range and has line-of-sight (`Physics.Raycast`), stops patrolling, aims at the drone, and fires `EnemyBullet` projectiles with muzzle flash VFX and gunshot SFX (`EnemyShoot.wav`).
- Resumes patrolling if the drone leaves detection range or breaks line of sight.

### 4. Target Objects (`DestructibleTarget`)
- Static bullseye dummy targets tagged `"Target"` placed across the arena.
- Destroyable by drone missiles with explosion VFX/SFX and HUD counter updates.

### 5. HUD & Game Flow (`GameManager`, `Health`)
- Displays Drone Health bar, Enemies Remaining, Targets Remaining, and Controls legend.
- Displays Victory or Drone Destroyed status with `R` to restart.

---

## Project Structure

- `Assets/Scripts/Core/` — `GameManager.cs`, `Health.cs`, `AutoDestroyVfx.cs`
- `Assets/Scripts/Drone/` — `DroneController.cs`, `DroneWeapon.cs`, `DroneCameraFollow.cs`
- `Assets/Scripts/Weapons/` — `Missile.cs`, `EnemyBullet.cs`
- `Assets/Scripts/Enemy/` — `EnemyAI.cs`
- `Assets/Scripts/Targets/` — `DestructibleTarget.cs`
- `Assets/Editor/PrototypeSceneBuilder.cs` — Automated setup for tags, procedural `.wav` audio, URP materials, prefabs, `NavMesh`, HUD, and `SampleScene.unity`

---

## Known Bugs or Limitations

- **Placeholder Geometry & Audio**: All 3D models (drone, soldier, targets, arena) use Unity primitives with URP Lit materials, and sound effects are procedurally synthesized `.wav` clips.
- **No Missile Homing / Crosshair**: Missiles fly straight along the drone's forward/pitched launch vector without lock-on guidance.
- **Single-Level Prototype**: Includes one combat arena (`SampleScene.unity`) with 3 patrolling soldiers and 6 dummy targets; enemy soldiers do not respawn unless the scene is restarted with `R`.
- **Flat NavMesh Arena**: Enemies patrol on the flat ground plane around static cover obstacles and do not climb elevated platforms.

