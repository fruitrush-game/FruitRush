using System.Collections.Generic;
using UnityEngine;

public sealed class PlayerAnimations
{
    public Sprite[] idle, run, jump, fall, doubleJump, hit;
}

[RequireComponent(typeof(Rigidbody2D))]
public sealed class PlayerController : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 6f;
    [SerializeField] private float jumpImpulse = 8.7f;
    [SerializeField] private int maxJumps = 2;
    [SerializeField] private float coyoteTime = .1f;      // ainda pode pular logo depois de sair da beirada
    [SerializeField] private float jumpBuffer = .12f;     // aperto de pulo um pouco antes de tocar o chão também vale
    [SerializeField] private float maxFallSpeed = 16f;

    private readonly HashSet<Collider2D> groundContacts = new HashSet<Collider2D>();
    private Rigidbody2D body;
    private GameManager manager;
    private PixelSpriteAnimator spriteAnimator;
    private SpriteRenderer spriteRenderer;
    private PlayerAnimations animations;
    private Vector2 spawnPoint;
    private float horizontalInput, lastGroundedTime = -1f, lastJumpPressedTime = -1f, specialAnimationUntil, invulnerableUntil;
    private float killHeight = -1.5f;
    private int jumpsUsed;
    private bool dead;
    private float lastAirSpeed;
    private bool freeJump; // trampolim devolve os dois pulos no ar

    public float VerticalSpeed { get { return body != null ? body.linearVelocity.y : 0f; } }
    public bool IsGrounded { get { return groundContacts.Count > 0; } }

    public void Initialize(GameManager gameManager, Vector2 spawn, PixelSpriteAnimator animator, PlayerAnimations playerAnimations)
    {
        manager = gameManager;
        spawnPoint = spawn;
        spriteAnimator = animator;
        animations = playerAnimations;
    }

    public void SetKillHeight(float height) { killHeight = height; }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        if (dead || Time.timeScale == 0f) return;

        horizontalInput = 0f;
        if (manager == null || manager.InputEnabled)
        {
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) horizontalInput -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) horizontalInput += 1f;
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)) lastJumpPressedTime = Time.time;

            // Pulo variável: soltar o botão cedo corta a subida
            bool jumpHeld = Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
            if (!jumpHeld && body.linearVelocity.y > 3f && jumpsUsed > 0)
                body.linearVelocity = new Vector2(body.linearVelocity.x, body.linearVelocity.y * .6f);
        }

        if (IsGrounded) lastGroundedTime = Time.time;
        TryJump();

        if (horizontalInput != 0f)
        {
            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * Mathf.Sign(horizontalInput);
            transform.localScale = scale;
        }

        // Piscar durante a invencibilidade logo após renascer
        spriteRenderer.enabled = Time.time >= invulnerableUntil || Mathf.Repeat(Time.time * 12f, 1f) > .35f;

        UpdateAnimation();
        if (PlatformerRules.IsOutOfBounds(transform.position.y, killHeight)) Die(true);
    }

    private void TryJump()
    {
        bool buffered = Time.time - lastJumpPressedTime <= jumpBuffer;
        if (!buffered) return;

        bool canGroundJump = (Time.time - lastGroundedTime <= coyoteTime && jumpsUsed == 0) || freeJump;
        freeJump = false;
        if (!canGroundJump && jumpsUsed == 0) jumpsUsed = 1; // saiu da beirada sem pular: sobra só o pulo duplo
        if (!canGroundJump && !PlatformerRules.CanJump(jumpsUsed, maxJumps)) return;

        bool isDoubleJump = !canGroundJump;
        body.linearVelocity = new Vector2(body.linearVelocity.x, 0f);
        body.AddForce(Vector2.up * jumpImpulse, ForceMode2D.Impulse);
        jumpsUsed = PlatformerRules.NextJumpCount(jumpsUsed, maxJumps);
        lastJumpPressedTime = -1f;
        lastGroundedTime = -1f;
        groundContacts.Clear();
        AudioManager.Play(isDoubleJump ? "double_jump" : "jump", .7f, .04f);
        if (!isDoubleJump) Effects.Dust((Vector2)transform.position + Vector2.down * .45f, 6);

        if (isDoubleJump && animations.doubleJump.Length > 0)
        {
            spriteAnimator.PlayOnce(animations.doubleJump, 24f, null);
            specialAnimationUntil = Time.time + animations.doubleJump.Length / 24f;
        }
    }

    private void FixedUpdate()
    {
        if (dead) return;
        Vector2 velocity = body.linearVelocity;
        velocity.x = PlatformerRules.HorizontalVelocity(horizontalInput, moveSpeed);

        // Em cima de plataforma móvel: acompanha o movimento dela
        MovingPlatform platform = CurrentPlatform();
        if (platform != null)
        {
            velocity.x += platform.Velocity.x;
            if (velocity.y <= .1f && platform.Velocity.y < 0f) velocity.y = platform.Velocity.y;
        }

        velocity.y = Mathf.Max(velocity.y, -maxFallSpeed);
        if (!IsGrounded) lastAirSpeed = velocity.y;
        body.linearVelocity = velocity;
    }

    private MovingPlatform CurrentPlatform()
    {
        foreach (Collider2D contact in groundContacts)
        {
            if (contact == null) continue;
            MovingPlatform platform = contact.GetComponent<MovingPlatform>();
            if (platform != null) return platform;
        }
        return null;
    }

    private void OnCollisionEnter2D(Collision2D collision) { RegisterGround(collision); }
    private void OnCollisionStay2D(Collision2D collision) { RegisterGround(collision); }
    private void OnCollisionExit2D(Collision2D collision) { groundContacts.Remove(collision.collider); }

    private void RegisterGround(Collision2D collision)
    {
        if (collision.collider.GetComponent<GroundMarker>() == null) return;

        bool wasGrounded = groundContacts.Count > 0;
        for (int i = 0; i < collision.contactCount; i++)
        {
            if (collision.GetContact(i).normal.y > 0.5f)
            {
                if (body.linearVelocity.y > .5f && collision.collider.GetComponent<MovingPlatform>() == null) return; // ainda subindo
                if (!wasGrounded && lastAirSpeed < -6f)
                {
                    Effects.Dust((Vector2)transform.position + Vector2.down * .45f, 8);
                    AudioManager.Play("land", .5f, .1f);
                }
                groundContacts.Add(collision.collider);
                if (PlatformerRules.IsLanding(wasGrounded, true) || jumpsUsed > 0) jumpsUsed = PlatformerRules.ResetJumps();
                return;
            }
        }
        groundContacts.Remove(collision.collider);
    }

    /// <summary>Morte por espinho, serra ou queda: animação de dano e volta ao último checkpoint.</summary>
    public void Die(bool fell = false)
    {
        if (dead) return;
        if (!fell && Time.time < invulnerableUntil) return;
        dead = true;
        body.linearVelocity = Vector2.zero;
        body.simulated = false;
        spriteRenderer.enabled = true;
        if (manager != null) manager.OnPlayerDied();
        AudioManager.Play("hit", .8f);
        CameraFollow follow = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
        if (follow != null) follow.Shake(.25f, .3f);
        if (fell || animations.hit.Length == 0) Respawn();
        else spriteAnimator.PlayOnce(animations.hit, 20f, Respawn);
    }

    public void Respawn()
    {
        transform.position = spawnPoint;
        body.simulated = true;
        body.linearVelocity = Vector2.zero;
        groundContacts.Clear();
        jumpsUsed = 0;
        freeJump = false;
        dead = false;
        invulnerableUntil = Time.time + .8f;
        specialAnimationUntil = 0f;
        spriteAnimator.SetFrames(animations.idle);
    }

    public void SetCheckpoint(Vector2 point) { spawnPoint = point; }

    public void Bounce(float impulse)
    {
        if (dead) return;
        body.linearVelocity = new Vector2(body.linearVelocity.x, 0f);
        body.AddForce(Vector2.up * impulse, ForceMode2D.Impulse);
        groundContacts.Clear();
        lastGroundedTime = -1f;
        jumpsUsed = 0;
        freeJump = true; // depois do trampolim ainda dá para pular duas vezes
    }

    public void Freeze()
    {
        horizontalInput = 0f;
        if (body != null) body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
    }

    private void UpdateAnimation()
    {
        if (spriteAnimator == null || Time.time < specialAnimationUntil) return;
        if (!IsGrounded)
        {
            spriteAnimator.SetFrames(body.linearVelocity.y >= 0f ? animations.jump : animations.fall);
            return;
        }
        spriteAnimator.SetFrames(Mathf.Abs(horizontalInput) > 0.01f ? animations.run : animations.idle);
    }
}
