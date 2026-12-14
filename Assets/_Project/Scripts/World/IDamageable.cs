using UnityEngine;

namespace Invasion.World
{
    // MEC-05: thứ gì trúng đạn/dao thì implement (bia tập, quái, boss).
    public interface IDamageable
    {
        void TakeDamage(float amount, Vector2 hitPoint);
    }

    // Mục tiêu có giáp: phân biệt dao với mọi thứ khác. Đạn/kỹ năng súng (kể cả súng làm thêm sau này)
    // cứ gọi TakeDamage như thường; chỉ dao gọi TakeMelee.
    public interface IMeleeTarget : IDamageable
    {
        void TakeMelee(float amount, Vector2 hitPoint);
    }

    // Thứ chỉ kỹ năng súng mới tác động được (tảng đá nứt). SharkShot gọi TakeSkill thay cho TakeDamage.
    public interface ISkillTarget : IDamageable
    {
        void TakeSkill(float amount, Vector2 hitPoint);
    }
}
