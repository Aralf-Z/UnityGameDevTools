using UnityEngine;

namespace Sanmon.SurvivorDemo
{
    internal static class DemoLog
    {
        /// <summary> 通过 Unity 日志入口写入编辑器 Console, Player 日志和游戏内开发工具. </summary>
        internal static void Info(string message, Object context = null)
        {
            Debug.Log(message, context);
        }
    }
}
