using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Invasion.Core
{
    // MEC-06 / GDD 12.5: một slot lưu, JSON, có bản sao .bak để khôi phục khi file chính hỏng.
    [Serializable]
    public class SaveData
    {
        public int version = 3; // 2: thêm skillLevels. 3: trang bị + kho trạm. Bản lưu cũ vẫn đọc được (thiếu trường = mặc định).
        public string sceneName;
        public string checkpointId;
        public float bonusMaxOxygen;
        public int xp;                                           // tổng XP; cấp và điểm kỹ năng tính lại từ đây
        public int[] skillLevels = new int[0];                   // chỉ số = (int)SkillKind
        public List<string> flags = new List<string>();          // công tắc/cửa/rương/boss đã xử lý
        public List<ItemStack> items = new List<ItemStack>();
        public List<ItemStack> storage = new List<ItemStack>();  // kho đồ chung của các trạm (UI-BASE-01)
        public string equippedArmor;                             // rỗng = giáp khởi đầu
        public List<GearLevel> gear = new List<GearLevel>();     // bậc giáp/súng/đá đã nâng (MEC-08)
        public string gunSpecial;                                // id vật phẩm đặc biệt trong ô của súng, rỗng = ô trống
        public string armorSpecial;                              // như trên, ô của giáp
        public List<MapExplored> maps = new List<MapExplored>(); // phần bản đồ đã khám phá của từng khu (UI-MAP-01)
    }

    [Serializable]
    public class MapExplored
    {
        public string zone;
        public List<string> sections = new List<string>(); // id các mảng đã tới
    }

    [Serializable]
    public class GearLevel
    {
        public string id;
        public int level;
    }

    [Serializable]
    public class ItemStack
    {
        public string itemId;
        public int count;
        public int slot = -1; // ô trong túi đồ (-1 = ô trống đầu tiên); bản lưu cũ không có trường này vẫn đọc được
    }

    public static class SaveSystem
    {
        private const string FileName = "save.json";

        public static string SavePath => Path.Combine(Application.persistentDataPath, FileName);
        private static string TempPath => SavePath + ".tmp";
        private static string BackupPath => SavePath + ".bak";

        public static bool HasSave => File.Exists(SavePath) || File.Exists(BackupPath);

        /// <summary>Ghi file tạm rồi thay thế file chính (giữ bản cũ làm .bak). Trả về false nếu lỗi.</summary>
        public static bool Save(SaveData data)
        {
            try
            {
                File.WriteAllText(TempPath, JsonUtility.ToJson(data, true));
                if (File.Exists(SavePath))
                    File.Replace(TempPath, SavePath, BackupPath);
                else
                    File.Move(TempPath, SavePath);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveSystem] Lưu thất bại: {e}");
                GameEvents.RaiseToast("Lỗi lưu game – tiến độ có thể chưa được ghi", ToastKind.Warning);
                return false;
            }
        }

        /// <summary>Đọc file chính; nếu hỏng thì thử bản .bak. Không tự ghi đè file hỏng.</summary>
        public static bool TryLoad(out SaveData data)
        {
            if (TryRead(SavePath, out data)) return true;
            if (TryRead(BackupPath, out data))
            {
                Debug.LogWarning("[SaveSystem] File chính hỏng, đã dùng bản sao lưu.");
                return true;
            }
            data = null;
            return false;
        }

        public static void Delete()
        {
            foreach (var p in new[] { SavePath, BackupPath, TempPath })
                if (File.Exists(p)) File.Delete(p);
        }

        private static bool TryRead(string path, out SaveData data)
        {
            data = null;
            if (!File.Exists(path)) return false;
            try
            {
                data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                return data != null;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[SaveSystem] Không đọc được {path}: {e.Message}");
                return false;
            }
        }
    }
}
