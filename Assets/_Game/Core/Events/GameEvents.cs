// ============================================================
// 【域】Core/Events   【锁】L1 未锁定
// 职责：全局事件定义。所有结构体事件集中在这里，禁止散落。
// ============================================================
using System.Collections.Generic;

namespace Game.Core.Events
{
    /// 逻辑心跳：所有"按游戏时间推进"的系统只订阅这个。
    public struct TickEvent
    {
        public float DeltaTime;
        public int Day;
        public float DayProgress;
        public bool IsNight;

        public TickEvent(float deltaTime, int day, float dayProgress, bool isNight)
        {
            DeltaTime = deltaTime; Day = day; DayProgress = dayProgress; IsNight = isNight;
        }
    }

    public struct DayStartedEvent
    {
        public int Day;
        public DayStartedEvent(int day) { Day = day; }
    }

    public struct SurvivalChangedEvent
    {
        public float Hunger, Thirst, Warmth, Stamina;
        public SurvivalChangedEvent(float hunger, float thirst, float warmth, float stamina)
        {
            Hunger = hunger; Thirst = thirst; Warmth = warmth; Stamina = stamina;
        }
    }

    /// 每日产出日报（Sim 只给 id 和数量，中文名由界面层翻译）
    public struct DayGainEvent
    {
        public List<KeyValuePair<string, int>> Items;
        public int IdleCount;

        public DayGainEvent(List<KeyValuePair<string, int>> items, int idleCount)
        {
            Items = items;
            IdleCount = idleCount;
        }
    }

    /// 手电状态变化（HUD 与灯光都听它）
    public struct FlashlightChangedEvent
    {
        public bool On; public float Charge;
        public FlashlightChangedEvent(bool on, float charge) { On = on; Charge = charge; }
    }

    public struct PlayerDiedEvent { }

    public struct ItemAddedEvent
    {
        public string ItemId; public int Count;
        public ItemAddedEvent(string itemId, int count) { ItemId = itemId; Count = count; }
    }

    public struct ItemRemovedEvent
    {
        public string ItemId; public int Count;
        public ItemRemovedEvent(string itemId, int count) { ItemId = itemId; Count = count; }
    }

    public struct BookUnlockedEvent
    {
        public string BookId; public string Modifier; public float Value;
        public BookUnlockedEvent(string bookId, string modifier, float value)
        { BookId = bookId; Modifier = modifier; Value = value; }
    }

    /// 血量变化（受伤 / 治疗）
    public struct HealthChangedEvent
    {
        public readonly float Health;
        public readonly float Max;

        public HealthChangedEvent(float health, float max)
        {
            Health = health;
            Max = max;
        }
    }

    public struct RegionClearedEvent { }

    /// 换区域了（表现层收到就重建场地）
    public struct RegionChangedEvent
    {
        public string RegionId;
        public RegionChangedEvent(string regionId) { RegionId = regionId; }
    }

    /// 据点建筑列表变了（新建、读档、新游戏）。表现层收到就整体重建一遍。
    public struct BaseChangedEvent { }

    /// v0.79：任意地方要出声就发这个（音效播放在 Core/Audio/SfxPlayer）
    public struct SfxCueEvent
    {
        public Game.Core.Audio.SfxId Id;
        public float Volume;

        public SfxCueEvent(Game.Core.Audio.SfxId id) { Id = id; Volume = 1f; }
        public SfxCueEvent(Game.Core.Audio.SfxId id, float volume) { Id = id; Volume = volume; }
    }

    /// 任意提示文字，界面左下角消息条会显示
    public struct ToastEvent
    {
        public string Text;
        public ToastEvent(string text) { Text = text; }
    }

    public struct CompanionSaidEvent
    {
        public string Text;
        public CompanionSaidEvent(string text) { Text = text; }
    }

    public struct SaveLoadedEvent
    {
        public int Version;
        public SaveLoadedEvent(int version) { Version = version; }
    }

    /// v38：复活。位置用三个 float 带（Sim 层不许引用 UnityEngine）
    public struct PlayerRespawnEvent
    {
        public float X, Y, Z;
        public PlayerRespawnEvent(float x, float y, float z) { X = x; Y = y; Z = z; }
    }
}
