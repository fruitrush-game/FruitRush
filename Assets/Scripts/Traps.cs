using System.Collections;
using UnityEngine;

/// <summary>Plataforma que treme quando o jogador pisa, despenca e depois volta ao lugar (co-rotina).</summary>
public sealed class FallingPlatform : MonoBehaviour
{
    private Rigidbody2D body;
    private Collider2D solid;
    private SpriteRenderer spriteRenderer;
    private PixelSpriteAnimator animator;
    private Sprite offSprite;
    private Vector2 origin;
    private float delay;
    private bool triggered;

    public void Initialize(float fallDelay, Sprite off)
    {
        delay = fallDelay; offSprite = off;
        body = GetComponent<Rigidbody2D>();
        solid = GetComponent<Collider2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<PixelSpriteAnimator>();
        origin = transform.position;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (triggered || collision.collider.GetComponent<PlayerController>() == null) return;
        for (int i = 0; i < collision.contactCount; i++)
        {
            if (collision.GetContact(i).normal.y < -.5f) { StartCoroutine(Fall()); return; } // jogador por cima
        }
    }

    private IEnumerator Fall()
    {
        triggered = true;
        AudioManager.Play("land", .6f, .2f);
        float time = 0f;
        while (time < delay)                       // treme antes de cair
        {
            time += Time.deltaTime;
            body.MovePosition(origin + new Vector2(Random.Range(-.04f, .04f), 0f));
            yield return null;
        }
        body.MovePosition(origin);
        animator.SetFrames(null);
        spriteRenderer.sprite = offSprite;
        body.bodyType = RigidbodyType2D.Dynamic;
        body.gravityScale = 3f;
        body.freezeRotation = true;
        yield return new WaitForSeconds(.35f);
        solid.enabled = false;                      // depois de começar a cair, não segura mais ninguém
        yield return new WaitForSeconds(2.2f);

        // volta ao lugar
        body.bodyType = RigidbodyType2D.Kinematic;
        body.linearVelocity = Vector2.zero;
        transform.position = origin;
        spriteRenderer.color = new Color(1f, 1f, 1f, 0f);
        for (float a = 0f; a < 1f; a += Time.deltaTime * 2f) { spriteRenderer.color = new Color(1f, 1f, 1f, a); yield return null; }
        spriteRenderer.color = Color.white;
        animator.SetFrames(PixelArtLibrary.All("PixelAdventure/Traps/Falling Platforms/On (32x10)"));
        solid.enabled = true;
        triggered = false;
    }
}

/// <summary>Bloco com espinhos: espera parado, despenca quando o jogador passa embaixo e sobe devagar.</summary>
public sealed class SpikeHead : MonoBehaviour
{
    private enum State { Waiting, Falling, Resting, Rising }
    private State state;
    private Rigidbody2D body;
    private PixelSpriteAnimator animator;
    private Vector2 top;
    private float bottomY, speedMultiplier, velocity, timer, blinkTimer;
    private Sprite[] blink, hit;
    private Sprite idle;

    public void Initialize(Vector2 startPosition, float floorCenterY, float speed, Sprite[] blinkFrames, Sprite[] hitFrames)
    {
        top = startPosition; bottomY = floorCenterY; speedMultiplier = speed; blink = blinkFrames; hit = hitFrames;
        body = GetComponent<Rigidbody2D>();
        animator = GetComponent<PixelSpriteAnimator>();
        idle = GetComponent<SpriteRenderer>().sprite;
        blinkTimer = Random.Range(1f, 3f);
    }

    private void FixedUpdate()
    {
        Vector2 position = body.position;
        switch (state)
        {
            case State.Waiting:
                PlayerController player = FindPlayer();
                if (player != null)
                {
                    Vector2 p = player.transform.position;
                    if (Mathf.Abs(p.x - position.x) < 1f && p.y < position.y - .5f && p.y > bottomY - 1.5f) { state = State.Falling; velocity = 0f; }
                }
                break;
            case State.Falling:
                velocity = Mathf.Min(velocity + 60f * Time.fixedDeltaTime, 20f * speedMultiplier);
                position.y -= velocity * Time.fixedDeltaTime;
                if (position.y <= bottomY)
                {
                    position.y = bottomY;
                    state = State.Resting; timer = .8f / speedMultiplier;
                    animator.PlayOnce(hit, 16f, () => GetComponent<SpriteRenderer>().sprite = idle);
                    AudioManager.Play("hit", .5f, .1f);
                    Effects.Dust(new Vector2(position.x - .5f, bottomY - .6f), 6);
                    Effects.Dust(new Vector2(position.x + .5f, bottomY - .6f), 6);
                    CameraFollow follow = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
                    if (follow != null) follow.Shake(.12f, .25f);
                }
                break;
            case State.Resting:
                timer -= Time.fixedDeltaTime;
                if (timer <= 0f) state = State.Rising;
                break;
            case State.Rising:
                position.y += 2f * speedMultiplier * Time.fixedDeltaTime;
                if (position.y >= top.y) { position.y = top.y; state = State.Waiting; }
                break;
        }
        body.MovePosition(position);
    }

    private void Update()
    {
        if (state != State.Waiting) return;
        blinkTimer -= Time.deltaTime;
        if (blinkTimer <= 0f)
        {
            blinkTimer = Random.Range(2f, 4f);
            animator.PlayOnce(blink, 12f, () => GetComponent<SpriteRenderer>().sprite = idle);
        }
    }

    private static PlayerController cachedPlayer;
    private static PlayerController FindPlayer()
    {
        if (cachedPlayer == null) cachedPlayer = Object.FindFirstObjectByType<PlayerController>();
        return cachedPlayer;
    }
}

/// <summary>Armadilha de fogo: fica desligada, avisa (faísca) e acende em ciclos. Só machuca acesa.</summary>
public sealed class FireTrap : MonoBehaviour
{
    private Collider2D flame;
    private Sprite off;
    private Sprite[] warning, on;
    private PixelSpriteAnimator animator;
    private float timer, speed;
    private int phase; // 0 desligada, 1 aviso, 2 acesa

    public void Initialize(Collider2D flameCollider, Sprite offSprite, Sprite[] warningFrames, Sprite[] onFrames, float startOffset, float cycleSpeed)
    {
        flame = flameCollider; off = offSprite; warning = warningFrames; on = onFrames; speed = cycleSpeed;
        animator = GetComponent<PixelSpriteAnimator>();
        timer = startOffset;
    }

    private void Update()
    {
        timer -= Time.deltaTime * speed;
        if (timer > 0f) return;
        phase = (phase + 1) % 3;
        switch (phase)
        {
            case 0: timer = 1.6f; flame.enabled = false; animator.SetFrames(null); GetComponent<SpriteRenderer>().sprite = off; break;
            case 1: timer = .45f; animator.Initialize(warning, 12f); break;
            case 2: timer = 1.2f; flame.enabled = true; animator.Initialize(on, 12f); break;
        }
    }
}
