using Invasion.Core;
using Invasion.Data;
using Invasion.Player;
using Invasion.World;
using UnityEngine;
using UnityEngine.Events;

namespace Invasion.Boss
{
    // BOSS-01: Nữ vương Hải Triều, pha 1. Đứng lơ lửng trong đại sảnh và lần lượt dùng 3 đòn:
    //   Thrust  - lấy đà rồi đâm, phóng ra đinh ba nước khổng lồ về phía người chơi (cận chiến, hướng khoá trước khi đâm)
    //   Slash   - chém xuống, sinh lưỡi liềm năng lượng bay về phía người chơi (hướng khoá trước khi chém)
    //   Rain    - giơ đinh ba, báo trước, rồi nhiều cây đinh ba nước rơi so le
    // Ảnh gốc của boss quay sang TRÁI. Mọi số cân bằng nằm trong BossConfig.
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D), typeof(AudioSource))]
    public class MermaidBossP1 : MonoBehaviour, IDamageable
    {
        [System.Serializable]
        public class Clip
        {
            public Sprite[] frames;
            public float fps = 15f;
            public float Length => frames != null && frames.Length > 0 ? frames.Length / fps : 0f;
        }

        private enum State { Dormant, Resting, Attacking, Defeated }
        private enum Attack { Thrust, Slash, Rain, Dash }

        [SerializeField] private BossConfig config;
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private Clip idle, thrust, slash, cast, dash, swim;
        [Tooltip("Lưỡi liềm nước bay (lặp). Để trống thì dùng ảnh tĩnh waveSprite.")]
        [SerializeField] private Clip wave;
        [Tooltip("Đinh ba nước rơi (lặp). Để trống thì dùng ảnh tĩnh tridentSprite.")]
        [SerializeField] private Clip tridentFall;
        [SerializeField] private Sprite waveSprite, tridentSprite;

        [Header("Đấu trường (toạ độ thế giới)")]
        [SerializeField] private float arenaLeft = 464f;
        [SerializeField] private float arenaRight = 496f;
        [SerializeField] private float floorY = -146f;

        [Header("Khác")]
        [Tooltip("Thanh máu nhỏ trên đầu boss. Mặc định tắt vì đã có thanh máu trên màn hình (BossHealthHUD).")]
        [SerializeField] private bool showWorldBar;
        [Tooltip("Bật: thua pha 1 thì lưu cờ, vào lại boss không hồi. Tắt khi đang thử nghiệm.")]
        [SerializeField] private bool persistDefeat;
        [SerializeField] private UnityEvent phase1Defeated;

        private Rigidbody2D rb;
        private Collider2D hitbox;
        private PlayerHealth player;
        private Rigidbody2D playerBody;
        private SpriteRenderer barBack, barFill;
        private AudioSource sound;
        private float hurtSoundTimer;

        private State state = State.Dormant;
        private Attack attack, lastAttack = (Attack)(-1);
        private Vector3 bodyHome;
        private Vector2 home;
        private bool facingRight;
        private float health, restTimer, clock, flashTimer, barTimer, fadeTimer;
        private int lastFrame;
        private bool thrustHit;
        private Vector2 thrustAim;
        private WaterLance lance;
        private float bodyTilt;
        private Vector2 lockedAim;
        private int rainRemaining;
        private float rainTimer;
        private bool dashHit;
        private Vector2 dashTarget, dashVelocity;
        private float swimHold;   // còn chạy clip bơi thêm chừng này giây sau khi vừa ngừng di chuyển (chống nháy)

        public float Health => health;
        public float MaxHealth => config.maxHealth;
        public bool IsDefeated => state == State.Defeated;
        /// <summary>Boss đã bị đánh thức và đang giao chiến (HUD máu hiện lên theo cờ này).</summary>
        public bool IsEngaged => state == State.Resting || state == State.Attacking;
        public string DisplayName => config != null ? config.displayName : "";
        public int Phase => 1;
        private string DefeatFlag => config.id + "_p1_defeated";

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            hitbox = GetComponent<Collider2D>();
            sound = GetComponent<AudioSource>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            home = transform.position;
            bodyHome = body.transform.localPosition;
            BuildHealthBar();
        }

        private void Start()
        {
            player = FindAnyObjectByType<PlayerHealth>();
            if (player != null) playerBody = player.GetComponent<Rigidbody2D>();
            if (player != null)
                foreach (var other in player.GetComponentsInChildren<Collider2D>())
                    Physics2D.IgnoreCollision(hitbox, other); // không xô đẩy người chơi
            Restore();
            if (persistDefeat && GameProgress.HasFlag(DefeatFlag)) gameObject.SetActive(false);
        }

        private void OnEnable() => GameEvents.PlayerRespawned += OnPlayerRespawned;
        private void OnDisable() => GameEvents.PlayerRespawned -= OnPlayerRespawned;

        private void OnPlayerRespawned()
        {
            if (state != State.Defeated) Restore();
        }

        /// <summary>Hồi đầy máu, về lại chỗ cũ, xoá các đòn đang bay.</summary>
        public void Restore()
        {
            health = config.maxHealth;
            state = State.Dormant;
            lastAttack = (Attack)(-1);
            clock = flashTimer = barTimer = 0f;
            rainRemaining = 0;
            transform.position = home;
            hitbox.enabled = true;
            body.color = Color.white;
            SetBarVisible(false);
            ClearHazards();
            ShowFrame(idle, 0);
        }

        private static void ClearHazards()
        {
            foreach (var wave in FindObjectsByType<SlashWave>(FindObjectsSortMode.None)) Destroy(wave.gameObject);
            foreach (var water in FindObjectsByType<WaterLance>(FindObjectsSortMode.None)) Destroy(water.gameObject);
            foreach (var strike in FindObjectsByType<TridentStrike>(FindObjectsSortMode.None)) Destroy(strike.gameObject);
        }

        // ---------------------------------------------------------------- sát thương nhận vào
        public void TakeDamage(float amount, Vector2 hitPoint)
        {
            if (state == State.Defeated || amount <= 0f) return;
            if (state == State.Dormant) Engage();   // bị bắn từ xa cũng đánh thức boss
            health = Mathf.Max(0f, health - amount);
            if (health > 0f && hurtSoundTimer <= 0f)
            {
                PlaySfx(config.hurtSound, 0.7f);
                hurtSoundTimer = 0.4f;   // đạn bắn dồn dập: không phát tiếng đau mỗi viên
            }
            flashTimer = 0.09f;
            barTimer = 3f;
            if (health <= 0f) Defeat();
        }

        private void Engage()
        {
            state = State.Resting;
            restTimer = config.firstDelay;
            SetBarVisible(true);
        }

        private void Defeat()
        {
            state = State.Defeated;
            hitbox.enabled = false;
            fadeTimer = 1.6f;
            PlaySfx(config.defeatSound);
            rainRemaining = 0;
            ClearHazards();
            if (persistDefeat) GameProgress.SetFlag(DefeatFlag);
            GameEvents.RaiseToast($"{config.displayName} gục xuống. Pha 1 kết thúc", ToastKind.Success);
            phase1Defeated?.Invoke();
        }

        // ---------------------------------------------------------------- vòng lặp
        private void Update()
        {
            // Trước dòng kiểm tra dt: màn chuyển khu dừng thời gian, nhưng nhạc phải đổi ngay khi người chơi được đưa đi.
            if (IsEngaged && PlayerLeftHall) Restore();   // hồi đầy máu; HUD máu và nhạc boss tắt theo IsEngaged

            float dt = Time.deltaTime;
            if (dt <= 0f || config == null) return;

            UpdateVisuals(dt);
            if (hurtSoundTimer > 0f) hurtSoundTimer -= dt;
            if (state != State.Defeated && PlayerInReach) UpdateRain(dt);

            switch (state)
            {
                case State.Dormant: UpdateDormant(); break;
                case State.Resting: UpdateResting(dt); break;
                case State.Attacking: UpdateAttacking(dt); break;
                case State.Defeated: UpdateDefeated(dt); break;
            }
        }

        // Đại sảnh rộng hơn đấu trường của boss một chút (cửa ra nằm ngay ngoài arenaLeft), nên chừa thêm HallMargin.
        private const float HallMargin = 6f;
        private bool PlayerLeftHall => player != null &&
            (player.transform.position.x < arenaLeft - HallMargin || player.transform.position.x > arenaRight + HallMargin);

        private bool PlayerInReach => player != null && !player.IsDead && BossFx.CanHurt(player);

        private void UpdateDormant()
        {
            PlayClip(idle, true);
            if (PlayerInReach && Mathf.Abs(player.transform.position.x - transform.position.x) <= config.activateRange
                && player.transform.position.x >= arenaLeft - 2f)
                Engage();
        }

        private void UpdateResting(float dt)
        {
            FacePlayer();
            // Không đứng im: luôn bơi áp sát người chơi, chỉ đứng yên khi đang ra chiêu. Đang di chuyển thì chạy clip bơi.
            if (Chase(dt)) swimHold = 0.25f; else swimHold -= dt;
            bool hasSwim = swim != null && swim.frames != null && swim.frames.Length > 0;
            PlayClip(hasSwim && swimHold > 0f ? swim : idle, true);
            if (!PlayerInReach) return;      // người chơi chết hoặc vào trạm: nghỉ, không đánh
            restTimer -= dt;
            if (restTimer <= 0f) StartAttack(ChooseAttack());
        }

        // Bơi áp sát người chơi: tiến ngang tới khoảng chaseDistance, bám tầm cao của họ. Đang trong tầm thì không lùi.
        /// <returns>true nếu boss vừa nhích đi.</returns>
        private bool Chase(float dt)
        {
            if (player == null || !PlayerInReach) return false;
            Vector2 pos = transform.position;
            Vector2 p = player.transform.position;

            float dx = p.x - pos.x;
            float gap = Mathf.Abs(dx) - config.chaseDistance;
            float x = pos.x;
            if (gap > 0f) x += Mathf.Sign(dx) * Mathf.Min(config.chaseSpeed * dt, gap);

            float targetY = Mathf.Clamp(p.y - bodyHome.y + config.chaseAimYOffset, floorY, floorY + config.dashMaxLift);
            float y = Mathf.MoveTowards(pos.y, targetY, config.verticalSpeed * dt);

            var next = new Vector3(Mathf.Clamp(x, arenaLeft, arenaRight), y, transform.position.z);
            bool moved = (next - transform.position).sqrMagnitude > 1e-6f;
            transform.position = next;
            return moved;
        }

        private void UpdateAttacking(float dt)
        {
            Clip clip = ClipOf(attack);
            clock += dt;
            int frame = Mathf.Min((int)(clock * clip.fps), clip.frames.Length - 1);
            ShowFrame(clip, frame);

            if (frame > lastFrame)
            {
                for (int f = lastFrame + 1; f <= frame; f++) OnFrame(f);
                lastFrame = frame;
            }

            // Đòn đâm: cửa sổ trúng đòn kéo dài nhiều frame, chỉ trúng một lần.
            if (attack == Attack.Thrust && !thrustHit && frame >= config.thrustHitFrom && frame <= config.thrustHitTo)
                thrustHit = CheckThrust();

            // Lao cận chiến: bơi tới điểm đã khoá, trúng người chơi trên đường lao thì mất máu (một lần).
            if (attack == Attack.Dash)
            {
                if (frame >= config.dashMoveFrom && frame <= config.dashMoveTo)
                {
                    // Bơi đều suốt cửa sổ lao (vượt qua điểm đã khoá nếu cần) để không bao giờ đứng khựng trong tư thế lao.
                    Vector3 pos = transform.position + (Vector3)(dashVelocity * dt);
                    pos.x = Mathf.Clamp(pos.x, arenaLeft, arenaRight);
                    pos.y = Mathf.Clamp(pos.y, floorY, floorY + config.dashMaxLift);
                    transform.position = pos;

                    // Chạm mép đấu trường (không bơi tiếp được) thì thu chiêu ngay, không đứng khựng trong tư thế lao.
                    bool wall = (pos.x <= arenaLeft && dashVelocity.x < 0f) || (pos.x >= arenaRight && dashVelocity.x > 0f);
                    float recoverAt = config.dashRecoverFrame / clip.fps;
                    if (wall && clock < recoverAt) clock = recoverAt;
                }
                if (!dashHit && frame >= config.dashHitFrom && frame <= config.dashHitTo)
                    dashHit = BossFx.HitPlayerInBox(body.transform.position, config.dashHitSize, config.dashDamage);
            }

            if (clock >= clip.Length) EndAttack();
        }

        private void UpdateDefeated(float dt)
        {
            fadeTimer -= dt;
            float a = Mathf.Clamp01(fadeTimer / 1.6f);
            body.color = new Color(1f, 1f, 1f, a);
            SetBarVisible(false);
            if (fadeTimer > 0f) return;
            // Mờ hẳn: ẩn hình, nhưng chờ tiếng gục phát xong mới tắt object (tắt sớm sẽ cắt tiếng).
            body.enabled = false;
            if (sound == null || !sound.isPlaying) gameObject.SetActive(false);
        }

        private void PlaySfx(AudioClip clip, float volume = 1f)
        {
            if (clip != null && sound != null) sound.PlayOneShot(clip, volume * config.sfxVolume);
        }

        // ---------------------------------------------------------------- chọn và chạy đòn
        private Attack ChooseAttack()
        {
            float horizontal = player != null ? Mathf.Abs(player.transform.position.x - transform.position.x) : 99f;
            float wThrust = horizontal <= config.thrustMaxRange ? config.thrustWeight : 0f;
            float wSlash = config.slashWeight;
            float wRain = config.rainWeight;
            // Đòn cận chiến chỉ dùng khi người chơi đã vào đủ tầm: đâm khi sát, lao khi ở tầm trung.
            float wDash = horizontal >= config.dashMinRange && horizontal <= config.dashMaxRange ? config.dashWeight : 0f;
            if (lastAttack == Attack.Thrust) wThrust = 0f;
            if (lastAttack == Attack.Slash) wSlash = 0f;
            if (lastAttack == Attack.Rain) wRain = 0f;
            if (lastAttack == Attack.Dash) wDash = 0f;

            float total = wThrust + wSlash + wRain + wDash;
            if (total <= 0f) return Attack.Slash;
            float r = Random.value * total;
            if ((r -= wThrust) < 0f) return Attack.Thrust;
            if ((r -= wSlash) < 0f) return Attack.Slash;
            if ((r -= wDash) < 0f) return Attack.Dash;
            return Attack.Rain;
        }

        private void StartAttack(Attack next)
        {
            attack = next;
            lastAttack = next;
            state = State.Attacking;
            clock = 0f;
            lastFrame = -1;
            thrustHit = false;
            dashHit = false;
            dashTarget = transform.position;
            FacePlayer();
            thrustAim = Forward;
            dashVelocity = Forward * config.dashSpeed;   // dự phòng nếu chưa kịp khoá hướng
            lockedAim = Forward * 1f;
            ShowFrame(ClipOf(next), 0);
        }

        private void EndAttack()
        {
            state = State.Resting;
            restTimer = config.restTime + Random.Range(-config.restVariance, config.restVariance);
            if (restTimer < 0.2f) restTimer = 0.2f;
            clock = 0f;
        }

        private void OnFrame(int frame)
        {
            switch (attack)
            {
                case Attack.Thrust:
                    if (frame == config.thrustSoundFrame) PlaySfx(config.thrustSound);
                    if (frame == config.thrustGatherFrame && HasFrames(tridentFall))
                        lance = WaterLance.Gather(tridentFall.frames, body.transform, config.thrustGripHeight, config.thrustWidth);
                    if (frame == config.thrustLockFrame) LockThrust();
                    if (frame == config.thrustFireFrame && lance != null) lance.Stab(thrustAim, config.thrustReach);
                    break;
                case Attack.Slash:
                    if (frame == config.slashSoundFrame) PlaySfx(config.slashSound);
                    if (frame == config.slashLockFrame) LockAim();
                    if (frame == config.slashFireFrame) FireWave();
                    break;
                case Attack.Rain:
                    if (frame == config.castSoundFrame) PlaySfx(config.castSound);
                    if (frame == config.rainCastFrame) SummonRain();
                    break;
                case Attack.Dash:
                    if (frame == config.dashSoundFrame) PlaySfx(config.dashSound);
                    if (frame == config.dashLockFrame) LockDash();
                    break;
            }
        }

        // Khoá điểm đến của cú lao tại frame dashLockFrame: người chơi còn thời gian của đoạn lấy đà để đổi chỗ.
        private void LockDash()
        {
            if (player == null) return;
            Vector2 p = player.transform.position;
            float x = Mathf.Clamp(p.x, arenaLeft, arenaRight);
            // Hạ/nâng boss sao cho thân (tâm sprite) ngang tầm người chơi.
            float y = Mathf.Clamp(p.y - bodyHome.y + config.dashAimYOffset, floorY, floorY + config.dashMaxLift);
            dashTarget = new Vector2(x, y);

            // Vận tốc bơi: tới đúng điểm khoá vào cuối cửa sổ lao, nhưng không chậm hơn dashSpeed. Không bơi ngược hướng đang nhìn.
            Vector2 delta = dashTarget - (Vector2)transform.position;
            float duration = Mathf.Max(0.1f, (config.dashMoveTo - config.dashMoveFrom + 1) / dash.fps);
            float speed = Mathf.Max(config.dashSpeed, delta.magnitude / duration);
            bool behind = Mathf.Sign(delta.x) != (facingRight ? 1f : -1f);
            dashVelocity = behind || delta.sqrMagnitude < 0.0001f ? Forward * config.dashSpeed : delta.normalized * speed;
        }

        // Khoá hướng đâm vào người chơi. Boss chỉ quay mặt lại được tới lúc này; không đâm ngược ra sau hay dốc quá thrustMaxAngle.
        private void LockThrust()
        {
            FacePlayer();
            Vector2 to = player != null ? (Vector2)player.transform.position - ThrustOrigin : Forward;
            float angle = Mathf.Atan2(to.y, Mathf.Max(0.01f, Mathf.Abs(to.x))) * Mathf.Rad2Deg;
            angle = Mathf.Clamp(angle, -config.thrustMaxAngle, config.thrustMaxAngle) * Mathf.Deg2Rad;
            thrustAim = new Vector2(Forward.x * Mathf.Cos(angle), Mathf.Sin(angle));
        }

        private Vector2 ThrustOrigin => body.transform.position + body.transform.up * config.thrustGripHeight;

        // Vùng trúng: dải thẳng từ tay cầm tới mũi đinh ba nước.
        private bool CheckThrust()
        {
            Vector2 center = ThrustOrigin + thrustAim * (config.thrustReach * 0.5f);
            float angle = Mathf.Atan2(thrustAim.y, thrustAim.x) * Mathf.Rad2Deg;
            return BossFx.HitPlayerInBox(center, new Vector2(config.thrustReach, config.thrustWidth), config.thrustDamage, angle);
        }

        private void LockAim()
        {
            Vector2 origin = SlashOrigin();
            Vector2 aim = player != null ? (Vector2)player.transform.position - origin : Forward;
            if (aim.sqrMagnitude < 0.01f) aim = Forward;
            // Không bắn ngược ra sau lưng boss.
            if (Mathf.Sign(aim.x) != (facingRight ? 1f : -1f)) aim = new Vector2(Forward.x, aim.y * 0.3f);
            lockedAim = aim.normalized;
        }

        private static bool HasFrames(Clip clip) => clip != null && clip.frames != null && clip.frames.Length > 0;

        private void FireWave()
        {
            if (lockedAim.sqrMagnitude < 0.01f) lockedAim = Forward;
            bool animated = HasFrames(wave);
            SlashWave.Fire(animated ? wave.frames : new[] { waveSprite }, animated ? wave.fps : 1f, SlashOrigin(), lockedAim, config.slashSpeed, config.slashRange, config.slashRadius, config.slashDamage);
        }

        // Mưa đinh ba: lần lượt từng cây, mỗi cây có vòng cảnh báo bám theo người chơi rồi mới khoá sát lúc rơi.
        // Chạy độc lập với trạng thái của boss để các cây còn rơi tiếp dù boss đã thu chiêu.
        private void SummonRain()
        {
            rainRemaining = config.rainCount;
            rainTimer = 0f;   // cây đầu gọi ngay
        }

        // Chỗ đinh ba sẽ cắm: vị trí người chơi, cộng phần đón đầu theo hướng đang bơi trong thời gian khoá + rơi.
        private float RainAim()
        {
            if (player == null) return (arenaLeft + arenaRight) * 0.5f;
            float lead = 0f;
            if (playerBody != null)
                lead = playerBody.linearVelocity.x * (config.rainLockTime + config.rainFall) * config.rainLead;
            lead = Mathf.Clamp(lead, -config.rainMaxLead, config.rainMaxLead);
            return Mathf.Clamp(player.transform.position.x + lead, arenaLeft, arenaRight);
        }

        private void UpdateRain(float dt)
        {
            if (rainRemaining <= 0) return;
            rainTimer -= dt;
            if (rainTimer > 0f) return;

            bool animated = HasFrames(tridentFall);
            TridentStrike.Fire(animated ? tridentFall.frames : new[] { tridentSprite }, animated ? tridentFall.fps : 1f, RainAim, floorY,
                config.rainWarn, config.rainLockTime, config.rainTrackSpeed, config.rainFall,
                config.rainSpawnHeight, config.rainWidth, config.rainHeight, config.rainDamage, config.rainLinger,
                sound, config.rainImpactSound, config.sfxVolume);
            rainRemaining--;
            rainTimer = config.rainInterval;
        }

        // ---------------------------------------------------------------- hiển thị
        private Vector2 Forward => new Vector2(facingRight ? 1f : -1f, 0f);

        private Vector2 SlashOrigin()
        {
            float dir = facingRight ? 1f : -1f;
            return (Vector2)transform.position + new Vector2(config.slashOrigin.x * dir, config.slashOrigin.y);
        }

        private Clip ClipOf(Attack a) =>
            a == Attack.Thrust ? thrust : a == Attack.Slash ? slash : a == Attack.Dash ? dash : cast;

        private void FacePlayer()
        {
            if (player == null) return;
            facingRight = player.transform.position.x > transform.position.x;
            body.flipX = facingRight;
        }

        private void PlayClip(Clip clip, bool loop)
        {
            if (clip.frames == null || clip.frames.Length == 0) return;
            clock += Time.deltaTime;
            int frame = (int)(clock * clip.fps);
            ShowFrame(clip, loop ? frame % clip.frames.Length : Mathf.Min(frame, clip.frames.Length - 1));
        }

        private void ShowFrame(Clip clip, int frame)
        {
            if (clip == null || clip.frames == null || clip.frames.Length == 0) return;
            body.sprite = clip.frames[Mathf.Clamp(frame, 0, clip.frames.Length - 1)];
        }

        private void UpdateVisuals(float dt)
        {
            if (state != State.Defeated)
            {
                if (flashTimer > 0f) flashTimer -= dt;
                body.color = flashTimer > 0f ? new Color(1f, 0.6f, 0.6f) : Color.white;
            }
            float bob = Mathf.Sin(Time.time * config.bobSpeed) * config.bobAmplitude;
            body.transform.localPosition = bodyHome + new Vector3(0f, bob, 0f);

            // Đòn đâm: cả người nghiêng theo hướng đâm để cây đinh ba trên tay thẳng hàng với đinh ba nước, xong đòn thì thẳng lại.
            bool leaning = state == State.Attacking && attack == Attack.Thrust && lastFrame >= config.thrustLockFrame && lastFrame <= config.thrustHitTo + 2;
            float tilt = leaning ? Vector2.SignedAngle(Forward, thrustAim) : 0f;
            bodyTilt = Mathf.MoveTowards(bodyTilt, tilt, 200f * dt);
            body.transform.localRotation = Quaternion.Euler(0f, 0f, bodyTilt);

            if (barBack == null) return;
            float t = Mathf.Clamp01(health / config.maxHealth);
            float w = config.barWidth;
            barFill.transform.localScale = new Vector3(w * t, 0.22f, 1f);
            barFill.transform.localPosition = new Vector3(-w * (1f - t) * 0.5f, config.barHeight, 0f);
            barBack.transform.localPosition = new Vector3(0f, config.barHeight, 0f);
            barBack.transform.localScale = new Vector3(w + 0.12f, 0.34f, 1f);
        }

        private void BuildHealthBar()
        {
            barBack = MakeBarPart("BarBack", new Color(0.05f, 0.05f, 0.08f, 0.85f), 20);
            barFill = MakeBarPart("BarFill", new Color(0.85f, 0.2f, 0.25f, 1f), 21);
            SetBarVisible(false);
        }

        private SpriteRenderer MakeBarPart(string partName, Color color, int order)
        {
            var go = new GameObject(partName);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = BossFx.White;
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }

        private void SetBarVisible(bool visible)
        {
            visible &= showWorldBar;
            if (barBack != null) barBack.enabled = visible;
            if (barFill != null) barFill.enabled = visible;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // Debug: đòn sắp tới, vẽ vùng trúng của đòn đâm.
        private void OnDrawGizmosSelected()
        {
            if (config == null) return;
            Gizmos.color = Color.red;
            float dir = facingRight ? 1f : -1f;
            Vector3 c = (body != null ? body.transform.position : transform.position) + new Vector3(dir * config.thrustReach * 0.5f, 0f, 0f);
            Gizmos.DrawWireCube(c, new Vector3(config.thrustReach, config.thrustWidth, 0f));
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(new Vector3((arenaLeft + arenaRight) * 0.5f, floorY + 0.5f, 0f), new Vector3(arenaRight - arenaLeft, 1f, 0f));
        }
#endif
    }
}
