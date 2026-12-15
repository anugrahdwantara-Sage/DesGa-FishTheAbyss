using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(PlayerAttack))]
[RequireComponent(typeof(CharacterHealth))]
public class CharMovement : MonoBehaviour
{
    const float AttackHitStartTime = 0.08f;
    const float AttackDashBufferDuration = 0.1f;

    [SerializeField] float moveSpeed = 6f;
    [SerializeField] float jumpForce = 12.5f;
    [SerializeField] float gravityScale = 2.5f;
    [SerializeField] float fallGravityMultiplier = 1.7f;
    [SerializeField] float jumpReleaseGravityMultiplier = 2f;
    [SerializeField] float coyoteTime = 0.11f;
    [SerializeField] float jumpBufferDuration = 0.12f;
    [SerializeField] bool dashUnlocked;
    [SerializeField] float dashSpeed = 15f;
    [SerializeField] float dashDuration = 0.18f;
    [SerializeField] float dashCooldown = 0.45f;
    [SerializeField] bool doubleJumpUnlocked;
    [SerializeField] bool wallClingEnabled = true;
    [SerializeField] float wallSlideMaxFallSpeed = 2.8f;
    [SerializeField] float wallJumpHorizontalSpeed = 7.4f;
    [SerializeField] float wallJumpVerticalSpeed = 11.8f;
    [SerializeField] float swimSpeed = 4f;
    [SerializeField] float swimGravityScale = 0f;
    [SerializeField] Camera followCamera;
    [SerializeField] GameObject enemyTemplate;
    [SerializeField] GameObject enemy2Template;
    [SerializeField] Transform enemySpawnPointLeft;
    [SerializeField] Transform enemySpawnPointLeftSecond;
    [SerializeField] Transform enemySpawnPointRight;
    [SerializeField] Transform enemySpawnPointRightSecond;
    [SerializeField] float fishingDuration = 3f;
    [SerializeField] float enemyJumpDuration = 0.8f;
    [SerializeField] float attackDuration = 0.37f;
    [SerializeField] Vector2 fishingLineAnchorOffset = new Vector2(0.25f, 0.1f);
    [SerializeField] float fishingLineLength = 3.4f;
    [SerializeField] float fishingLineDrop = 1.4f;
    [SerializeField] float fishingCastArcHeight = 1.2f;
    [SerializeField] float fishingCastDuration = 0.45f;
    [SerializeField] float fishingRetractDuration = 0.25f;
    [SerializeField] float fishingLineWidth = 0.025f;
    [SerializeField] float fishingBobberRadius = 0.08f;

    Rigidbody2D body;
    Collider2D playerCollider;
    SpriteRenderer spriteRenderer;
    Animator animator;
    PlayerAttack playerAttack;
    CharacterHealth characterHealth;
    Vector3 cameraOffset;
    readonly ContactPoint2D[] contacts = new ContactPoint2D[8];
    bool jumpHeld;
    bool isFishing;
    bool isAttacking;
    bool isSwimming;
    bool attackDashBuffered;
    readonly HashSet<Collider2D> leftFishingAreas = new HashSet<Collider2D>();
    readonly HashSet<Collider2D> rightFishingAreas = new HashSet<Collider2D>();
    readonly List<Collider2D> overlappingColliders = new List<Collider2D>();
    ContactFilter2D fishingAreaFilter;
    float coyoteTimer;
    float jumpBufferTimer;
    float dashTimer;
    float dashCooldownTimer;
    float dashDirection = 1f;
    int airJumpsRemaining;
    string currentAnimation;
    float fishingTimer;
    float attackTimer;
    float attackStartedAt;
    float attackDashBufferExpiresAt;
    float currentMoveInput;
    int dashStartedFrame = -1;
    int attackStartedFrame = -1;
    Transform activeEnemySpawnPoint;
    Transform activeEnemySpawnPointSecond;
    Transform arenaFishingSpawnLeft;
    Transform arenaFishingSpawnRight;
    GameObject arenaFishingTemplate;
    BossArena fishingArena;
    LineRenderer fishingLine;
    LineRenderer fishingBobber;
    Material fishingLineMaterial;

    public bool IsFishing => isFishing;
    public bool IsDashUnlocked => dashUnlocked;
    public bool IsDoubleJumpUnlocked => doubleJumpUnlocked;

    void Start()
    {
        SyncUnlockedAbilities();
    }

    void SyncUnlockedAbilities()
    {
        GameSession session = GameSession.Instance;
        if (session == null)
            return;

        if (dashUnlocked)
            session.flags.Add(GameSession.DashUnlockedFlag);
        else if (session.HasDash)
            dashUnlocked = true;

        if (doubleJumpUnlocked)
            session.flags.Add(GameSession.DoubleJumpUnlockedFlag);
        else if (session.HasDoubleJump)
            doubleJumpUnlocked = true;
    }

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        playerCollider = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
        playerAttack = GetComponent<PlayerAttack>();
        characterHealth = GetComponent<CharacterHealth>();
        if (followCamera == null)
            followCamera = Camera.main;
        if (followCamera != null)
            cameraOffset = followCamera.transform.position - transform.position;

        fishingAreaFilter = new ContactFilter2D
        {
            useTriggers = true,
            useLayerMask = false,
            useDepth = false,
            useNormalAngle = false
        };

        body.freezeRotation = true;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.gravityScale = gravityScale;
    }

    void FixedUpdate()
    {
        if (IsSwimming())
        {
            body.gravityScale = swimGravityScale;
            return;
        }

        if (dashTimer > 0f)
        {
            body.gravityScale = 0f;
            return;
        }

        float gravityMultiplier = 1f;
        if (body.linearVelocity.y < 0f)
            gravityMultiplier = fallGravityMultiplier;
        else if (body.linearVelocity.y > 0f && !jumpHeld)
            gravityMultiplier = jumpReleaseGravityMultiplier;

        body.gravityScale = gravityScale * gravityMultiplier;
    }

    void LateUpdate()
    {
        if (followCamera != null)
            followCamera.transform.position = transform.position + cameraOffset;
    }

    void Update()
    {
        RefreshFishingAreas();
        bool swimming = IsSwimming();
        playerAttack.SetFacing(spriteRenderer != null && spriteRenderer.flipX);

        if (characterHealth.IsDead || InputLock.IsLocked || UIState.IsAnyModalOpen)
        {
            InterruptAttack();
            jumpHeld = false;
            if (characterHealth.IsDead)
            {
                isFishing = false;
                dashTimer = 0f;
                SetFishingVisualsVisible(false);
                if (body != null)
                    body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
            }
            return;
        }

        jumpHeld = GameKeybinds.IsPressed(GameAction.Jump);

        if (GameKeybinds.WasPressedThisFrame(GameAction.Fish) &&
            !isFishing && dashTimer <= 0f)
        {
            if (swimming)
            {
                Debug.Log("You cannot fish or attack while swimming.", this);
            }
            else if (!CanFishFacingCurrentDirection())
            {
                Debug.Log("Enter a canFishleft or canfishright trigger and face away from the pond to fish.", this);
            }
            else
            {
                if (!TryGetCurrentEnemySpawnPoints(
                    out activeEnemySpawnPoint,
                    out activeEnemySpawnPointSecond))
                {
                    Debug.LogError("Assign the matching left or right enemy spawn point before fishing.", this);
                }
                else
                {
                    InterruptAttack();
                    isFishing = true;
                    fishingTimer = fishingDuration;
                    CreateFishingVisuals();
                    PlayAnimation("fishing");
                }
            }
        }

        if (isFishing)
        {
            body.linearVelocity = new Vector2(0f, body.linearVelocity.y);

            fishingTimer -= Time.deltaTime;
            UpdateFishingVisual();
            if (fishingTimer <= 0f)
            {
                isFishing = false;
                SetFishingVisualsVisible(false);
                PlayAnimation("idle");
                SpawnEnemy();
                activeEnemySpawnPoint = null;
                activeEnemySpawnPointSecond = null;
            }

            return;
        }

        Mouse mouse = Mouse.current;
        bool attackPressed = GameKeybinds.WasPressedThisFrame(GameAction.Attack);
        attackPressed |= mouse != null && mouse.leftButton.wasPressedThisFrame;
        if (attackPressed && !swimming && !isAttacking && dashTimer <= 0f)
            StartAttack();

        if (isAttacking && Time.frameCount > attackStartedFrame)
        {
            attackTimer -= Time.deltaTime;
            if (attackTimer <= 0f)
            {
                isAttacking = false;
                ClearAttackDashBuffer();
            }
        }

        currentMoveInput = GetHorizontalInput();
        bool dashPressed = GameKeybinds.WasPressedThisFrame(GameAction.Dash);
        if (!swimming)
            dashCooldownTimer = Mathf.Max(0f, dashCooldownTimer - Time.deltaTime);

        if (isAttacking)
            ProcessAttackDashInput(dashPressed, swimming);

        Vector2 velocity = body.linearVelocity;
        velocity.x = currentMoveInput * (swimming ? swimSpeed : moveSpeed);

        bool jumpPressed = GameKeybinds.WasPressedThisFrame(GameAction.Jump);
        if (jumpPressed)
            jumpBufferTimer = jumpBufferDuration;
        else
            jumpBufferTimer = Mathf.Max(0f, jumpBufferTimer - Time.deltaTime);

        coyoteTimer = IsGrounded()
            ? coyoteTime
            : Mathf.Max(0f, coyoteTimer - Time.deltaTime);

        if (swimming && jumpPressed)
        {
            isSwimming = false;
            velocity.y = jumpForce;
            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
        }
        else if (swimming)
        {
            float verticalInput = 0f;
            if (GameKeybinds.IsPressed(GameAction.SwimUp) || GameKeybinds.IsPressed(GameAction.Jump))
                verticalInput += 1f;
            if (GameKeybinds.IsPressed(GameAction.SwimDown))
                verticalInput -= 1f;

            Vector2 swimInput = new Vector2(currentMoveInput, verticalInput);
            if (swimInput.sqrMagnitude > 1f)
                swimInput.Normalize();

                velocity.x = swimInput.x * swimSpeed;
                velocity.y = swimInput.y * swimSpeed;
        }
        else
        {
            int wallDirection = GetWallDirection();

            if (dashStartedFrame == Time.frameCount)
            {
                velocity = new Vector2(dashDirection * dashSpeed, 0f);
            }
            else if (dashPressed && !isAttacking && CanStartDash(swimming))
            {
                StartDash(currentMoveInput);
                velocity = new Vector2(dashDirection * dashSpeed, 0f);
            }
            else if (dashTimer > 0f)
            {
                dashTimer = Mathf.Max(0f, dashTimer - Time.deltaTime);
                velocity = new Vector2(dashDirection * dashSpeed, 0f);
            }
            else
            {
                if (wallClingEnabled && !IsGrounded() && wallDirection != 0 &&
                    velocity.y < -wallSlideMaxFallSpeed)
                {
                    velocity.y = -wallSlideMaxFallSpeed;
                }

                if (jumpBufferTimer > 0f)
                {
                    if (coyoteTimer > 0f)
                    {
                        velocity.y = jumpForce;
                        coyoteTimer = 0f;
                        airJumpsRemaining = doubleJumpUnlocked ? 1 : 0;
                        jumpBufferTimer = 0f;
                    }
                    else if (wallClingEnabled && wallDirection != 0)
                    {
                        velocity.x = -wallDirection * wallJumpHorizontalSpeed;
                        velocity.y = wallJumpVerticalSpeed;
                        if (spriteRenderer != null)
                            spriteRenderer.flipX = wallDirection > 0;
                        airJumpsRemaining = doubleJumpUnlocked ? 1 : 0;
                        jumpBufferTimer = 0f;
                    }
                    else if (doubleJumpUnlocked && airJumpsRemaining > 0)
                    {
                        velocity.y = jumpForce;
                        airJumpsRemaining--;
                        jumpBufferTimer = 0f;
                    }
                }
            }
        }

        body.linearVelocity = velocity;

        if (animator != null)
        {
            bool grounded = IsGrounded();
            animator.SetBool("Dashing", dashTimer > 0f);
            animator.SetBool("Grounded", grounded);
            animator.SetBool("Moving", currentMoveInput != 0f);
            animator.SetBool("Jumping", body.linearVelocity.y > 0.01f);
            animator.SetBool("Falling", body.linearVelocity.y <= 0.01f && !grounded);
        }

        if (dashTimer <= 0f)
        {
            if (isAttacking)
                PlayAnimation("attack");
            else if (swimming)
                PlayAnimation(currentMoveInput != 0f || velocity.y != 0f ? "run" : "idle");
            else
                UpdateLocomotionAnimation(currentMoveInput);
        }

        if (currentMoveInput != 0f && spriteRenderer != null)
        {
            spriteRenderer.flipX = currentMoveInput < 0f;
            playerAttack.SetFacing(spriteRenderer.flipX);
        }
    }

    void OnDisable()
    {
        InterruptAttack();
        leftFishingAreas.Clear();
        rightFishingAreas.Clear();
        overlappingColliders.Clear();
    }

    public void SetSwimming(bool swimming)
    {
        isSwimming = swimming;
        if (swimming && !IsInsideFishingArea())
        {
            dashTimer = 0f;
            InterruptAttack();
            isFishing = false;
            fishingTimer = 0f;
            SetFishingVisualsVisible(false);
        }
    }

    bool IsSwimming()
    {
        return isSwimming && !IsInsideFishingArea();
    }

    void RefreshFishingAreas()
    {
        leftFishingAreas.Clear();
        rightFishingAreas.Clear();
        overlappingColliders.Clear();

        if (playerCollider == null)
            return;

        playerCollider.Overlap(fishingAreaFilter, overlappingColliders);
        foreach (Collider2D area in overlappingColliders)
        {
            if (area == null)
                continue;

            if (string.Equals(area.gameObject.name, "canFishleft", StringComparison.OrdinalIgnoreCase))
                leftFishingAreas.Add(area);
            else if (string.Equals(area.gameObject.name, "canfishright", StringComparison.OrdinalIgnoreCase))
                rightFishingAreas.Add(area);
        }
    }

    bool CanFishFacingCurrentDirection()
    {
        bool facingLeft = spriteRenderer != null && spriteRenderer.flipX;
        return (HasActiveFishingArea(leftFishingAreas) && !facingLeft) ||
            (HasActiveFishingArea(rightFishingAreas) && facingLeft);
    }

    bool TryGetCurrentEnemySpawnPoints(out Transform first, out Transform second)
    {
        first = null;
        second = null;
        bool facingLeft = spriteRenderer != null && spriteRenderer.flipX;
        if (HasActiveFishingArea(leftFishingAreas) && !facingLeft)
        {
            foreach (Collider2D area in leftFishingAreas)
            {
                if (area == null || !area.isActiveAndEnabled)
                    continue;

                BruteFishingSpawn bruteSpawn = area.GetComponentInChildren<BruteFishingSpawn>();
                if (bruteSpawn != null)
                {
                    first = bruteSpawn.transform;
                    return true;
                }

                Transform localSpawn = area.transform.Find("EnemySpawnPointLeft");
                if (localSpawn != null)
                {
                    first = localSpawn;
                    second = area.transform.Find("EnemySpawnPointLeftSecond");
                    return true;
                }
            }

            if (arenaFishingSpawnLeft != null)
            {
                first = arenaFishingSpawnLeft;
                return true;
            }

            first = enemySpawnPointLeft;
            second = enemySpawnPointLeftSecond;
        }
        else if (HasActiveFishingArea(rightFishingAreas) && facingLeft)
        {
            if (arenaFishingSpawnRight != null)
            {
                first = arenaFishingSpawnRight;
                return true;
            }

            first = enemySpawnPointRight;
            second = enemySpawnPointRightSecond;
        }

        return first != null || second != null;
    }

    bool IsInsideFishingArea()
    {
        return HasActiveFishingArea(leftFishingAreas) || HasActiveFishingArea(rightFishingAreas);
    }

    bool HasActiveFishingArea(HashSet<Collider2D> fishingAreas)
    {
        foreach (Collider2D area in fishingAreas)
        {
            if (area != null && area.enabled && area.gameObject.activeInHierarchy)
                return true;
        }

        return false;
    }

    public void UnlockDash()
    {
        dashUnlocked = true;
        GameSession.Instance?.flags.Add(GameSession.DashUnlockedFlag);
    }

    public void UnlockDoubleJump()
    {
        doubleJumpUnlocked = true;
        GameSession.Instance?.flags.Add(GameSession.DoubleJumpUnlockedFlag);
    }

    public void ResetAfterRoomTransition()
    {
        SyncUnlockedAbilities();
        InterruptAttack();
        body.linearVelocity = Vector2.zero;
        isFishing = false;
        SetFishingVisualsVisible(false);
        coyoteTimer = 0f;
        jumpBufferTimer = 0f;
        dashTimer = 0f;
        dashCooldownTimer = 0f;
        airJumpsRemaining = 0;
        fishingTimer = 0f;
        attackTimer = 0f;
        activeEnemySpawnPoint = null;
        activeEnemySpawnPointSecond = null;
        currentAnimation = null;
    }

    public void SnapCameraToPlayer()
    {
        if (followCamera == null)
            followCamera = Camera.main;
        if (followCamera != null)
            followCamera.transform.position = transform.position + cameraOffset;
    }

    public void SetFollowCamera(Camera camera)
    {
        followCamera = camera;
        if (followCamera != null && cameraOffset.z >= -0.1f)
            cameraOffset = followCamera.transform.position - transform.position;
    }

    public void SetArenaFishingSpawns(Transform left, Transform right, GameObject template, BossArena arena)
    {
        arenaFishingSpawnLeft = left;
        arenaFishingSpawnRight = right;
        arenaFishingTemplate = template;
        fishingArena = arena;
    }

    void OnDestroy()
    {
        if (fishingLineMaterial != null)
            Destroy(fishingLineMaterial);
    }

    void CreateFishingVisuals()
    {
        if (fishingLine != null && fishingBobber != null)
        {
            SetFishingVisualsVisible(true);
            return;
        }

        Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (shader == null)
            shader = Shader.Find("Sprites/Default");
        if (shader == null)
        {
            Debug.LogError("No compatible shader is available for the procedural fishing line.", this);
            return;
        }

        fishingLineMaterial = new Material(shader);
        fishingLine = CreateFishingLineRenderer("Fishing Line", fishingLineWidth, new Color(0.12f, 0.09f, 0.07f));
        fishingBobber = CreateFishingLineRenderer("Fishing Bobber", fishingBobberRadius * 0.55f, new Color(1f, 0.36f, 0.18f));
        SetFishingVisualsVisible(false);
    }

    LineRenderer CreateFishingLineRenderer(string objectName, float width, Color color)
    {
        GameObject lineObject = new GameObject(objectName);
        lineObject.transform.SetParent(transform, false);

        LineRenderer line = lineObject.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.loop = objectName == "Fishing Bobber";
        line.positionCount = objectName == "Fishing Bobber" ? 16 : 20;
        line.startWidth = width;
        line.endWidth = width;
        line.startColor = color;
        line.endColor = color;
        line.sharedMaterial = fishingLineMaterial;
        line.sortingOrder = 20;
        line.numCapVertices = 2;
        return line;
    }

    void UpdateFishingVisual()
    {
        if (fishingLine == null || fishingBobber == null)
            return;

        SetFishingVisualsVisible(true);

        float facing = spriteRenderer != null && spriteRenderer.flipX ? -1f : 1f;
        Vector3 anchor = transform.position + new Vector3(
            Mathf.Abs(fishingLineAnchorOffset.x) * facing,
            fishingLineAnchorOffset.y,
            0f);
        Vector3 target = anchor + new Vector3(facing * fishingLineLength, -fishingLineDrop, 0f);
        float elapsed = Mathf.Max(0f, fishingDuration - fishingTimer);
        float castDuration = Mathf.Max(0.01f, fishingCastDuration);
        float retractDuration = Mathf.Max(0.01f, fishingRetractDuration);
        float retractStart = Mathf.Max(castDuration, fishingDuration - retractDuration);
        Vector3 bobberPosition;

        if (elapsed < castDuration)
        {
            float progress = Mathf.SmoothStep(0f, 1f, elapsed / castDuration);
            bobberPosition = Vector3.Lerp(anchor, target, progress);
            bobberPosition.y += 4f * fishingCastArcHeight * progress * (1f - progress);
        }
        else if (elapsed >= retractStart)
        {
            float progress = Mathf.Clamp01((elapsed - retractStart) / retractDuration);
            bobberPosition = Vector3.Lerp(target, anchor, Mathf.SmoothStep(0f, 1f, progress));
        }
        else
        {
            bobberPosition = target;
            bobberPosition.y += Mathf.Sin(Time.time * 2.8f) * 0.045f;
        }

        float sag = Mathf.Min(0.45f, Vector3.Distance(anchor, bobberPosition) * 0.08f);
        int linePoints = fishingLine.positionCount;
        for (int i = 0; i < linePoints; i++)
        {
            float progress = i / (float)(linePoints - 1);
            Vector3 point = Vector3.Lerp(anchor, bobberPosition, progress);
            point.y -= 4f * sag * progress * (1f - progress);
            fishingLine.SetPosition(i, point);
        }

        int bobberPoints = fishingBobber.positionCount;
        for (int i = 0; i < bobberPoints; i++)
        {
            float angle = i * Mathf.PI * 2f / bobberPoints;
            fishingBobber.SetPosition(i, bobberPosition + new Vector3(
                Mathf.Cos(angle) * fishingBobberRadius,
                Mathf.Sin(angle) * fishingBobberRadius,
                0f));
        }
    }

    void SetFishingVisualsVisible(bool visible)
    {
        if (fishingLine != null)
            fishingLine.enabled = visible;
        if (fishingBobber != null)
            fishingBobber.enabled = visible;
    }

    void SpawnEnemy()
    {
        if (activeEnemySpawnPoint == null && activeEnemySpawnPointSecond == null)
        {
            Debug.LogError("The selected enemy spawn points are no longer available.", this);
            return;
        }

        if (activeEnemySpawnPoint != null)
        {
            if (fishingArena != null && fishingArena.TryCatchBoss(this, activeEnemySpawnPoint))
                return;

            FishingEnemySpawnProfile spawnProfile =
                activeEnemySpawnPoint.GetComponentInParent<FishingEnemySpawnProfile>();
            GameObject primaryTemplate = enemyTemplate;
            if (activeEnemySpawnPoint == arenaFishingSpawnLeft || activeEnemySpawnPoint == arenaFishingSpawnRight)
                primaryTemplate = arenaFishingTemplate;
            if (spawnProfile != null && spawnProfile.EnemyTemplate != null)
                primaryTemplate = spawnProfile.EnemyTemplate;
            BruteFishingSpawn bruteSpawn = activeEnemySpawnPoint.GetComponent<BruteFishingSpawn>();
            if (bruteSpawn != null)
                primaryTemplate = bruteSpawn.Prefab != null ? bruteSpawn.Prefab.gameObject : null;

            if (primaryTemplate == null)
                Debug.LogError("Assign the primary enemy template before fishing.", this);
            else
                SpawnEnemyAt(primaryTemplate, activeEnemySpawnPoint);
        }

        if (activeEnemySpawnPointSecond != null &&
            activeEnemySpawnPointSecond != activeEnemySpawnPoint)
        {
            FishingEnemySpawnProfile spawnProfile =
                activeEnemySpawnPointSecond.GetComponentInParent<FishingEnemySpawnProfile>();
            GameObject secondaryTemplate = spawnProfile != null && spawnProfile.Enemy2Template != null
                ? spawnProfile.Enemy2Template
                : enemy2Template;
            if (secondaryTemplate == null)
                Debug.LogError("Assign the Enemy2 Spitter template before fishing.", this);
            else
                SpawnEnemyAt(secondaryTemplate, activeEnemySpawnPointSecond);
        }
    }

    void SpawnEnemyAt(GameObject template, Transform spawnPoint)
    {
        BruteFishingSpawn bruteSpawn = spawnPoint.GetComponent<BruteFishingSpawn>();
        Enemy1AI enemyTemplateAI = template.GetComponent<Enemy1AI>();
        Enemy2Spitter enemyTemplateSpitter = template.GetComponent<Enemy2Spitter>();
        EnemyBrute enemyTemplateBrute = template.GetComponent<EnemyBrute>();
        Animator enemyTemplateAnimator = template.GetComponent<Animator>();
        if (enemyTemplateAI == null && enemyTemplateSpitter == null &&
            enemyTemplateBrute == null && enemyTemplateAnimator == null)
        {
            Debug.LogError("Enemy templates need Enemy1AI, Enemy2Spitter, or an Animator.", template);
            return;
        }

        float launchJumpHeight = enemyTemplateAI != null
            ? enemyTemplateAI.LaunchJumpHeight
            : enemyTemplateSpitter != null
                ? enemyTemplateSpitter.LaunchJumpHeight
                : enemyTemplateBrute != null
                    ? enemyTemplateBrute.LaunchJumpHeight
                    : 1.5f;
        Vector2 spawnStartOffset = enemyTemplateAI != null
            ? enemyTemplateAI.SpawnStartOffset
            : enemyTemplateSpitter != null
                ? enemyTemplateSpitter.SpawnStartOffset
                : enemyTemplateBrute != null
                    ? enemyTemplateBrute.SpawnStartOffset
                    : new Vector2(0f, -2f);
        Vector3 landingPosition = bruteSpawn != null ? bruteSpawn.LandingPosition : spawnPoint.position;
        Vector3 spawnPosition = landingPosition + (Vector3)spawnStartOffset;

        GameObject enemy = Instantiate(template, spawnPosition, template.transform.rotation);
        enemy.name = template.name + " (Spawned)";
        enemy.SetActive(true);

        Rigidbody2D enemyBody = enemy.GetComponent<Rigidbody2D>();
        Collider2D enemyCollider = enemy.GetComponent<Collider2D>();
        Enemy1AI enemyAI = enemy.GetComponent<Enemy1AI>();
        Enemy2Spitter enemySpitter = enemy.GetComponent<Enemy2Spitter>();
        EnemyBrute enemyBrute = enemy.GetComponent<EnemyBrute>();
        Animator enemyAnimator = enemy.GetComponent<Animator>();
        if (enemyBody == null || enemyCollider == null)
        {
            Debug.LogError("The enemy template needs a Rigidbody2D and a Collider2D.", enemy);
            Destroy(enemy);
            return;
        }

        playerAttack.RegisterTarget(enemy);
        enemyBody.simulated = false;
        enemyCollider.enabled = false;
        if (enemyAI != null)
            enemyAI.BeginBreach();
        else if (enemySpitter != null)
            enemySpitter.BeginSpawn();
        else if (enemyBrute != null)
        {
            enemyBrute.OnDeath += () => playerAttack.UnregisterTarget(enemy);
            if (bruteSpawn != null)
                bruteSpawn.TrackDefeat(enemyBrute);
            enemyBrute.BeginSpawn(transform, landingPosition);
        }
        else
            enemyAnimator.Play("breach", 0, 0f);

        StartCoroutine(AnimateEnemySpawn(
            enemy.transform,
            enemyBody,
            enemyCollider,
            enemyAI,
            enemySpitter,
            enemyBrute,
            spawnPosition,
            landingPosition,
            launchJumpHeight));
    }

    void StartAttack()
    {
        isAttacking = true;
        attackTimer = attackDuration;
        attackStartedAt = Time.time;
        attackStartedFrame = Time.frameCount;
        ClearAttackDashBuffer();
        PlayAnimation("attack");
    }

    public void AttackHitStart()
    {
        if (attackDashBuffered &&
            Time.time <= attackDashBufferExpiresAt &&
            CanStartDash(IsSwimming()))
        {
            CancelAttackIntoDash();
            return;
        }

        if (!isAttacking ||
            characterHealth.IsDead ||
            InputLock.IsLocked ||
            UIState.IsAnyModalOpen ||
            isFishing)
        {
            AttackHitEnd();
            return;
        }

        playerAttack.BeginAttackWindow(spriteRenderer != null && spriteRenderer.flipX);
    }

    public void AttackHitEnd()
    {
        if (playerAttack != null)
            playerAttack.EndAttackWindow();
    }

    public void InterruptAttack()
    {
        isAttacking = false;
        attackTimer = 0f;
        attackStartedFrame = -1;
        ClearAttackDashBuffer();
        AttackHitEnd();
    }

    void ProcessAttackDashInput(bool dashPressed, bool swimming)
    {
        float attackElapsed = GetAttackElapsed();
        if (dashPressed)
        {
            if (attackElapsed < AttackHitStartTime)
            {
                attackDashBuffered = true;
                attackDashBufferExpiresAt =
                    attackStartedAt + AttackHitStartTime + AttackDashBufferDuration;
            }
            else if (CanStartDash(swimming))
            {
                CancelAttackIntoDash();
                return;
            }
        }

        if (!attackDashBuffered)
            return;

        if (Time.time > attackDashBufferExpiresAt)
        {
            ClearAttackDashBuffer();
            return;
        }

        if (attackElapsed >= AttackHitStartTime && CanStartDash(swimming))
            CancelAttackIntoDash();
    }

    float GetAttackElapsed()
    {
        if (animator != null)
        {
            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
            if (state.IsName("attack"))
                return Mathf.Clamp01(state.normalizedTime) * attackDuration;
        }

        return Mathf.Clamp(attackDuration - attackTimer, 0f, attackDuration);
    }

    float GetHorizontalInput()
    {
        float input = 0f;
        if (GameKeybinds.IsPressed(GameAction.MoveLeft))
            input -= 1f;
        if (GameKeybinds.IsPressed(GameAction.MoveRight))
            input += 1f;
        return input;
    }

    bool CanStartDash(bool swimming)
    {
        return dashUnlocked &&
            dashTimer <= 0f &&
            dashCooldownTimer <= 0f &&
            !swimming &&
            !isFishing &&
            !characterHealth.IsDead &&
            !InputLock.IsLocked &&
            !UIState.IsAnyModalOpen;
    }

    void StartDash(float input)
    {
        dashDirection = input != 0f
            ? Mathf.Sign(input)
            : spriteRenderer != null && spriteRenderer.flipX ? -1f : 1f;
        dashTimer = dashDuration;
        dashCooldownTimer = dashCooldown;
        dashStartedFrame = Time.frameCount;
        body.linearVelocity = new Vector2(dashDirection * dashSpeed, 0f);
        if (animator != null)
        {
            animator.SetBool("Dashing", true);
            animator.SetTrigger("Dash");
        }
    }

    void CancelAttackIntoDash()
    {
        AttackHitEnd();
        isAttacking = false;
        attackTimer = 0f;
        attackStartedFrame = -1;
        ClearAttackDashBuffer();
        StartDash(currentMoveInput);
    }

    void ClearAttackDashBuffer()
    {
        attackDashBuffered = false;
        attackDashBufferExpiresAt = 0f;
    }

    IEnumerator AnimateEnemySpawn(
        Transform enemyTransform,
        Rigidbody2D enemyBody,
        Collider2D enemyCollider,
        Enemy1AI enemyAI,
        Enemy2Spitter enemySpitter,
        EnemyBrute enemyBrute,
        Vector3 startPosition,
        Vector3 landingPosition,
        float launchJumpHeight)
    {
        float elapsed = 0f;
        if (enemyBrute != null)
        {
            while (enemyBrute != null && !enemyBrute.SpawnAnimationFinished)
                yield return null;
        }

        while (enemyBrute == null && enemyTransform != null && elapsed < enemyJumpDuration)
        {
            float progress = elapsed / enemyJumpDuration;
            float horizontalProgress = 1f - (1f - progress) * (1f - progress);
            float arcHeight = 4f * launchJumpHeight * progress * (1f - progress);
            enemyTransform.position = new Vector3(
                Mathf.Lerp(startPosition.x, landingPosition.x, horizontalProgress),
                Mathf.Lerp(startPosition.y, landingPosition.y, progress) + arcHeight,
                landingPosition.z);
            elapsed += Time.deltaTime;
            yield return null;
        }

        if (enemyTransform == null)
            yield break;

        if (enemyBrute == null)
            enemyTransform.position = landingPosition;
        enemyCollider.enabled = true;
        enemyBody.simulated = true;
        enemyBody.linearVelocity = Vector2.zero;
        if (enemyAI != null)
            enemyAI.FinishBreach();
        else if (enemySpitter != null)
            enemySpitter.FinishSpawn();
        else if (enemyBrute != null)
            enemyBrute.FinishSpawn();
    }

    bool IsGrounded()
    {
        int contactCount = body.GetContacts(contacts);
        for (int i = 0; i < contactCount; i++)
        {
            if (contacts[i].normal.y > 0f)
                return true;
        }

        return false;
    }

    int GetWallDirection()
    {
        int contactCount = body.GetContacts(contacts);
        for (int i = 0; i < contactCount; i++)
        {
            if (Mathf.Abs(contacts[i].normal.x) > 0.5f)
                return contacts[i].normal.x > 0f ? -1 : 1;
        }

        return 0;
    }

    void UpdateLocomotionAnimation(float input)
    {
        if (body.linearVelocity.y > 0.01f)
        {
            PlayAnimation("jump");
            return;
        }

        if (!IsGrounded())
        {
            PlayAnimation("fall");
            return;
        }

        PlayAnimation(input != 0f ? "run" : "idle");
    }

    void PlayAnimation(string animationName)
    {
        if (animationName != "attack")
            AttackHitEnd();

        if (animator == null || currentAnimation == animationName)
            return;

        animator.Play(animationName);
        currentAnimation = animationName;
    }
}
