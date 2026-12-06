using UnityEngine;

/// <summary>
/// Heavy firefighter 2D movement: walk, short jump, crouch/crawl, ladder climb.
/// Uses legacy Input Manager for the greybox prototype.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(CapsuleCollider2D))]
public class FirefighterController : MonoBehaviour
{
    [Header("Move")]
    [SerializeField] float walkSpeed = 4.2f;
    [SerializeField] float crouchSpeed = 2.0f;
    [SerializeField] float climbSpeed = 3.2f;

    [Header("Jump — short / weighted, not floaty")]
    [SerializeField] float jumpForce = 7.0f;
    [SerializeField] float fallGravityMultiplier = 2.4f;
    [SerializeField] float lowJumpGravityMultiplier = 2.0f;
    [SerializeField] float baseGravityScale = 3.2f;

    [Header("Ground / crouch")]
    [SerializeField] Transform groundCheck;
    [SerializeField] float groundCheckRadius = 0.12f;
    [SerializeField] LayerMask groundMask = ~0;
    [SerializeField] float standingWidth = 0.7f;
    [SerializeField] float standingHeight = 1.6f;
    [SerializeField] float crouchHeight = 0.85f;
    [SerializeField] float colliderOffsetYStanding = 0f;
    [SerializeField] float colliderOffsetYCrouch = -0.35f;

    [Header("Visual (optional)")]
    [SerializeField] Transform visual;
    [SerializeField] Vector3 standVisualScale = new Vector3(0.7f, 1.6f, 1f);
    [SerializeField] Vector3 crouchVisualScale = new Vector3(0.9f, 0.85f, 1f);

    Rigidbody2D rb;
    CapsuleCollider2D capsule;
    SpriteRenderer spriteRenderer;

    bool grounded;
    bool crouching;
    bool climbing;
    int climbOverlapCount;
    float facing = 1f;

    // One-way mezzanine / stair treads block from above; ignore while climbing so S↓ works.
    Collider2D[] oneWayColliders;
    bool passingThroughOneWays;
    StairRunClimb activeStair;

    // Optional demo / capture override (bypasses hardware Input)
    bool useDemoInput;
    float demoMoveX;
    float demoMoveY;
    bool demoJumpPressed;
    bool demoCrouchHeld;
    bool demoJumpConsumed;

    public bool IsGrounded => grounded;
    public bool IsCrouching => crouching;
    public bool IsClimbing => climbing;
    public float Facing => facing;
    public Rigidbody2D Body => rb;

    /// <summary>When true, movement Update still runs but combat systems own demo input elsewhere.</summary>
    public bool MovementLocked { get; set; }

    /// <summary>Level 1 uses Space to spray — disable jump so keys do not conflict.</summary>
    public bool JumpEnabled { get; set; } = true;

    public void SetVisual(Transform visualTransform)
    {
        visual = visualTransform;
        if (visual != null && !crouching)
            visual.localScale = standVisualScale;
    }

    /// <summary>Match CapsuleCollider2D to the visible pixel body (Level 1).</summary>
    public void ConfigureBodyCollider(float width, float height, float offsetY = 0f)
    {
        standingWidth = Mathf.Max(0.2f, width);
        standingHeight = Mathf.Max(0.4f, height);
        colliderOffsetYStanding = offsetY;
        colliderOffsetYCrouch = offsetY - (standingHeight - crouchHeight) * 0.45f;
        if (capsule == null) capsule = GetComponent<CapsuleCollider2D>();
        ApplyColliderSize(standingHeight, colliderOffsetYStanding);
    }

    /// <summary>Enable scripted input for Play Mode capture / demos.</summary>
    public void SetDemoInput(float moveX, float moveY, bool jumpPressed, bool crouchHeld)
    {
        useDemoInput = true;
        demoMoveX = moveX;
        demoMoveY = moveY;
        if (jumpPressed && !demoJumpConsumed)
        {
            demoJumpPressed = true;
            demoJumpConsumed = true;
        }
        if (!jumpPressed)
            demoJumpConsumed = false;
        demoCrouchHeld = crouchHeld;
    }

    public void ClearDemoInput()
    {
        useDemoInput = false;
        demoMoveX = 0f;
        demoMoveY = 0f;
        demoJumpPressed = false;
        demoCrouchHeld = false;
        demoJumpConsumed = false;
    }

    /// <summary>WASD / arrows only — same bindings as Input Manager Horizontal/Vertical keys.</summary>
    static float KeyboardAxisX()
    {
        float x = 0f;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) x -= 1f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) x += 1f;
        return Mathf.Clamp(x, -1f, 1f);
    }

    static float KeyboardAxisY()
    {
        float y = 0f;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) y -= 1f;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) y += 1f;
        return Mathf.Clamp(y, -1f, 1f);
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        capsule = GetComponent<CapsuleCollider2D>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.gravityScale = baseGravityScale;

        if (groundCheck == null)
        {
            var go = new GameObject("GroundCheck");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, -standingHeight * 0.5f, 0f);
            groundCheck = go.transform;
        }

        ApplyColliderSize(standingHeight, colliderOffsetYStanding);
        if (visual != null)
            visual.localScale = standVisualScale;
    }

    void Update()
    {
        if (MovementLocked)
        {
            if (!climbing)
                rb.velocity = new Vector2(0f, rb.velocity.y);
            return;
        }

        float moveX;
        float moveY;
        bool jumpPressed;
        bool crouchHeld;
        bool jumpHeld;

        if (useDemoInput)
        {
            moveX = demoMoveX;
            moveY = demoMoveY;
            jumpPressed = JumpEnabled && demoJumpPressed;
            crouchHeld = demoCrouchHeld;
            jumpHeld = JumpEnabled && demoJumpPressed; // demo jumps are short presses
            demoJumpPressed = false;
        }
        else
        {
            // Keyboard WASD/arrows only. Pad MoveX = digital D-pad buttons (axes never applied).
            float keyX = KeyboardAxisX();
            float keyY = KeyboardAxisY();
            float padX = RedlineGamepad.MoveX();
            float padY = RedlineGamepad.MoveY();
            moveX = Mathf.Clamp(keyX + padX, -1f, 1f);
            moveY = Mathf.Clamp(keyY + padY, -1f, 1f);
            if (moveX < -0.01f && Time.frameCount % 60 == 0)
            {
                Debug.Log("[Firefighter] left moveX=" + moveX.ToString("0.00") +
                          " keyX=" + keyX.ToString("0.00") +
                          " padX=" + padX.ToString("0.00") +
                          " padSrc=" + RedlineGamepad.LastMoveSourceX);
            }
            jumpPressed = JumpEnabled && (Input.GetButtonDown("Jump") || Input.GetKeyDown(KeyCode.Space));
            jumpHeld = JumpEnabled && (Input.GetKey(KeyCode.Space) || Input.GetButton("Jump"));
            crouchHeld = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl) ||
                         Input.GetKey(KeyCode.C);
        }

        // Ignore Climbable / triggers for ground checks
        grounded = false;
        var hits = Physics2D.OverlapCircleAll(groundCheck.position, groundCheckRadius, groundMask);
        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i].isTrigger) continue;
            if (hits[i].transform == transform || hits[i].transform.IsChildOf(transform)) continue;
            grounded = true;
            break;
        }

        // Prefer live overlap over Enter/Exit counters (avoids desync / missed grabs).
        bool canClimb = IsTouchingClimbable() || climbOverlapCount > 0;
        bool wantVertical = Mathf.Abs(moveY) > 0.1f;
        var stair = FindOverlappingStairRun();
        float feetY = GetFeetY();

        // Climb latch bug: old logic kept climbing=true for the whole Climbable volume
        // (volumes extend onto deck + ground), and StairRunClimb then clamped X forever.
        // Finished ascent/descent must seat + restore one-ways even if W/S still held.
        if (climbing)
        {
            bool atLanding = stair != null
                ? stair.IsNearLanding(feetY)
                : grounded;
            bool walkOff = stair != null && stair.WantsToLeaveRun(transform.position.x, moveX, feetY);
            // On deck without S → walk (W must not keep pass-through / mid-air climb).
            bool finishedUp = stair != null && stair.IsAtTopLanding(feetY) && moveY >= -0.1f;
            // On ground without W → walk.
            bool finishedDown = stair != null && stair.IsAtBottomLanding(feetY) && moveY <= 0.1f;
            if (!canClimb || walkOff || finishedUp || finishedDown ||
                (!wantVertical && (atLanding || grounded)))
                StopClimbing(forceRestoreCollisions: true);
        }
        else if (canClimb && wantVertical)
        {
            // Deck: only S starts climb. Ground: only W. Blocks W re-grab after seating.
            if (stair == null || stair.AllowsClimbStart(feetY, moveY))
                climbing = true;
        }

        if (climbing)
        {
            crouching = false;
            ApplyColliderSize(standingHeight, colliderOffsetYStanding);
            if (visual != null)
                visual.localScale = standVisualScale;

            // Disable tread solids + ignore one-way MidFloor while climbing (S↓ / no snag).
            if (stair != null && activeStair != stair)
            {
                if (activeStair != null) activeStair.SetSolidsEnabled(true);
                activeStair = stair;
                activeStair.SetSolidsEnabled(false);
            }
            else if (stair != null && activeStair == null)
            {
                activeStair = stair;
                activeStair.SetSolidsEnabled(false);
            }

            SetOneWayPassThrough(true);

            rb.gravityScale = 0f;

            if (stair != null)
            {
                // X along the run; Y snaps to brown tread tops (W up / S down).
                Vector2 next = stair.StepAlong(
                    transform.position.x, transform.position.y, moveY, moveX, climbSpeed * Time.deltaTime);
                rb.velocity = Vector2.zero;
                // Write transform so Continuous RB + one-way ignores don't leave feet floating.
                transform.position = new Vector3(next.x, next.y, transform.position.z);
                rb.position = next;

                // Same-frame seat when ascent hits the deck (or descent hits ground) without reverse input.
                if (stair.IsAtTopLanding(next.y) && moveY >= -0.1f)
                    StopClimbing(forceRestoreCollisions: true);
                else if (stair.IsAtBottomLanding(next.y) && moveY <= 0.1f)
                    StopClimbing(forceRestoreCollisions: true);
            }
            else
            {
                // Plain Climbable (ladders / shafts): free vertical climb.
                rb.velocity = new Vector2(moveX * climbSpeed, moveY * climbSpeed);
            }

            if (climbing && jumpPressed)
            {
                StopClimbing(forceRestoreCollisions: true);
                rb.velocity = new Vector2(moveX * walkSpeed, jumpForce * 0.65f);
            }
        }

        if (!climbing)
        {
            if (activeStair != null)
            {
                activeStair.SetSolidsEnabled(true);
                activeStair = null;
            }

            SetOneWayPassThrough(false);
            rb.gravityScale = baseGravityScale;

            bool wantCrouch = crouchHeld && (grounded || crouching);
            if (wantCrouch != crouching)
            {
                if (wantCrouch || CanStandUp())
                {
                    crouching = wantCrouch;
                    ApplyColliderSize(
                        crouching ? crouchHeight : standingHeight,
                        crouching ? colliderOffsetYCrouch : colliderOffsetYStanding);
                    if (visual != null)
                        visual.localScale = crouching ? crouchVisualScale : standVisualScale;
                }
            }

            float speed = crouching ? crouchSpeed : walkSpeed;
            rb.velocity = new Vector2(moveX * speed, rb.velocity.y);

            if (jumpPressed && grounded && !crouching)
                rb.velocity = new Vector2(rb.velocity.x, jumpForce);

            // Weighted fall / cut jump short when releasing Space
            if (rb.velocity.y < 0f)
                rb.gravityScale = baseGravityScale * fallGravityMultiplier;
            else if (rb.velocity.y > 0f && !jumpHeld)
                rb.gravityScale = baseGravityScale * lowJumpGravityMultiplier;
            else
                rb.gravityScale = baseGravityScale;
        }

        if (Mathf.Abs(moveX) > 0.01f)
        {
            facing = Mathf.Sign(moveX);
            if (spriteRenderer != null)
                spriteRenderer.flipX = facing < 0f;
        }
    }

    bool CanStandUp()
    {
        float heightDiff = standingHeight - crouchHeight;
        Vector2 origin = (Vector2)transform.position + Vector2.up * (capsule.offset.y + crouchHeight * 0.5f);
        float checkHeight = heightDiff + 0.05f;
        RaycastHit2D hit = Physics2D.BoxCast(
            origin,
            new Vector2(capsule.size.x * 0.9f, 0.05f),
            0f,
            Vector2.up,
            checkHeight,
            groundMask);
        return hit.collider == null || hit.collider.isTrigger;
    }

    void ApplyColliderSize(float height, float offsetY)
    {
        capsule.direction = CapsuleDirection2D.Vertical;
        float width = crouching ? standingWidth * 1.15f : standingWidth;
        capsule.size = new Vector2(width, height);
        capsule.offset = new Vector2(0f, offsetY);
        if (groundCheck != null)
            groundCheck.localPosition = new Vector3(0f, offsetY - height * 0.5f, 0f);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Climbable"))
            climbOverlapCount++;
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Climbable"))
            climbOverlapCount = Mathf.Max(0, climbOverlapCount - 1);
    }

    /// <summary>Live Climbable query — more reliable than Enter/Exit alone for stairs.</summary>
    bool IsTouchingClimbable()
    {
        if (capsule == null) return false;
        Vector2 point = (Vector2)transform.position + capsule.offset;
        var hits = Physics2D.OverlapCapsuleAll(
            point,
            capsule.size * 1.05f,
            capsule.direction,
            0f);
        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i] == null || hits[i].transform == transform) continue;
            if (hits[i].CompareTag("Climbable"))
                return true;
        }
        return false;
    }

    StairRunClimb FindOverlappingStairRun()
    {
        if (capsule == null) return null;
        Vector2 point = (Vector2)transform.position + capsule.offset;
        var hits = Physics2D.OverlapCapsuleAll(
            point,
            capsule.size * 1.15f,
            capsule.direction,
            0f);
        StairRunClimb best = null;
        float bestDist = float.MaxValue;
        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i] == null) continue;
            var stair = hits[i].GetComponent<StairRunClimb>();
            if (stair == null) stair = hits[i].GetComponentInParent<StairRunClimb>();
            if (stair == null) continue;
            float d = Mathf.Abs(hits[i].bounds.center.x - transform.position.x);
            if (d < bestDist)
            {
                bestDist = d;
                best = stair;
            }
        }

        // Fallback: standing on deck / between treads but still overlapping Climbable tip.
        if (best == null)
        {
            var all = FindObjectsOfType<StairRunClimb>();
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] == null) continue;
                if (transform.position.x < all[i].MinX - 0.35f || transform.position.x > all[i].MaxX + 0.35f)
                    continue;
                if (transform.position.y < all[i].MinFeetY - 0.35f || transform.position.y > all[i].MaxFeetY + 1.2f)
                    continue;
                float d = Mathf.Abs(transform.position.x - (all[i].MinX + all[i].MaxX) * 0.5f);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = all[i];
                }
            }
        }
        return best;
    }

    float GetFeetY()
    {
        if (capsule == null) return transform.position.y;
        return transform.position.y + capsule.offset.y - capsule.size.y * 0.5f;
    }

    void SetFeetY(float feetY)
    {
        float cur = GetFeetY();
        float delta = feetY - cur;
        if (Mathf.Abs(delta) < 0.0005f) return;
        Vector3 p = transform.position;
        p.y += delta;
        transform.position = p;
        if (rb != null)
        {
            rb.position = p;
            rb.velocity = new Vector2(rb.velocity.x, 0f);
        }
    }

    void StopClimbing(bool forceRestoreCollisions)
    {
        climbing = false;
        var stair = activeStair;

        // Seat WHILE one-ways are still ignored so PlatformEffector contacts regenerate cleanly.
        SeatAfterClimb(stair);

        if (activeStair != null)
        {
            activeStair.SetSolidsEnabled(true);
            activeStair = null;
        }

        if (forceRestoreCollisions)
            ForceSetOneWayPassThrough(false);
        else
            SetOneWayPassThrough(false);

        // Snap again after restore in case a tread/MidFloor top differs slightly.
        SeatAfterClimb(stair);
        Physics2D.SyncTransforms();

        if (rb != null)
        {
            rb.gravityScale = baseGravityScale;
            rb.velocity = new Vector2(rb.velocity.x, 0f);
        }
    }

    /// <summary>Firm feet on deck/ground after climb — never leave mid-air or inside the slab.</summary>
    void SeatAfterClimb(StairRunClimb stair)
    {
        if (capsule == null) return;

        float feetY = GetFeetY();
        float target = float.NaN;

        // Only snap to a landing when already near one (avoid teleport on mid-run jump-off).
        if (stair != null && stair.IsNearLanding(feetY, 0.45f))
            target = stair.SeatFeetY(feetY, 0.05f);

        if (oneWayColliders == null)
            CacheOneWayColliders();

        float bestTop = float.NaN;
        for (int i = 0; i < oneWayColliders.Length; i++)
        {
            var col = oneWayColliders[i];
            if (col == null || !col.enabled) continue;
            Bounds b = col.bounds;
            if (transform.position.x < b.min.x - 0.08f || transform.position.x > b.max.x + 0.08f)
                continue;
            float top = b.max.y;
            // Wide window: climb exit can leave feet well below the deck while ignoring.
            if (feetY < top + 0.35f && feetY > top - 1.25f)
            {
                if (float.IsNaN(bestTop) || top > bestTop)
                    bestTop = top;
            }
        }

        if (!float.IsNaN(bestTop))
        {
            float fromOneWay = bestTop + 0.05f;
            // Prefer the higher seat so we never sink through the mezzanine.
            if (float.IsNaN(target) || fromOneWay > target)
                target = fromOneWay;
        }

        if (float.IsNaN(target))
        {
            UnstickFromOneWays();
            return;
        }

        SetFeetY(target);
    }

    void SetOneWayPassThrough(bool pass)
    {
        if (capsule == null) return;

        if (!pass)
        {
            if (!passingThroughOneWays) return;
            // Keep ignoring only while feet are still below a one-way surface (mid-descent).
            // Standing on top of MidFloor must restore collision or the deck becomes a hole.
            if (EmbeddedBelowOneWay())
                return;
        }
        else if (passingThroughOneWays)
        {
            return;
        }

        ForceSetOneWayPassThrough(pass);
    }

    void ForceSetOneWayPassThrough(bool pass)
    {
        if (capsule == null) return;
        if (oneWayColliders == null)
            CacheOneWayColliders();

        passingThroughOneWays = pass;
        for (int i = 0; i < oneWayColliders.Length; i++)
        {
            if (oneWayColliders[i] != null)
                Physics2D.IgnoreCollision(capsule, oneWayColliders[i], pass);
        }
    }

    bool EmbeddedBelowOneWay()
    {
        if (capsule == null) return false;
        if (oneWayColliders == null)
            CacheOneWayColliders();

        float feetY = transform.position.y + capsule.offset.y - capsule.size.y * 0.5f;
        Vector2 point = (Vector2)transform.position + capsule.offset;
        var hits = Physics2D.OverlapCapsuleAll(
            point,
            capsule.size * 1.02f,
            capsule.direction,
            0f);
        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i] == null) continue;
            for (int j = 0; j < oneWayColliders.Length; j++)
            {
                if (hits[i] != oneWayColliders[j]) continue;
                float top = oneWayColliders[j].bounds.max.y;
                if (feetY < top - 0.06f)
                    return true;
            }
        }
        return false;
    }

    /// <summary>If feet ended inside a one-way floor after climb, snap onto its top.</summary>
    void UnstickFromOneWays()
    {
        if (capsule == null) return;
        if (oneWayColliders == null)
            CacheOneWayColliders();

        float feetY = GetFeetY();
        float bestTop = float.NaN;
        for (int i = 0; i < oneWayColliders.Length; i++)
        {
            var col = oneWayColliders[i];
            if (col == null || !col.enabled) continue;
            Bounds b = col.bounds;
            if (transform.position.x < b.min.x - 0.05f || transform.position.x > b.max.x + 0.05f)
                continue;
            float top = b.max.y;
            // Embedded or slightly below the surface we intend to stand on.
            if (feetY < top + 0.08f && feetY > top - 1.1f)
            {
                if (float.IsNaN(bestTop) || top > bestTop)
                    bestTop = top;
            }
        }

        if (float.IsNaN(bestTop)) return;
        SetFeetY(bestTop + 0.05f);
    }

    void CacheOneWayColliders()
    {
        var effectors = FindObjectsOfType<PlatformEffector2D>();
        int count = 0;
        for (int i = 0; i < effectors.Length; i++)
        {
            if (effectors[i] == null) continue;
            var cols = effectors[i].GetComponents<Collider2D>();
            for (int j = 0; j < cols.Length; j++)
            {
                if (cols[j] != null && cols[j].usedByEffector)
                    count++;
            }
        }

        oneWayColliders = new Collider2D[count];
        int w = 0;
        for (int i = 0; i < effectors.Length; i++)
        {
            if (effectors[i] == null) continue;
            var cols = effectors[i].GetComponents<Collider2D>();
            for (int j = 0; j < cols.Length; j++)
            {
                if (cols[j] != null && cols[j].usedByEffector)
                    oneWayColliders[w++] = cols[j];
            }
        }
    }

    void OnDisable()
    {
        if (activeStair != null)
        {
            activeStair.SetSolidsEnabled(true);
            activeStair = null;
        }

        climbing = false;
        if (capsule == null || oneWayColliders == null)
        {
            passingThroughOneWays = false;
            return;
        }

        for (int i = 0; i < oneWayColliders.Length; i++)
        {
            if (oneWayColliders[i] != null)
                Physics2D.IgnoreCollision(capsule, oneWayColliders[i], false);
        }
        passingThroughOneWays = false;
    }

    void OnDrawGizmosSelected()
    {
        if (groundCheck == null) return;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
    }
}
