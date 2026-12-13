using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Invasion.UI
{
    /// <summary>UI-MENU-01: hộp hỏi lại trước thao tác mất dữ liệu (chơi mới đè bản lưu, về menu chính).</summary>
    public class ConfirmDialog : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text messageText;
        [SerializeField] private Button confirmButton;
        [SerializeField] private TMP_Text confirmLabel;
        [SerializeField] private Button cancelButton;

        private Action onConfirm;
        private GameObject returnFocus;

        public bool IsOpen => root.activeSelf;

        private void Awake()
        {
            root.SetActive(false);
            confirmButton.onClick.AddListener(Confirm);
            cancelButton.onClick.AddListener(Close);
        }

        public void Show(string title, string message, string confirmText, Action confirm)
        {
            titleText.text = title;
            messageText.text = message;
            confirmLabel.text = confirmText;
            onConfirm = confirm;
            returnFocus = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            root.SetActive(true);
            UIHelpers.Select(cancelButton); // mặc định nút an toàn
        }

        public void Close()
        {
            if (!IsOpen) return;
            root.SetActive(false);
            onConfirm = null;
            if (returnFocus != null) UIHelpers.Select(returnFocus);
        }

        private void Confirm()
        {
            var action = onConfirm;
            Close();
            action?.Invoke();
        }
    }
}
