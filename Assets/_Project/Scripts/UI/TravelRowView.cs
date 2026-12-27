using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Invasion.UI
{
    // UI-TRAVEL-01: một dòng nơi đến trong TravelScreen.
    public class TravelRowView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text subtitle;
        [SerializeField] private TMP_Text status;
        [SerializeField] private Color openColor = new Color(1f, 0.85f, 0.35f);
        [SerializeField] private Color lockedColor = new Color(0.62f, 0.7f, 0.8f);

        public event Action Clicked;
        public Button Button => button;

        private void Awake() => button.onClick.AddListener(() => Clicked?.Invoke());

        public void Show(string name, string detail, string state, bool unlocked)
        {
            title.text = name;
            subtitle.text = detail;
            status.text = state;
            status.color = unlocked ? openColor : lockedColor;
            group.alpha = unlocked ? 1f : 0.55f;
        }
    }
}
