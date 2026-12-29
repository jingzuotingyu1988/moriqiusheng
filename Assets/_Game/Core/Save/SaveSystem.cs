// ============================================================
// 【域】Core/Save   【锁】L1 未锁定
// 职责：存档读写 + 版本迁移链。单机本地文件，不联网。
// 规矩：改数据结构必须在 Migrate() 里补一段，不许直接改老字段含义。
// ============================================================
using System;
using System.Collections.Generic;
using UnityEngine;
using Game.Core.Events;

namespace Game.Core.Save
{
    public class SaveSystem
    {
        public int Slot = 1;

        string FilePath(int slot)
        {
            return System.IO.Path.Combine(Application.persistentDataPath, "save_" + slot + ".json");
        }

        public bool HasSave()
        {
            return System.IO.File.Exists(FilePath(Slot));
        }

        // ---- v38：三个存档槽 ----

        public const int SlotCount = 3;

        public bool HasSave(int slot)
        {
            return System.IO.File.Exists(FilePath(slot));
        }

        public bool Save(SaveData data, int slot)
        {
            int old = Slot;
            Slot = slot;
            bool ok = Save(data);
            Slot = old;
            return ok;
        }

        public SaveData Load(int slot)
        {
            int old = Slot;
            Slot = slot;
            SaveData d = Load();
            Slot = old;
            return d;
        }

        /// 只看一眼存档头（读档界面的摘要用），不改任何运行状态
        public SaveData Peek(int slot)
        {
            string path = FilePath(slot);
            if (!System.IO.File.Exists(path)) return null;
            try
            {
                string json = System.IO.File.ReadAllText(path);
                return string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<SaveData>(json);
            }
            catch (Exception)
            {
                return null;
            }
        }

        public bool Save(SaveData data)
        {
            if (data == null) return false;
            try
            {
                data.Version = SaveData.CurrentVersion;
                string json = JsonUtility.ToJson(data, true);
                System.IO.File.WriteAllText(FilePath(Slot), json);
                Debug.Log("[Save] 已保存 -> " + FilePath(Slot));
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError("[Save] 保存失败：" + e.Message);
                return false;
            }
        }

        public SaveData Load()
        {
            string path = FilePath(Slot);
            if (!System.IO.File.Exists(path)) return new SaveData();

            try
            {
                string json = System.IO.File.ReadAllText(path);
                SaveData data = JsonUtility.FromJson<SaveData>(json);
                if (data == null) return new SaveData();
                data = Migrate(data);
                EventBus.Publish(new SaveLoadedEvent(data.Version));
                Debug.Log("[Save] 已读取，版本 " + data.Version);
                return data;
            }
            catch (Exception e)
            {
                Debug.LogError("[Save] 读档失败，已用新档代替：" + e.Message);
                return new SaveData();
            }
        }

        // ---- v0.66：存档导出 / 导入（手机换设备、平板手机互搬的兜底方案） ----

        /// 导出目录：沙盒里单独一个 exports 文件夹，玩家用数据线/文件管理器能拷走
        public string ExportDir
        {
            get { return System.IO.Path.Combine(Application.persistentDataPath, "exports"); }
        }

        /// 把当前槽复制成一份带时间戳的文件，返回它的完整路径（失败返回空串）
        public string ExportSave(int day, string tag)
        {
            try
            {
                string src = FilePath(Slot);
                if (!System.IO.File.Exists(src)) return "";
                if (!System.IO.Directory.Exists(ExportDir)) System.IO.Directory.CreateDirectory(ExportDir);
                string name = "save_slot" + Slot + "_day" + day + "_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss")
                              + (string.IsNullOrEmpty(tag) ? "" : "_" + tag) + ".json";
                string dst = System.IO.Path.Combine(ExportDir, name);
                System.IO.File.Copy(src, dst, true);
                return dst;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[存档] 导出失败：" + e.Message);
                return "";
            }
        }

        /// 导出目录里有哪些档（按文件名倒序 = 新的在前）
        public List<string> ListExports()
        {
            var list = new List<string>();
            try
            {
                if (!System.IO.Directory.Exists(ExportDir)) return list;
                var files = System.IO.Directory.GetFiles(ExportDir, "*.json");
                for (int i = 0; i < files.Length; i++) list.Add(System.IO.Path.GetFileName(files[i]));
                list.Sort();
                list.Reverse();
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[存档] 列导出失败：" + e.Message);
            }
            return list;
        }

        /// 把一个导出文件覆盖到当前槽（覆盖前先备份原档，怕点错）
        public bool ImportSave(string fileName)
        {
            try
            {
                string src = System.IO.Path.Combine(ExportDir, fileName);
                if (!System.IO.File.Exists(src)) return false;
                string dst = FilePath(Slot);
                if (System.IO.File.Exists(dst))
                    System.IO.File.Copy(dst, dst + ".bak", true);
                System.IO.File.Copy(src, dst, true);
                return true;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[存档] 导入失败：" + e.Message);
                return false;
            }
        }

        public void Delete()
        {
            string path = FilePath(Slot);
            if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
        }

        // 版本迁移链：老档 -> 新档。每次改结构加一段，写完一定要测老档能读。
        SaveData Migrate(SaveData d)
        {
            // v1 -> v2：建筑从"只有名字"升级成"带坐标"
            if (d.Version < 2)
            {
                if (d.Buildings != null && d.Buildings.Count > 0)
                {
                    if (d.BuildingList == null) d.BuildingList = new System.Collections.Generic.List<BuildingData>();
                    for (int i = 0; i < d.Buildings.Count; i++)
                        d.BuildingList.Add(new BuildingData { Id = d.Buildings[i], X = 0f, Z = 0f });
                }
                d.Buildings = new System.Collections.Generic.List<string>();
                d.Version = 2;
            }

            // v2 -> v3：加了血量
            if (d.Version < 3)
            {
                d.Health = 100f;
                d.Version = 3;
            }

            // v3 -> v4：加了 AI 自建物品表
            if (d.Version < 4)
            {
                if (d.AiItems == null) d.AiItems = new System.Collections.Generic.List<AiItemData>();
                d.Version = 4;
            }

            // v4 -> v5：建筑有等级了，老建筑的等级补 1
            if (d.Version < 5)
            {
                if (d.BuildingList != null)
                    for (int i = 0; i < d.BuildingList.Count; i++)
                        if (d.BuildingList[i] != null && d.BuildingList[i].Level < 1) d.BuildingList[i].Level = 1;
                d.Version = 5;
            }

            // v5 -> v6：手电。老档没这字段，按满电、关着处理
            if (d.Version < 6)
            {
                d.FlashlightOn = false;
                if (d.FlashlightCharge < 0f) d.FlashlightCharge = 100f;
                d.Version = 6;
            }

            // v6 -> v7：据点仓库。老档仓库是空的
            if (d.Version < 7)
            {
                if (d.Warehouse == null) d.Warehouse = new System.Collections.Generic.List<ItemStackData>();
                d.Version = 7;
            }

            // v7 -> v8：居民有技能与真岗位。老档把"生产/巡逻/内政"翻译成岗位 id，技能补 1.0
            if (d.Version < 8)
            {
                if (d.Residents != null)
                    for (int i = 0; i < d.Residents.Count; i++)
                    {
                        var r = d.Residents[i];
                        if (r == null) continue;
                        if (r.Skill <= 0f) r.Skill = 1f;

                        if (string.IsNullOrEmpty(r.Job)) r.Job = "idle";
                        else if (r.Job == "生产") r.Job = "gather";
                        else if (r.Job == "巡逻") r.Job = "guard";
                        else if (r.Job == "内政") r.Job = "cook";
                    }
                d.Version = 8;
            }

            // v8 -> v9：多区域。把老档里那一片地包成第一个区域
            if (d.Version < 9)
            {
                if (d.Regions == null) d.Regions = new System.Collections.Generic.List<RegionSaveData>();

                if (d.Regions.Count == 0)
                {
                    var first = new RegionSaveData();
                    first.RegionId = "";   // 运行时按 regions.json 第一个补上
                    first.Cleared = false;
                    if (d.BuildingList != null) first.BuildingList = d.BuildingList;
                    if (d.Residents != null) first.Residents = d.Residents;
                    if (d.Warehouse != null) first.Warehouse = d.Warehouse;
                    d.Regions.Add(first);
                }

                if (string.IsNullOrEmpty(d.CurrentRegionId)) d.CurrentRegionId = "";
                d.Version = 9;
            }

            // v9 -> v10：经济。老档补一笔启动金，居民等级补 1
            if (d.Version < 10)
            {
                if (d.Cash < 0) d.Cash = 30;
                if (d.Debt < 0) d.Debt = 0;
                if (d.ArrearsDays < 0) d.ArrearsDays = 0;
                if (d.MarketSoldKeys == null) d.MarketSoldKeys = new System.Collections.Generic.List<string>();
                if (d.MarketSoldCounts == null) d.MarketSoldCounts = new System.Collections.Generic.List<int>();
                if (d.MarketBoughtKeys == null) d.MarketBoughtKeys = new System.Collections.Generic.List<string>();
                if (d.MarketBoughtCounts == null) d.MarketBoughtCounts = new System.Collections.Generic.List<int>();

                if (d.Regions != null)
                    for (int i = 0; i < d.Regions.Count; i++)
                    {
                        var rs = d.Regions[i];
                        if (rs == null || rs.Residents == null) continue;
                        for (int k = 0; k < rs.Residents.Count; k++)
                        {
                            var r = rs.Residents[k];
                            if (r != null && r.Tier < 1) r.Tier = 1;
                        }
                    }
                d.Version = 10;
            }

            // v10 -> v11：工龄。老档所有人从 0 开始，不补历史
            if (d.Version < 11)
            {
                if (d.Regions != null)
                    for (int i = 0; i < d.Regions.Count; i++)
                    {
                        var rs = d.Regions[i];
                        if (rs == null || rs.Residents == null) continue;
                        for (int k = 0; k < rs.Residents.Count; k++)
                        {
                            var r = rs.Residents[k];
                            if (r != null && r.DaysWorked < 0) r.DaysWorked = 0;
                        }
                    }
                d.Version = 11;
            }

            // v11 -> v12：成长。老档所有人 1 级、0 经验、0 技能点、无天赋（进游戏按收编规则补抽）
            if (d.Version < 12)
            {
                if (d.Regions != null)
                    for (int i = 0; i < d.Regions.Count; i++)
                    {
                        var rs = d.Regions[i];
                        if (rs == null || rs.Residents == null) continue;
                        for (int k = 0; k < rs.Residents.Count; k++)
                        {
                            var r = rs.Residents[k];
                            if (r == null) continue;
                            if (r.Level < 1) r.Level = 1;
                            if (r.Exp < 0) r.Exp = 0;
                            if (r.SkillPoints < 0) r.SkillPoints = 0;
                            if (r.Learned == null) r.Learned = new System.Collections.Generic.List<string>();
                        }
                    }
                d.Version = 12;
            }

            // v12 -> v13：农田。老档所有建筑 FarmDay 补 -1（空着）
            if (d.Version < 13)
            {
                if (d.Regions != null)
                    for (int i = 0; i < d.Regions.Count; i++)
                    {
                        var rs = d.Regions[i];
                        if (rs == null || rs.BuildingList == null) continue;
                        for (int k = 0; k < rs.BuildingList.Count; k++)
                        {
                            var bd = rs.BuildingList[k];
                            if (bd != null && bd.FarmDay == 0) bd.FarmDay = -1;
                        }
                    }
                d.Version = 13;
            }

            // v13 -> v14：车间订单。老档所有建筑订单清空
            if (d.Version < 14)
            {
                if (d.Regions != null)
                    for (int i = 0; i < d.Regions.Count; i++)
                    {
                        var rs = d.Regions[i];
                        if (rs == null || rs.BuildingList == null) continue;
                        for (int k = 0; k < rs.BuildingList.Count; k++)
                        {
                            var bd = rs.BuildingList[k];
                            if (bd == null) continue;
                            if (bd.WorkRecipe == null) bd.WorkRecipe = "";
                            if (bd.WorkLeft < 0) bd.WorkLeft = 0;
                        }
                    }
                d.Version = 14;
            }

            // v14 -> v15：采集队。老档没有在外的队伍，补空列表
            if (d.Version < 15)
            {
                if (d.Regions != null)
                    for (int i = 0; i < d.Regions.Count; i++)
                    {
                        var rs = d.Regions[i];
                        if (rs != null && rs.Expeditions == null)
                            rs.Expeditions = new System.Collections.Generic.List<ExpeditionData>();
                    }
                d.Version = 15;
            }

            // v25 -> v26：货币尺度整体上调（月薪 3000–7500）。老档现金也 ×10，免得老档变穷光蛋
            if (d.Version < 26)
            {
                if (d.Cash > 0) d.Cash *= 10;
                if (d.Debt > 0) d.Debt *= 10;
                d.Version = 26;
            }

            // v15 -> v16：集市按区域分行情。老档卖货计数是 shop|item，统一补上第一片区域
            if (d.Version < 16)
            {
                if (d.MarketSoldKeys != null && d.MarketSoldCounts != null)
                {
                    int n = d.MarketSoldKeys.Count < d.MarketSoldCounts.Count
                        ? d.MarketSoldKeys.Count : d.MarketSoldCounts.Count;
                    string firstId = "region_1";
                    if (d.Regions != null && d.Regions.Count > 0 && d.Regions[0] != null &&
                        !string.IsNullOrEmpty(d.Regions[0].RegionId))
                        firstId = d.Regions[0].RegionId;

                    for (int i = 0; i < n; i++)
                    {
                        string k = d.MarketSoldKeys[i];
                        if (string.IsNullOrEmpty(k)) continue;
                        // 只有一段 | 的是老格式（没有区域）
                        if (k.IndexOf('|') == k.LastIndexOf('|')) d.MarketSoldKeys[i] = firstId + "|" + k;
                    }
                }
                d.Version = 16;
            }

            // v16 -> v17：围墙耐久。老档一律 -1（第一次日结按上限补齐，不额外扣）
            if (d.Version < 17)
            {
                if (d.Regions != null)
                    for (int i = 0; i < d.Regions.Count; i++)
                    {
                        var rs = d.Regions[i];
                        if (rs == null || rs.BuildingList == null) continue;
                        for (int k = 0; k < rs.BuildingList.Count; k++)
                        {
                            var bd = rs.BuildingList[k];
                            if (bd != null && bd.Durability <= 0f) bd.Durability = -1f;
                        }
                    }
                d.Version = 17;
            }

            // v17 -> v18：人心。老档一律 -1（读进去按起点 70 补，不惩罚老档）
            if (d.Version < 18)
            {
                if (d.Regions != null)
                    for (int i = 0; i < d.Regions.Count; i++)
                    {
                        var rs = d.Regions[i];
                        if (rs == null || rs.Residents == null) continue;
                        for (int k = 0; k < rs.Residents.Count; k++)
                            if (rs.Residents[k] != null) rs.Residents[k].Morale = -1f;
                    }
                d.Version = 18;
            }

            // v18 -> v19：背包等级 / 手推车。老档一律 Lv1、没车、没推出去
            if (d.Version < 19)
            {
                if (d.BagLevel < 1) d.BagLevel = 1;
                d.Version = 19;
            }

            // v19 -> v20：采集队的车。老档一辆车都没有，队伍全按步行算
            if (d.Version < 20)
            {
                if (d.VehiclesOwned == null) d.VehiclesOwned = new System.Collections.Generic.List<string>();
                d.Version = 20;
            }

            // v20 -> v21：车的耐久与修车排期。老档没记过耐久，第一次读进来按满里程补
            if (d.Version < 21)
            {
                if (d.VehicleStates == null) d.VehicleStates = new System.Collections.Generic.List<VehicleStateData>();
                d.Version = 21;
            }

            // v21 -> v22：耐久改成"里程表 + 各消耗件"，v21 的剩余公里作废（老档一律当新车，不坑人）
            if (d.Version < 22)
            {
                if (d.VehicleStates == null) d.VehicleStates = new System.Collections.Generic.List<VehicleStateData>();
                d.VehicleStates.Clear();
                d.ServiceJob = null;
                d.Version = 22;
            }

            // v22 -> v23：主线目标进度。老档没有这个字段，从第一条开始（不当作已完成，别白送进度）
            if (d.Version < 23)
            {
                if (d.GoalDoneIndex < 0) d.GoalDoneIndex = 0;
                d.Version = 23;
            }

            // v23 -> v24：死亡次数。老档按 0 算
            if (d.Version < 24)
            {
                if (d.DeathCount < 0) d.DeathCount = 0;
                d.Version = 24;
            }

            // v32 -> v33：今天买走的货（老档当没买过，进游戏各家满货）
            if (d.Version < 33)
            {
                if (d.MarketBoughtKeys == null) d.MarketBoughtKeys = new System.Collections.Generic.List<string>();
                if (d.MarketBoughtCounts == null) d.MarketBoughtCounts = new System.Collections.Generic.List<int>();
                d.Version = 33;
            }

            // v34 -> v35：搜刮点剩余次数（老档当没翻过，全是满的）
            if (d.Version < 35)
            {
                if (d.LootLeftKeys == null) d.LootLeftKeys = new System.Collections.Generic.List<string>();
                if (d.LootLeftCounts == null) d.LootLeftCounts = new System.Collections.Generic.List<int>();
                if (d.SpotsEmptied < 0) d.SpotsEmptied = 0;
                d.Version = 35;
            }

            if (d.Version < 36)
            {
                if (d.InteriorSpotIds == null) d.InteriorSpotIds = new System.Collections.Generic.List<string>();
                if (d.InteriorBits == null) d.InteriorBits = new System.Collections.Generic.List<string>();
                d.Version = 36;
            }

            // v36 -> v37：一天多长（老档一律按 30 分钟，跟 v36 的手感一致）
            if (d.Version < 37)
            {
                if (d.DayLengthMinutes <= 0) d.DayLengthMinutes = 30;
                d.Version = 37;
            }

            // v37 -> v38：新手引导（老档当已经看完，直接给 Done）
            if (d.Version < 38)
            {
                d.TutorialDone = true;
                d.TutorialStep = 5;
                d.TutorialWalked = 0f;
                d.Version = 38;
            }

            if (d.Version < 39)
            {
                d.CompanionHp = -1f;      // 老档没有同伴血，读档时按满血补
                d.Version = 39;
            }

            if (d.Version < 43)
            {
                // v1.0.7：老档没有市长
                if (d.Regions != null)
                    for (int i = 0; i < d.Regions.Count; i++)
                    {
                        var rs = d.Regions[i].Residents;
                        if (rs == null) continue;
                        for (int k = 0; k < rs.Count; k++) if (rs[k] != null) rs[k].IsMayor = false;
                    }
                d.Version = 43;
            }

            if (d.Version < 42)
            {
                // v1.0.6：老档没交过任何收购单
                if (d.DoneContracts == null) d.DoneContracts = new List<string>();
                else d.DoneContracts.Clear();
                d.Version = 42;
            }

            if (d.Version < 41)
            {
                // v1.0.5：老档没有放假/加薪记录
                if (d.Regions != null)
                    for (int i = 0; i < d.Regions.Count; i++)
                    {
                        var rs = d.Regions[i].Residents;
                        if (rs == null) continue;
                        for (int k = 0; k < rs.Count; k++)
                            if (rs[k] != null) { rs[k].RestDays = 0; rs[k].LastRaiseDay = -1; }
                    }
                d.Version = 41;
            }

            if (d.Version < 40)
            {
                // v1.0.4：老档的居民一律当没疲劳
                if (d.Regions != null)
                    for (int i = 0; i < d.Regions.Count; i++)
                    {
                        var rs = d.Regions[i].Residents;
                        if (rs == null) continue;
                        for (int k = 0; k < rs.Count; k++) if (rs[k] != null) rs[k].Fatigue = 0f;
                    }
                d.Version = 40;
            }

            // v33 -> v34：骨折 / 发烧（老档当没这两样伤，字段默认 0 就够）
            if (d.Version < 34) d.Version = 34;

            // v31 -> v32：撤离提示弹过没（老档按没弹过，进游戏若齐了会补弹一次）
            if (d.Version < 32)
            {
                d.Version = 32;
            }

            // v30 -> v31：路上惹的麻烦 / 车损（老档按 0）
            if (d.Version < 31)
            {
                if (d.RoadTrouble < 0) d.RoadTrouble = 0;
                if (d.RoadWear < 0) d.RoadWear = 0;
                d.Version = 31;
            }

            // v29 -> v30：路上抽中的事件。老档没有就当 0 号事件
            if (d.Version < 30)
            {
                if (d.RoadEvents == null) d.RoadEvents = new System.Collections.Generic.List<int>();
                d.Version = 30;
            }

            // v28 -> v29：撤离路上进度（老档没在路上）
            if (d.Version < 29)
            {
                if (d.RoadPickedOptions == null) d.RoadPickedOptions = new System.Collections.Generic.List<int>();
                d.Version = 29;
            }

            // v27 -> v28：撤离结算。老档按"没走"处理
            if (d.Version < 28)
            {
                if (d.EndingGrade == null) d.EndingGrade = "";
                d.Version = 28;
            }

            // v43 -> v44：前期占楼的家（老档默认没占，字段默认值就够）
            if (d.Version < 44)
            {
                if (d.Regions != null)
                    for (int i = 0; i < d.Regions.Count; i++)
                    {
                        var rs = d.Regions[i];
                        if (rs != null && rs.HomeCandidateId == null) rs.HomeCandidateId = "";
                    }
                d.Version = 44;
            }

            // v44 -> v45：楼体修复（老档默认全未修，空串/0 就够）
            if (d.Version < 45)
            {
                if (d.Regions != null)
                    for (int i = 0; i < d.Regions.Count; i++)
                    {
                        var rs = d.Regions[i];
                        if (rs == null) continue;
                        if (rs.HomeDoorTier == null) rs.HomeDoorTier = "";
                        if (rs.HomeWindowTier == null) rs.HomeWindowTier = "";
                        if (rs.HomeFloorTier == null) rs.HomeFloorTier = "";
                        if (rs.HomeLightTier == null) rs.HomeLightTier = "";
                        if (rs.HomeBedTier == null) rs.HomeBedTier = "";
                        if (rs.HomeRepairPart == null) rs.HomeRepairPart = "";
                        if (rs.HomeRepairTier == null) rs.HomeRepairTier = "";
                    }
                d.Version = 45;
            }

            // v45 -> v46：全修队列表（老档默认空队列）
            if (d.Version < 46)
            {
                if (d.Regions != null)
                    for (int i = 0; i < d.Regions.Count; i++)
                    {
                        var rs = d.Regions[i];
                        if (rs != null && rs.HomeRepairQueue == null)
                            rs.HomeRepairQueue = new System.Collections.Generic.List<string>();
                    }
                d.Version = 46;
            }

            // v46 -> v47：后期自建家类型（老档默认还没自建）
            if (d.Version < 47)
            {
                if (d.Regions != null)
                    for (int i = 0; i < d.Regions.Count; i++)
                    {
                        var rs = d.Regions[i];
                        if (rs != null && rs.HomeTypeId == null) rs.HomeTypeId = "";
                    }
                d.Version = 47;
            }

            if (d.Version < SaveData.CurrentVersion) d.Version = SaveData.CurrentVersion;
            return d;
        }
    }
}
