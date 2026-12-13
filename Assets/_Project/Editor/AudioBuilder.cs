using Invasion.Data;
using Invasion.Player;
using UnityEditor;
using UnityEngine;

namespace Invasion.EditorTools
{
    /// <summary>Gắn tiếng súng, dao cơ bản, dash và trúng đòn vào asset và Player.prefab.</summary>
    public static class AudioBuilder
    {
        private const string SfxDir = "Assets/_Project/Audio/SFX";
        private const string PlayerPath = "Assets/_Project/Prefabs/Player.prefab";

        [MenuItem("Invasion/Âm thanh/Gắn tiếng người chơi")]
        public static void Build()
        {
            var fire = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxDir + "/gun_basic_fire.wav");
            var dash = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxDir + "/player_dash.wav");

            var gun = AssetDatabase.LoadAssetAtPath<WeaponConfig>("Assets/_Project/Data/Weapons/GunBasic.asset");
            gun.useSound = fire;
            gun.hitSound = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxDir + "/gun_basic_hit.wav");
            gun.reloadSound = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxDir + "/gun_basic_reload.wav");
            EditorUtility.SetDirty(gun);
            var knife = AssetDatabase.LoadAssetAtPath<WeaponConfig>("Assets/_Project/Data/Weapons/KnifeBasic.asset");
            knife.useSound = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxDir + "/knife_basic_swing.wav");
            EditorUtility.SetDirty(knife);
            AssetDatabase.SaveAssets();

            GameObject root = PrefabUtility.LoadPrefabContents(PlayerPath);
            var audio = root.GetComponent<PlayerAudio>();
            if (audio == null) audio = root.AddComponent<PlayerAudio>(); // tự thêm AudioSource
            var source = root.GetComponent<AudioSource>();
            source.playOnAwake = false;
            var serialized = new SerializedObject(audio);
            serialized.FindProperty("dashSound").objectReferenceValue = dash;
            serialized.FindProperty("hurtSound").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<AudioClip>(SfxDir + "/player_hurt.wav");
            serialized.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, PlayerPath);
            PrefabUtility.UnloadPrefabContents(root);
            Debug.Log("[AudioBuilder] Đã gắn tiếng người chơi.");
        }
    }
}
