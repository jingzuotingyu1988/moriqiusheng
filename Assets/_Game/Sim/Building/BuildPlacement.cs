// ============================================================
// 【域】Sim/Building   【锁】L1 未锁定
// 职责：建造位置规则。第一版只有一条：必须建在据点圆圈里。
// 规矩：纯 C#，不引用 UnityEngine；坐标用 x / z 两个 float 传进来。
// 以后要换成"矩形地块""多据点"，只加实现类，不动 BuildingSystem。
// ============================================================
namespace Game.Sim.Building
{
    public interface IBuildPlacement
    {
        bool CanPlace(float x, float z);
    }

    /// 任何地方都能建（关掉限制时用）
    public class AnyPlacement : IBuildPlacement
    {
        public bool CanPlace(float x, float z) { return true; }
    }

    /// 圆形据点范围
    public class CirclePlacement : IBuildPlacement
    {
        public float CenterX;
        public float CenterZ;
        public float Radius;

        public CirclePlacement(float centerX, float centerZ, float radius)
        {
            CenterX = centerX;
            CenterZ = centerZ;
            Radius = radius;
        }

        public bool CanPlace(float x, float z)
        {
            float dx = x - CenterX;
            float dz = z - CenterZ;
            return dx * dx + dz * dz <= Radius * Radius;
        }
    }
}
