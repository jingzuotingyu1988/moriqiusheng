// ============================================================
// 【域】Core/Audio   【锁】新建区，未锁定（v0.79）
// 职责：游戏里所有声音的"名字"。只加不改——删一个要同步 SfxBank 和所有调用处。
// 规矩：不许在这里写参数（频率/时长属于 SfxBank），这里只管枚举。
// 说明：全部声音都是代码算出来的，不下载、不带素材文件，省得为几个音效扯版权。
// ============================================================
namespace Game.Core.Audio
{
    public enum SfxId
    {
        Button = 0,   // 按钮
        Pickup,       // 捡到东西
        Build,        // 盖好一处
        Chop,         // 砍 / 挥
        Gun,          // 开枪
        Hurt,         // 受伤
        Door,         // 开门进楼
        Spawn,        // 夜里出兵
        Hunger,       // 饿 / 渴警告
        Death         // 死亡
    }

    public enum WaveKind
    {
        Sine = 0,
        Square,
        Saw,
        Noise
    }
}
