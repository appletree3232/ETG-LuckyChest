using HarmonyLib;
using Dungeonator;
using UnityEngine;

namespace LuckyChest.Patches
{
    /// <summary>
    /// 将所有宝箱替换为游戏自带的组合箱预制体 (Synergy_Chest)。
    /// 覆盖全部宝箱创建路径：
    /// 
    /// 1. GetTargetChestPrefab → 地牢生成 + 房间清理奖励
    /// 2. Chest.Spawn           → 运行时动态生成（命令行等）
    /// 3. ConfigureOnPlacement  → 预放置宝箱（隐藏房间、打靶房、真理箱等）
    /// 
    /// 品质沿用原版组合箱红色路径的生成逻辑，不做额外修改。

    /// </summary>
    [HarmonyPatch]
    public static class ChestReplacePatch
    {
        private static Chest _synergyChestPrefab;

        private static Chest GetSynergyChestPrefab()
        {
            if (_synergyChestPrefab == null && GameManager.HasInstance &&
                GameManager.Instance.RewardManager != null)
            {
                _synergyChestPrefab = GameManager.Instance.RewardManager.Synergy_Chest;
            }
            return _synergyChestPrefab;
        }

        /// <summary>
        /// 对替换后的组合箱进行统一设置。
        /// </summary>
        private static void SetupReplacedChest(Chest chest)
        {
            if (chest == null) return;
            // 禁用引线
            chest.PreventFuse = true;
        }

        // ──────────────────────────────────────────────
        // 路径 1: Hook GetTargetChestPrefab
        // 覆盖 GenerationSpawnRewardChestAt + SpawnInternal
        // ──────────────────────────────────────────────
        [HarmonyPatch(typeof(RewardManager), "GetTargetChestPrefab")]
        [HarmonyPostfix]
        public static void GetTargetChestPrefab_Postfix(RewardManager __instance, ref Chest __result)
        {
            if (!Plugin.IsEnabled) return;
            if (__instance.Synergy_Chest != null)
            {
                __result = __instance.Synergy_Chest;
            }
        }

        // ──────────────────────────────────────────────
        // 路径 2: Hook Chest.Spawn (运行时生成)
        // ──────────────────────────────────────────────
        [HarmonyPatch(typeof(Chest), "Spawn", typeof(Chest), typeof(Vector3), typeof(RoomHandler), typeof(bool))]
        [HarmonyPrefix]
        public static void Spawn_Prefix(ref Chest chestPrefab)
        {
            if (!Plugin.IsEnabled) return;
            if (chestPrefab == null) return;
            if (chestPrefab.lootTable != null && chestPrefab.lootTable.CompletesSynergy) return;
            if (chestPrefab.IsRainbowChest) return;

            Chest synergy = GetSynergyChestPrefab();
            if (synergy != null)
            {
                chestPrefab = synergy;
            }
        }

        [HarmonyPatch(typeof(Chest), "Spawn", typeof(Chest), typeof(Vector3), typeof(RoomHandler), typeof(bool))]
        [HarmonyPostfix]
        public static void Spawn_Postfix(Chest __result)
        {
            if (!Plugin.IsEnabled) return;
            SetupReplacedChest(__result);
        }

        // ──────────────────────────────────────────────
        // 路径 3: Hook Chest.ConfigureOnPlacement (预放置宝箱)
        // 覆盖隐藏房间、打靶游戏、真理箱等。
        // ──────────────────────────────────────────────
        [HarmonyPatch(typeof(Chest), nameof(Chest.ConfigureOnPlacement))]
        [HarmonyPrefix]
        public static bool ConfigureOnPlacement_Prefix(Chest __instance, RoomHandler room)
        {
            if (!Plugin.IsEnabled) return true;
            // 已经是组合箱 → 只做设置，正常执行原方法
            if (__instance.lootTable != null && __instance.lootTable.CompletesSynergy)
            {
                SetupReplacedChest(__instance);
                return true;
            }
            // 彩虹箱保留
            if (__instance.IsRainbowChest) return true;


            Chest synergyPrefab = GetSynergyChestPrefab();
            if (synergyPrefab == null) return true;

            // 记录原始信息
            Vector3 pos = __instance.transform.position;
            bool wasTruthChest = __instance.IsTruthChest;
            bool wasRatChest = __instance.ChestIdentifier == Chest.SpecialChestIdentifier.RAT;

            // 销毁原箱
            Object.Destroy(__instance.gameObject);

            // 用组合箱预制体重建
            GameObject newObj = Object.Instantiate(synergyPrefab.gameObject, pos, Quaternion.identity);
            Chest newChest = newObj.GetComponent<Chest>();
            if (newChest != null)
            {
                // 递归调用 ConfigureOnPlacement（CompletesSynergy=true 会直接通过）
                newChest.ConfigureOnPlacement(room);

                // 手动注册为可互动对象
                room.RegisterInteractable(newChest);

                // 真理箱/老鼠箱替换后：强制解锁
                if (wasTruthChest || wasRatChest)
                {
                    newChest.ForceUnlock();
                }

                SetupReplacedChest(newChest);
            }

            return false;
        }

        // ──────────────────────────────────────────────
        // 额外保障: Hook GenerationSpawnRewardChestAt 的 Postfix
        // 确保通过此路径生成的箱子也禁用引线
        // ──────────────────────────────────────────────
        [HarmonyPatch(typeof(RewardManager), nameof(RewardManager.GenerationSpawnRewardChestAt))]
        [HarmonyPostfix]
        public static void GenerationSpawnRewardChestAt_Postfix(Chest __result)
        {
            if (!Plugin.IsEnabled) return;
            SetupReplacedChest(__result);
        }
    }
}
