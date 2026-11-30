using UnityEngine.UIElements;

namespace Sanmon.SurvivorDemo
{
    public sealed partial class Arena
    {
        /// <summary> 图鉴开启时始终冻结对局, 关闭后返回进入时的菜单. </summary>
        public bool IsCodexOpen => _codex != null && _codex.IsOpen;

        private CodexScreen _codex;

        /// <summary> 仅从主菜单或暂停/结算菜单进入图鉴. </summary>
        public void OpenCodex()
        {
            if (!_initialized || IsCodexOpen || IsLeaderboardOpen || _isSettingsOpen || (!IsInMainMenu && !IsPaused && !HasEnded)) return;
            _codex.Open();
            ApplyTimeScale();
            RefreshHud(true);
        }

        public void CloseCodex()
        {
            if (!IsCodexOpen) return;
            _codex.Hide();
            ApplyTimeScale();
            RefreshHud(true);
        }

        private void BuildCodex(VisualElement root)
        {
            _codex = new CodexScreen(root, this, CloseCodex);
        }
    }
}
