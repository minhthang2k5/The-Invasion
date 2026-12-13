using UnityEngine;

namespace Invasion.World
{
    // ENT-OXY-01: hình "trai ngậm bóng khí". Sẵn sàng (mở, có bóng khí và vòng xanh) -> nạp (bóng vỡ, khép)
    // -> đang hồi (vỏ hé dần theo đúng thời gian hồi) -> hồi xong (bật mở) -> sẵn sàng (GDD 8.5).
    [RequireComponent(typeof(OxygenPoint))]
    public class OxygenPointVisual : MonoBehaviour
    {
        private enum Clip { Ready, Use, Grow, Open }

        [SerializeField] private SpriteRenderer body;
        [SerializeField] private SpriteRenderer ring;
        [SerializeField] private Sprite[] ready;
        [SerializeField] private Sprite[] use;
        [Tooltip("Vỏ mở dần, từ khép tới gần mở hết.")]
        [SerializeField] private Sprite[] grow;
        [SerializeField] private Sprite[] open;
        [SerializeField] private Sprite[] ringReady;

        private OxygenPoint point;
        private Clip clip;
        private float time, ringTime;
        private bool wasReady = true;

        private void Awake() => point = GetComponent<OxygenPoint>();

        private void Update()
        {
            bool isReady = point.IsReady;
            if (isReady != wasReady)
            {
                clip = isReady ? Clip.Open : Clip.Use;
                time = 0f;
                wasReady = isReady;
            }
            time += Time.deltaTime; // pause (timeScale = 0) thì đứng hình
            ringTime += Time.deltaTime;

            switch (clip)
            {
                case Clip.Ready: body.sprite = Loop(ready, time, 9f); break;
                case Clip.Grow:
                    body.sprite = grow[Mathf.Clamp(Mathf.FloorToInt(point.Recharge01 * grow.Length), 0, grow.Length - 1)];
                    break;
                case Clip.Use: Once(use, 12f, Clip.Grow); break;
                case Clip.Open: Once(open, 12f, Clip.Ready); break;
            }

            ring.enabled = isReady; // vòng chỉ hiện khi dùng được
            if (isReady) ring.sprite = Loop(ringReady, ringTime, 8f);
        }

        private static Sprite Loop(Sprite[] frames, float t, float fps) => frames[(int)(t * fps) % frames.Length];

        private void Once(Sprite[] frames, float fps, Clip next)
        {
            int i = (int)(time * fps);
            if (i < frames.Length) body.sprite = frames[i];
            else
            {
                clip = next;
                time = 0f;
            }
        }
    }
}
