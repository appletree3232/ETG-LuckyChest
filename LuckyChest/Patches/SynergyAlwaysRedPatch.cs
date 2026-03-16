using HarmonyLib;

namespace LuckyChest.Patches
{
    /// <summary>
    /// 强制组合箱的结果永远为红色（随机物品），跳过蓝色（组合匹配）。
    /// 
    /// 原理：HandleSynergyGambleChest 中通过 RewardManager.AnyPlayerHasItemInSynergyContainingOtherItem
    /// 来判断是否匹配成功（蓝色）。我们让它永远返回 false，
    /// 组合箱打开后永远走 "fail" 路径（红色动画），掉落完全随机的物品。
    /// </summary>
    [HarmonyPatch]
    public static class SynergyAlwaysRedPatch
    {
        /// <summary>
        /// Hook RewardManager.AnyPlayerHasItemInSynergyContainingOtherItem
        /// 强制返回 false → 组合箱永远"失败"（红色 = 随机物品）
        /// </summary>
        [HarmonyPatch(typeof(RewardManager), nameof(RewardManager.AnyPlayerHasItemInSynergyContainingOtherItem))]
        [HarmonyPrefix]
        public static bool AnyPlayerHasItem_Prefix(ref bool __result)
        {
            if (!Plugin.IsEnabled) return true; // 关闭时走原始逻辑
            __result = false;
            return false; // 跳过原方法
        }
    }
}
