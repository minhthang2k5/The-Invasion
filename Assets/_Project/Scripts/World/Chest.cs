using System;
using System.Collections;
using System.Collections.Generic;
using Invasion.Core;
using Invasion.Data;
using Invasion.Player;
using UnityEngine;

namespace Invasion.World
{
    /// <summary>
    /// MEC-02 / GDD 4.11: rương. E để mở → vật phẩm bay ra nằm trước rương, người chơi nhặt từng món (ItemPickup).
    /// Không nhét thẳng vào túi để luật "túi đầy thì vật phẩm nằm lại" chỉ nằm ở một chỗ.
    /// Lưu: flag id = đã mở; mỗi món có flag "{id}_item{i}" khi đã nhặt. Tải lại game: rương vẫn mở,
    /// món chưa nhặt nằm lại đúng chỗ → không bao giờ mất vật phẩm.
    /// </summary>
    public class Chest : InteractableBase
    {
        [Serializable]
        public class Entry
        {
            public ItemConfig item;
            [Min(1)] public int count = 1;
        }

        [Tooltip("Id duy nhất, vd \"chest_b1_01_a\".")]
        [SerializeField] private string id = "chest";
        [Tooltip("Món cố định (vd nhật ký, vật phẩm nhiệm vụ).")]
        [SerializeField] private List<Entry> contents = new List<Entry>();
        [Tooltip("Tùy chọn: thêm món ngẫu nhiên. Tung theo seed của id nên tải lại game vẫn ra đúng các món cũ.")]
        [SerializeField] private LootTable lootTable;
        [SerializeField] private ItemPickup pickupPrefab;

        [Header("Hình & tiếng")]
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private Sprite closedSprite;
        [SerializeField] private Sprite openSprite;
        [Tooltip("Tùy chọn: đèn/hiệu ứng bật khi rương đã mở.")]
        [SerializeField] private Behaviour openEffect;
        [Tooltip("Tiếng chốt + kẽo kẹt + nắp bật; nắp bật ở giây thứ lidDelay của tiếng này.")]
        [SerializeField] private AudioClip openSound;
        [Tooltip("Tiếng đồ văng ra.")]
        [SerializeField] private AudioClip lootSound;

        [Header("Nhịp mở (giây)")]
        [SerializeField] private float lidDelay = 0.55f;
        [SerializeField] private float ejectDelay = 0.15f;
        [Tooltip("Độ rung của rương trước khi bật nắp.")]
        [SerializeField] private float shake = 0.05f;

        [Header("Chỗ vật phẩm nằm (tính từ gốc rương)")]
        [SerializeField] private float dropHeight = 1.2f;
        [SerializeField] private float dropSpacing = 0.75f;

        private bool opened;

        public string Id => id;
        public bool IsOpened => opened;
        public override string Prompt => "[E] Mở rương";
        public override bool IsAvailable => !opened;

        private void Start()
        {
            opened = GameProgress.HasFlag(id);
            if (opened) SpawnContents(animate: false);
            UpdateVisual();
        }

        public override void Interact(PlayerInteractor player)
        {
            if (opened) return;
            opened = true;
            GameProgress.SetFlag(id);
            StartCoroutine(OpenSequence(player));
        }

        // Rung theo tiếng kẽo kẹt → nắp bật → đồ văng ra kèm tiếng của nó.
        private IEnumerator OpenSequence(PlayerInteractor player)
        {
            Play(openSound);
            Transform body = visual != null ? visual.transform : null;
            Vector3 home = body != null ? body.localPosition : Vector3.zero;
            for (float t = 0f; t < lidDelay; t += Time.deltaTime)
            {
                if (body != null) body.localPosition = home + Vector3.right * (Mathf.Sin(t * 55f) * shake * (t / lidDelay));
                yield return null;
            }
            if (body != null) body.localPosition = home;
            UpdateVisual();
            yield return new WaitForSeconds(ejectDelay);

            Play(lootSound);
            int spawned = SpawnContents(animate: true);
            if (spawned == 0) GameEvents.RaiseToast("Rương trống");
            // XP chỉ khi mở lần đầu: rương đã có flag thì không mở lại được.
            if (lootTable != null && lootTable.xp > 0)
            {
                var progression = player.GetComponent<PlayerProgression>();
                if (progression != null) progression.AddXp(lootTable.xp, transform.position);
            }
        }

        // Phát 2D: PlayClipAtPoint tính khoảng cách tới máy quay (z = -10) nên tiếng bị nhỏ hẳn.
        private static void Play(AudioClip clip)
        {
            if (clip == null) return;
            var source = new GameObject("ChestSound").AddComponent<AudioSource>();
            source.spatialBlend = 0f;
            source.volume = Settings.Volume(AudioChannel.Sfx);
            source.clip = clip;
            source.Play();
            Destroy(source.gameObject, clip.length + 0.1f);
        }

        private int SpawnContents(bool animate)
        {
            if (pickupPrefab == null)
            {
                Debug.LogWarning($"[Chest] {name}: chưa gán pickupPrefab.");
                return 0;
            }
            var items = Contents();
            int spawned = 0;
            float start = -(items.Count - 1) * dropSpacing * 0.5f;
            for (int i = 0; i < items.Count; i++)
            {
                string itemId = $"{id}_item{i}";
                if (GameProgress.HasFlag(itemId)) continue; // đã nhặt ở lần chơi trước
                Vector3 rest = transform.position + new Vector3(start + i * dropSpacing, dropHeight, 0f);
                Vector3? from = animate ? transform.position + Vector3.up * 0.5f : (Vector3?)null;
                if (ItemPickup.Spawn(pickupPrefab, items[i].item, items[i].count, rest, itemId, from) != null) spawned++;
            }
            return spawned;
        }

        /// <summary>Món cố định + kết quả tung lootTable (seed theo id → luôn ra cùng một danh sách, cùng thứ tự).</summary>
        private List<LootDrop> Contents()
        {
            var items = new List<LootDrop>();
            foreach (var entry in contents)
                if (entry != null && entry.item != null)
                    items.Add(new LootDrop { item = entry.item, count = entry.count });
            if (lootTable != null)
                lootTable.Roll(new System.Random(LootTable.StableSeed(id)), items);
            return items;
        }

        private void UpdateVisual()
        {
            if (visual != null)
            {
                var sprite = opened ? openSprite : closedSprite;
                if (sprite != null) visual.sprite = sprite;
            }
            if (openEffect != null) openEffect.enabled = opened;
        }
    }
}
