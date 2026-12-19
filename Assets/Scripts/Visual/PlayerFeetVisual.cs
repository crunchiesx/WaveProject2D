using System;
using UnityEngine;

[RequireComponent(typeof(Animator), typeof(SpriteRenderer))]
public class PlayerFeetVisual : MonoBehaviour
{
    private enum Gait { Idle, Forward, Backward, StrafeLeft, StrafeRight }

    private static readonly int GaitId = Animator.StringToHash("Gait");
    private static readonly int PhaseId = Animator.StringToHash("StepPhase");

    private const int Frames = 8;

    // Planted ankle displacement per sprite, in the 48 PPU Courier sheets.
    private const float WalkStep = 9f / 48f;
    private const float SideStep = 6f / 48f;

    private Player player;
    private Animator animator;
    private SpriteRenderer feet;

    private Vector2 previousPosition;
    private Vector3 hipOffset;
    private float frame;
    private float stoppedTime;

    private void Start()
    {
        player = GetComponentInParent<Player>();
        previousPosition = player.transform.position;
        animator = GetComponent<Animator>();
        feet = GetComponent<SpriteRenderer>();

        player.OnCurrentWeaponChange += AlignWithBody;
        player.GetPlayerDamageable().OnDeath += HideFeet;

        AlignWithBody(this, EventArgs.Empty);
    }

    private void AlignWithBody(object sender, EventArgs e)
    {
        Transform body = player.GetCurrentPlayerWeapon();
        SpriteRenderer upper = body.GetComponent<SpriteRenderer>();

        hipOffset = body.localPosition;
        transform.localPosition = hipOffset;
        transform.localScale = body.localScale;

        feet.sortingLayerID = upper.sortingLayerID;
        feet.sortingOrder = upper.sortingOrder - 1;
    }

    private void Update()
    {
        Vector2 position = player.transform.position;
        Vector2 displacement = position - previousPosition;
        previousPosition = position;

        if (Time.deltaTime == 0f) return;

        // Physics can stand still for several render frames between fixed ticks.
        Vector2 direction = player.MoveDirection.normalized;
        float distance = Mathf.Max(0f, Vector2.Dot(displacement, direction));
        stoppedTime = distance > 0.0001f ? 0f : stoppedTime + Time.deltaTime;

        if (!player.IsMoving || stoppedTime > 0.08f)
        {
            animator.SetInteger(GaitId, (int)Gait.Idle);
            transform.localPosition = hipOffset;
            transform.localRotation = Quaternion.identity;
            return;
        }

        UpdateStride(direction, distance);
    }

    private void UpdateStride(Vector2 direction, float distance)
    {
        Vector2 local = player.transform.InverseTransformDirection(direction);
        bool sideways = player.IsStrafing;
        Gait gait;
        Vector2 axis;

        if (sideways)
        {
            gait = local.x < 0 ? Gait.StrafeLeft : Gait.StrafeRight;
            axis = local.x < 0 ? Vector2.left : Vector2.right;
        }
        else
        {
            gait = player.IsMovingBackward ? Gait.Backward : Gait.Forward;
            axis = player.IsMovingBackward ? Vector2.down : Vector2.up;
        }

        // Rotate only the diagonal remainder so the torso stays aimed at the cursor.
        transform.localRotation = Quaternion.Euler(0, 0, Vector2.SignedAngle(axis, local));

        float spacing = sideways ? SideStep : WalkStep;
        frame = Mathf.Repeat(frame + distance / spacing, Frames);
        int nearest = Mathf.FloorToInt(frame + 0.5f);

        // Counter the player's travel between drawings to hold the supporting boot in place.
        transform.localPosition = hipOffset - (Vector3)local * ((frame - nearest) * spacing);

        animator.SetFloat(PhaseId, (nearest % Frames + 0.5f) / Frames);
        animator.SetInteger(GaitId, (int)gait);
    }

    private void HideFeet(object sender, EventArgs e)
    {
        gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (!player) return;

        player.OnCurrentWeaponChange -= AlignWithBody;
        player.GetPlayerDamageable().OnDeath -= HideFeet;
    }
}
