# Courier player animations

## Inspect a running player

1. Open the gameplay scene and enter Play Mode. Select the active PlayerVisual object under Player. Reselect it after switching weapons because Player replaces the old object.
2. Open Window → Animation → Animator. Use the root Animator on PlayerVisual, leaving the FireWeapon child Animator for the muzzle flash.
3. Watch Base Layer while standing still, moving toward the cursor, walking away from it, and reloading. Switch to Reaction to watch Empty → Hit → Empty when damage lands.
4. For an isolated preview, open Window → Animation → Animation and select the clip. Leave Play Mode before changing assets.

## Change the state machine

Open Assets/Animations/Player/Player_Handgun.controller. This is the shared graph. The other three Player_*.overrideController assets replace the Handgun clips for Idle, Movement, Backward, Reload and Hit. All use Courier_Shared_Death. To change a clip for one weapon, select its override asset and replace the corresponding clip in the Inspector. Changes to the base graph affect every weapon.

Each PlayerVisual prefab in Assets/Prefabs/Weapons has an Animator on the same object as its SpriteRenderer. The sprite curves target the root of that object. Use that same arrangement for a new weapon.

| Parameter | Type | Source |
| --- | --- | --- |
| IsMoving | Bool | Player input magnitude exceeds 0.1 |
| IsMovingBackward | Bool | Moving and the dot product of movement and facing is below -0.1 |
| IsReloading | Bool | PlayerWeapon reload coroutine |
| Hit | Trigger | PlayerVisual detects a drop in health while alive |
| IsDead | Bool | Damageable death event |

## Base Layer

Idle is the default. Transitions have duration 0 and Has Exit Time off. All living transitions require IsDead false.

| From | To | Additional conditions |
| --- | --- | --- |
| Any State | Death | IsDead true, self transition off |
| Idle, Movement or Backward | Reload | IsReloading true |
| Movement, Backward or Reload | Idle | IsReloading false, IsMoving false |
| Idle, Backward or Reload | Movement | IsReloading false, IsMoving true, IsMovingBackward false |
| Idle, Movement or Reload | Backward | IsReloading false, IsMoving true, IsMovingBackward true |

Death has no outgoing transitions. Movement and backward speed use the same direction test as the animation. The backward movement speed remains half the normal speed.

## Reaction layer

Use Override blending, weight 1, with Empty as the default state. Leave Empty without a Motion and keep Write Defaults checked on Empty. Hit uses Write Defaults off.

- Any State → Hit requires the Hit trigger and IsDead false. Can Transition To Self is on for repeated damage.
- Hit → Empty has an immediate exit for IsDead true and a separate unconditional exit with Has Exit Time on and Exit Time 1.
- Use duration 0 on all three transitions. Base Layer continues advancing while Hit is visible, including during reload.
- Each hit sheet has eight 80 × 80 sprites in a 3/3/2 layout. The clips play once at 32 samples per second for 0.25 seconds. The colors and recoil are baked into the sprites. Healing skips Hit and lethal damage goes directly to Death.

## Adjust playback

All four Reload clips start at 8 samples per second with eight frames over one second. To change all weapons together, select Reload in the main Animator and change Speed. To retime a single weapon, open its Reload clip under Assets/Animations/Player/Courier, select the eight sprite keys in the Animation window and retime them together. Keep Loop Time off. The gameplay timer in weaponSettings.reloadTime still determines when Reload exits. A longer clip can be cut short and a shorter clip will hold its last frame. Match the clip duration to that timer when you want them synchronized.

## Play Mode checklist

- Switch through all four weapons and verify idle, forward and backward movement.
- Take damage midway through reload. The hit should clear to the current reload frame or to movement if the reload finished.
- Heal without flashing. Take two successive hits and verify the second restarts Hit.
- Take lethal damage during Hit. Verify the shared death pose appears and check how the game-over UI overlaps it.
