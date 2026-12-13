using System;
using UnityEngine;
using UnityEngine.UI;

namespace Invasion.UI
{
    /// <summary>UI-MENU-01: màn chỉ để đọc (Điều khiển, Danh đề) với nút Quay lại.</summary>
    public class InfoPanel : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private Button backButton;

        public event Action Closed;
        public bool IsOpen => root.activeSelf;

        private void Awake()
        {
            root.SetActive(false);
            backButton.onClick.AddListener(Close);
        }

        public void Open()
        {
            root.SetActive(true);
            UIHelpers.Select(backButton);
        }

        public void Close()
        {
            if (!IsOpen) return;
            root.SetActive(false);
            Closed?.Invoke();
        }
    }
}
