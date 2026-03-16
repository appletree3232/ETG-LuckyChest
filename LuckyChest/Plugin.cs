using BepInEx;
using HarmonyLib;

namespace LuckyChest
{
    [BepInPlugin("silstrom.luckychest", "LuckyChest", "1.0.0")]
    public class Plugin : BaseUnityPlugin
    {
        /// <summary>
        /// 全局开关，控制台输入 luckychest on/off 切换。
        /// 所有 Patch 在执行前检查此标志。
        /// </summary>
        public static bool IsEnabled = false;

        private void Awake()
        {
            var harmony = new Harmony("silstrom.luckychest");
            harmony.PatchAll();
            // Logger.LogInfo("LuckyChest 已加载：所有宝箱将变为组合箱，且结果永远为红色！");
        }

        private void Start()
        {
            // 注册控制台命令：luckychest on/off
            ETGModConsole.Log("LuckyChest v1.0.0 Initialized");
            ETGModConsole.Commands.AddUnit("luckychest", (args) =>
            {
                if (args.Length > 0)
                {
                    string cmd = args[0].ToLower();
                    if (cmd == "on")
                    {
                        IsEnabled = true;
                        ETGModConsole.Log("<color=#00FF00>LuckyChest Enabled</color> - All chests will become random synergy chests");
                    }
                    else if (cmd == "off")
                    {
                        IsEnabled = false;
                        ETGModConsole.Log("<color=#FF0000>LuckyChest Disabled</color> - Chests return to normal");
                    }
                    else
                    {
                        ETGModConsole.Log("Usage: luckychest <on|off>");
                    }
                }
                else
                {
                    string status = IsEnabled ? "<color=#00FF00>Enabled</color>" : "<color=#FF0000>Disabled</color>";
                    ETGModConsole.Log($"LuckyChest current status: {status}");
                    ETGModConsole.Log("Usage: luckychest <on|off>");
                }
            });
        }
    }
}
