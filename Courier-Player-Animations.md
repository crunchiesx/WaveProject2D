# Courier player animations

The Player in Assets/Prefabs/Player/PlayerGroup.prefab has a persistent FeetVisual child and a replaceable PlayerVisual weapon child. Each has its own Animator and SpriteRenderer. The FireWeapon child remains responsible for the muzzle flash.

## Feet

Open Assets/Animations/Player/Player_Feet.controller. PlayerFeetVisual reads Player.MoveDirection in local space and sets the Gait integer. Each state loops and has a zero-duration transition from Any State with self transitions disabled.

| Gait | Clip |
|---|---|
| 0 | Idle |
| 1 | Forward |
| 2 | Backward |
| 3 | StrafeLeft |
| 4 | StrafeRight |

The closest cardinal direction selects the clip. The FeetVisual transform rotates through the remaining diagonal angle. The StepPhase float samples all four movement clips from distance traveled. The support foot moves 9 pixels per drawing for forward and backward steps and 6 pixels for side steps at 48 pixels per unit. The feet offset compensates for motion between drawings. Slowing down automatically slows the cycle. Keep these distances in sync with the sprite sheets if you change the stride. Switching weapons updates the feet offset, scale and sorting order without replacing the feet. Death hides FeetVisual because the death clip includes legs.

## Upper body

Open Assets/Animations/Player/Player_Handgun.controller to edit the shared graph. The SMG, Rifle and DoubleBarrel override controllers replace Idle, Recoil, Reload and Hit. All four share Courier_Shared_Death. The earlier Movement and Backward sheets are retained as references and are unused by these controllers.

| Parameter | Type | Purpose |
|---|---|---|
| Shoot | Trigger | PlayerWeapon.OnWeaponShoot starts or restarts Recoil |
| IsReloading | Bool | Tracks the gameplay reload coroutine |
| ReloadProgress | Float | Drives normalized Reload motion time from 0 to 1 |
| Hit | Trigger | Health dropped and the player is alive |
| IsDead | Bool | Enters Death and clears the visible hit reaction |

Recoil plays once and exits to Idle or Reload. A final shot can start auto-reload at once. The animation finishes recoil and joins the reload in progress. Each recoil sheet has eight frames. The Handgun takes 0.2 seconds, SMG 0.125 seconds, Rifle 0.25 seconds and DoubleBarrel about 0.33 seconds. Adjust the corresponding Recoil clip to change the recovery timing. Gameplay fire rates are independent.

The four Reload clips remain eight frames at 8 FPS. Change weaponSettings.reloadTime for gameplay duration. To change the poses or relative timing, edit the sprite keys within the clip. The Animator samples it according to ReloadProgress.

## Hit reactions

The Reaction layer uses Override blending and weight 1. Empty is its default state with Write Defaults on. Any State enters Hit on the Hit trigger when IsDead is false. Hit can restart on another impact. It returns to Empty at exit time 1 or immediately on death. The base animation and feet keep advancing during a hit.

## Play Mode checks

1. Enter the gameplay scene. Open Window → Animation → Animator and select FeetVisual. Move around the cursor, then walk backwards and watch the gait and speed.
2. Select the equipped PlayerVisual. Fire while strafing and watch Recoil on the Base Layer. Repeat for each weapon, reselecting the new object after switching.
3. Empty a magazine with auto-reload enabled. Check that the last shot plays and Reload follows the progress bar.
4. Take damage while moving or reloading. Check that Hit clears and the feet continue stepping. On death, only the full-body death sprite should remain.
