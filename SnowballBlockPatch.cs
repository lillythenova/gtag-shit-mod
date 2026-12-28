using System;
using HarmonyLib;
using UnityEngine;

namespace ShitBucketMod
{
    /// <summary>
    /// Prevents Gorilla Tag from spawning or grabbing snowballs in any hand currently holding shit.
    /// Client-side only; purely suppresses local snowball pickup when a hand is already occupied.
    /// </summary>
    public static class SnowballBlockPatch
    {
        private static Harmony _harmony;

        public static void Apply()
        {
            if (_harmony != null) return;
            try
            {
                _harmony = new Harmony(Plugin.PluginGuid + ".snowballblock");

                PatchPrefix(typeof(SnowballMaker), "TryCreateSnowball", nameof(TryCreateSnowballPrefix));
                PatchPrefix(typeof(SnowballMaker), "PostTick", nameof(MakerPostTickPrefix));
                PatchPrefix(typeof(SnowballThrowable), "SetSnowballActiveLocal", nameof(SetSnowballActiveLocalPrefix));
                PatchPrefix(typeof(SnowballThrowable), "OnGrab", nameof(GrabZoneOnGrabPrefix));
                PatchPrefix(typeof(SnowballGrabZone), "OnGrab", nameof(GrabZoneOnGrabPrefix));

                if (Plugin.Log != null) Plugin.Log.LogInfo("[SnowballBlockPatch] Active — snowballs blocked while holding shit.");
            }
            catch (Exception ex)
            {
                if (Plugin.Log != null) Plugin.Log.LogWarning($"[SnowballBlockPatch] Could not apply some patches: {ex.Message}");
            }
        }

        public static void ClearActiveSnowballInHand(bool isLeft)
        {
            try
            {
                SnowballMaker maker = isLeft ? SnowballMaker.leftHandInstance : SnowballMaker.rightHandInstance;
                if (maker == null || maker.snowballs == null) return;

                for (int i = 0; i < maker.snowballs.Length; i++)
                {
                    SnowballThrowable sb = maker.snowballs[i];
                    if (sb != null && sb.gameObject.activeSelf)
                    {
                        sb.SetSnowballActiveLocal(false);
                    }
                }
            }
            catch (Exception) { }
        }

        private static void PatchPrefix(Type targetType, string methodName, string prefixMethodName)
        {
            var original = AccessTools.Method(targetType, methodName);
            var prefix = AccessTools.Method(typeof(SnowballBlockPatch), prefixMethodName);
            if (original != null && prefix != null)
            {
                _harmony.Patch(original, prefix: new HarmonyMethod(prefix));
            }
        }

        private static bool IsHoldingShitInHand(bool isLeft)
        {
            if (!Plugin.IsModActiveNow || HandGrabController.Instance == null) return false;
            return isLeft ? HandGrabController.Instance.IsHoldingLeft : HandGrabController.Instance.IsHoldingRight;
        }

        private static bool TryCreateSnowballPrefix(SnowballMaker __instance, out SnowballThrowable result, ref bool __result)
        {
            result = null;
            if (__instance != null && IsHoldingShitInHand(__instance.isLeftHand))
            {
                __result = false;
                return false;
            }
            return true;
        }

        private static bool MakerPostTickPrefix(SnowballMaker __instance)
        {
            if (__instance != null && IsHoldingShitInHand(__instance.isLeftHand))
            {
                return false;
            }
            return true;
        }

        private static bool SetSnowballActiveLocalPrefix(SnowballThrowable __instance, bool enabled)
        {
            if (enabled && __instance != null && IsHoldingShitInHand(__instance.isLeftHanded))
            {
                return false;
            }
            return true;
        }

        private static bool GrabZoneOnGrabPrefix(GameObject grabbingHand)
        {
            if (!Plugin.IsModActiveNow || HandGrabController.Instance == null) return true;
            if (grabbingHand == null) return true;

            bool isLeft = grabbingHand.name.IndexOf("left", StringComparison.OrdinalIgnoreCase) >= 0;
            bool isRight = grabbingHand.name.IndexOf("right", StringComparison.OrdinalIgnoreCase) >= 0;

            if (isLeft && HandGrabController.Instance.IsHoldingLeft) return false;
            if (isRight && HandGrabController.Instance.IsHoldingRight) return false;
            return true;
        }
    }
}
