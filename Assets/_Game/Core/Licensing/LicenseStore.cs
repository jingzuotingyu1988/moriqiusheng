// ============================================================
// 【域】Core/Licensing   【锁】新建区，未锁定（v0.72 激活状态）
// 职责：记住这台机器激活了没、绑了哪几台设备、什么时候到期。存在 phone 里一个 json。
// 规矩：只读写 license.json；破解防线不在这里，别把关键玩法逻辑挂在这上（只挡启动）。
// ============================================================
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Game.Core.Licensing
{
    [Serializable]
    public class LicenseFile
    {
        public string Code = "";
        public List<string> Devices = new List<string>();
        public int ActivatedDay;
        public int ExpireDay;      // 0 = 永久
    }

    public static class LicenseStore
    {
        static LicenseFile _data;
        static string _msg = "";

        /// <summary>上一次操作结果（界面显示用）。</summary>
        public static string LastMessage { get { return _msg; } }

        public static string Path
        {
            get { return System.IO.Path.Combine(Application.persistentDataPath, "license.json"); }
        }

        public static LicenseFile Data
        {
            get
            {
                if (_data == null) Load();
                return _data;
            }
        }

        public static void Load()
        {
            _data = new LicenseFile();
            try
            {
                if (File.Exists(Path))
                {
                    string json = File.ReadAllText(Path);
                    var d = JsonUtility.FromJson<LicenseFile>(json);
                    if (d != null) _data = d;
                }
            }
            catch (Exception e) { Debug.LogError("[License] 读不了：" + e.Message); }
            if (_data.Devices == null) _data.Devices = new List<string>();
        }

        public static bool Save()
        {
            try
            {
                File.WriteAllText(Path, JsonUtility.ToJson(_data, true));
                return true;
            }
            catch (Exception e) { Debug.LogError("[License] 存不了：" + e.Message); return false; }
        }

        /// <summary>这台机器现在能不能玩。</summary>
        public static bool ActivatedOnThisDevice
        {
            get
            {
                var d = Data;
                if (string.IsNullOrEmpty(d.Code)) return false;
                var info = LicenseCode.Parse(d.Code);
                if (!info.Ok) return false;
                if (!d.Devices.Contains(DeviceId.Current)) return false;
                if (d.ExpireDay > 0 && Today() > d.ExpireDay) return false;
                return true;
            }
        }

        public static int DevicesUsed { get { return Data.Devices.Count; } }

        public static int DevicesAllowed
        {
            get
            {
                var info = LicenseCode.Parse(Data.Code);
                return info.Ok ? info.Devices : 0;
            }
        }

        public static int DaysLeft
        {
            get
            {
                var d = Data;
                if (d.ExpireDay <= 0) return -1;         // -1 = 永久 / 没激活
                int left = d.ExpireDay - Today();
                return left < 0 ? 0 : left;
            }
        }

        public static string StatusText
        {
            get
            {
                var d = Data;
                if (string.IsNullOrEmpty(d.Code)) return "未激活";
                var info = LicenseCode.Parse(d.Code);
                if (!info.Ok) return "激活码无效";
                if (!d.Devices.Contains(DeviceId.Current)) return "这台设备不在名额内（已绑 " + d.Devices.Count + "/" + info.Devices + "）";
                if (d.ExpireDay > 0 && Today() > d.ExpireDay) return "已过期 " + (Today() - d.ExpireDay) + " 天";
                return d.ExpireDay > 0 ? "已激活，还剩 " + DaysLeft + " 天" : "已激活（永久）";
            }
        }

        /// <summary>拿一个码来激活。返回一句话结果，成功/失败都往里写。</summary>
        public static string Activate(string code)
        {
            var info = LicenseCode.Parse(code);
            if (!info.Ok) { _msg = "激活码不对，照着一字一字对一遍"; return _msg; }

            string me = DeviceId.Current;
            var d = Data;

            if (!string.IsNullOrEmpty(d.Code) && d.Code == LicenseCode.Clean(code) && d.Devices.Contains(me))
            {
                _msg = "已经是激活状态了";
                return _msg;
            }

            // 换一个没绑过本机的新码：清掉旧码重来（旧设备名单不保留）
            bool isNewCode = d.Code != LicenseCode.Clean(code);
            if (isNewCode) { d.Devices.Clear(); d.Code = LicenseCode.Clean(code); }

            if (d.Devices.Contains(me))
            {
                _msg = "这台设备已经绑在这个码上了";
                return _msg;
            }

            if (d.Devices.Count >= info.Devices)
            {
                _msg = "这个码已经绑满 " + info.Devices + " 台设备（" + string.Join("、", d.Devices.ToArray()) + "）";
                return _msg;
            }

            d.Devices.Add(me);
            if (d.ActivatedDay == 0) d.ActivatedDay = Today();
            d.ExpireDay = info.Months <= 0 ? 0 : d.ActivatedDay + info.Months * 30;
            Save();

            _msg = "激活成功：本机 " + DeviceId.Pretty(me) + "，名额 " + d.Devices.Count + "/" + info.Devices
                 + (d.ExpireDay > 0 ? "，到期第 " + d.ExpireDay + " 天" : "，永久");
            return _msg;
        }

        /// <summary>把本机从名单里摘掉（换手机时用；摘掉后这台就玩不了）。</summary>
        public static string UnbindThis()
        {
            var d = Data;
            string me = DeviceId.Current;
            if (!d.Devices.Contains(me)) { _msg = "本机本来就没绑"; return _msg; }
            d.Devices.Remove(me);
            Save();
            _msg = "本机已解绑，名额剩 " + (DevicesAllowed - d.Devices.Count) + " 个";
            return _msg;
        }

        /// <summary>只读清一下：给测试用。</summary>
        public static void ResetForTest()
        {
            _data = new LicenseFile();
            _msg = "";
        }

        static int Today()
        {
            return (int)(DateTime.Now - new DateTime(2026, 1, 1)).TotalDays;
        }
    }
}
