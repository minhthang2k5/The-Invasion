using System;
using System.Collections.Generic;
using UnityEngine;

namespace Invasion.Data
{
    // ART: với mỗi frame bắn/chém của một bộ giáp: lớp tay đè lên vũ khí và chỗ đặt vũ khí.
    // File asset do menu Invasion/Giáp cơ bản sinh ra từ hand_poses.json, không sửa tay.
    public class HandPoseSet : ScriptableObject
    {
        [Serializable]
        public class Pose
        {
            public Sprite body;
            public Sprite arm;
            public WeaponKind kind;
            public Vector2 grip;
            public float angle;
            public float flash;
        }

        public Sprite muzzleFlash;
        public List<Pose> poses = new List<Pose>();
    }
}
