using Invasion.Player;
using TMPro;
using UnityEngine;

namespace Invasion.World
{
    /// <summary>
    /// UI-BASE-01: nhân viên trạm đi lang thang trong một vùng của phòng (nhìn chéo từ trên), thỉnh thoảng dừng nghỉ.
    /// Thứ tự vẽ đổi theo độ sâu (<see cref="StationDepth"/>). Bấm E để nói chuyện:
    /// NPC dừng lại, quay về phía người chơi và hiện bong bóng thoại (lần lượt từng câu trong lines).
    /// Hoạt ảnh bằng cách đổi sprite (walkFrames / idleFrames, vẽ quay sang phải).
    /// </summary>
    public class StationNpc : InteractableBase
    {
        [SerializeField] private string displayName = "Kỹ sư";
        [TextArea(1, 3)]
        [SerializeField] private string[] lines = { "Chào đội trưởng!" };

        [Header("Đi lại")]
        [Tooltip("Vùng đi lang thang, tính so với chỗ đặt ban đầu (x, y = góc dưới trái; w, h = kích thước).")]
        [SerializeField] private Rect wanderArea = new Rect(-2f, -1f, 4f, 2f);
        [SerializeField] private float walkSpeed = 1.3f;
        [Tooltip("Giây đứng nghỉ ở mỗi mốc (ngẫu nhiên trong khoảng).")]
        [SerializeField] private Vector2 pauseRange = new Vector2(1.5f, 4f);

        [Header("Hoạt ảnh")]
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private Sprite[] walkFrames;
        [SerializeField] private Sprite[] idleFrames;
        [Tooltip("Đi xuống: nhìn trực diện. Đi lên: nhìn sau lưng.")]
        [SerializeField] private Sprite[] walkDownFrames;
        [SerializeField] private Sprite[] idleDownFrames;
        [SerializeField] private Sprite[] walkUpFrames;
        [SerializeField] private Sprite[] idleUpFrames;
        [SerializeField] private float walkFps = 8f;
        [SerializeField] private float idleFps = 4f;

        [Header("Bong bóng thoại")]
        [SerializeField] private GameObject bubble;
        [SerializeField] private SpriteRenderer bubbleBack;
        [SerializeField] private TMP_Text bubbleText;
        [SerializeField] private float bubbleWidth = 4.2f;
        [SerializeField] private float bubbleTime = 4f;

        private Vector2 home;
        private Vector2 target;
        private SpriteRenderer[] bubbleRenderers;
        private Collider2D feetCollider;
        private int view; // 0 nghiêng, 1 trực diện, 2 sau lưng
        private float pauseTimer;
        private float frameClock;
        private bool walking;
        private int lineIndex;
        private float talkTimer;
        private Transform listener;

        public override string Prompt => $"[E] Nói chuyện với {displayName}";

        private void Start()
        {
            home = transform.localPosition;
            pauseTimer = Random.Range(pauseRange.x, pauseRange.y);
            target = NextTarget();
            if (bubble != null) bubbleRenderers = bubble.GetComponentsInChildren<SpriteRenderer>(true);
            lineIndex = Random.Range(0, Mathf.Max(1, lines.Length));
            if (bubble != null) bubble.SetActive(false);
        }

        public override void Interact(PlayerInteractor player)
        {
            if (lines == null || lines.Length == 0) return;
            listener = player.transform;
            Say(lines[lineIndex % lines.Length]);
            lineIndex++;
        }

        private void Say(string line)
        {
            talkTimer = bubbleTime;
            if (bubble == null || bubbleText == null) return;
            bubble.SetActive(true);
            bubbleText.text = line;
            Vector2 size = bubbleText.GetPreferredValues(line, bubbleWidth - 0.5f, 0f);
            float w = Mathf.Min(bubbleWidth, size.x + 0.5f);
            float h = size.y + 0.4f;
            bubbleText.rectTransform.sizeDelta = new Vector2(w - 0.5f, h);
            if (bubbleBack != null) bubbleBack.size = new Vector2(w, h);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            bool wasWalking = walking;

            if (talkTimer > 0f)
            {
                talkTimer -= dt;
                walking = false;
                if (listener != null)
                {
                    Face(listener.position.x - transform.position.x);
                    view = 0;
                }
                if (talkTimer <= 0f && bubble != null) bubble.SetActive(false);
            }
            else if (pauseTimer > 0f)
            {
                pauseTimer -= dt;
                walking = false;
            }
            else
            {
                Vector2 p = transform.localPosition;
                Vector2 d = target - p;
                float step = walkSpeed * dt;
                walking = true;
                Face(d.x);
                view = Mathf.Abs(d.y) > Mathf.Abs(d.x) * 1.2f ? (d.y < 0f ? 1 : 2) : 0;
                if (d.magnitude <= step)
                {
                    p = target;
                    target = NextTarget();
                    pauseTimer = Random.Range(pauseRange.x, pauseRange.y);
                }
                else p += d.normalized * step;
                transform.localPosition = p;
            }

            UpdateDepth();
            if (walking != wasWalking) frameClock = 0f;
            frameClock += dt;
            Animate();
        }

        private Vector2 NextTarget() =>
            home + new Vector2(Random.Range(wanderArea.xMin, wanderArea.xMax), Random.Range(wanderArea.yMin, wanderArea.yMax));

        // Chân NPC = đáy collider cứng ở chân; vẽ theo độ sâu, bong bóng thoại luôn trên cùng.
        private void UpdateDepth()
        {
            if (body == null) return;
            if (feetCollider == null)
                foreach (var c in GetComponents<Collider2D>())
                    if (!c.isTrigger) { feetCollider = c; break; }
            float feet = feetCollider != null ? feetCollider.bounds.min.y : body.bounds.min.y;
            body.sortingOrder = StationDepth.OrderAtWorld(feet);
            if (bubbleRenderers != null)
                for (int i = 0; i < bubbleRenderers.Length; i++) bubbleRenderers[i].sortingOrder = StationDepth.Overlay + i;
            if (bubbleText != null) bubbleText.GetComponent<Renderer>().sortingOrder = StationDepth.Overlay + 10;
        }

        private float lastDx;

        private void Face(float dx)
        {
            if (Mathf.Abs(dx) > 0.01f) lastDx = dx;
        }

        private void Animate()
        {
            if (body == null) return;
            Sprite[] frames = view switch
            {
                1 => walking ? walkDownFrames : idleDownFrames,
                2 => walking ? walkUpFrames : idleUpFrames,
                _ => walking ? walkFrames : idleFrames,
            };
            if (frames == null || frames.Length == 0) frames = walking ? walkFrames : idleFrames;
            if (frames == null || frames.Length == 0) return;
            int i = Mathf.FloorToInt(frameClock * (walking ? walkFps : idleFps)) % frames.Length;
            body.sprite = frames[i];
            if (view != 0) body.flipX = false;
            else if (lastDx != 0f) body.flipX = lastDx < 0f;
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Vector2 origin = Application.isPlaying ? home : (Vector2)transform.localPosition;
            Vector3 c = transform.parent != null ? transform.parent.TransformPoint(origin + wanderArea.center) : (Vector3)(origin + wanderArea.center);
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(c, wanderArea.size);
        }
#endif
    }
}
