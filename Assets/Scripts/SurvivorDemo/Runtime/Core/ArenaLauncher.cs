using System.Collections;
using Sanmon.GameDevTools;
using UnityEngine;

namespace Sanmon.SurvivorDemo
{
    [UnityEngine.Scripting.APIUpdating.MovedFrom(true, "Sanmon.SurvivorDemo", null, "SurvivorArenaLauncher")]
    public class ArenaLauncher : MonoBehaviour
    {
        public string fontAsset = "Font/AliPuHui";

        [Header("主菜单背景")]
        public MenuBackground menuBackground = MenuBackground.Scene;
        public Color menuBackgroundColor = new(0.047f, 0.106f, 0.145f, 1);

        private IEnumerator Start()
        {
            Configuration configuration = null;
            yield return Configuration.LoadAsync(value => configuration = value);
            var font = Resources.Load<Font>(fontAsset);
            GameDevToolsController.Instance.RegisterFont(font.name, font);
            DemoLog.Info($"[资源] 字体加载成功：{font.name}", this);
            var arena = GetComponent<Arena>();
            if (arena == null) arena = gameObject.AddComponent<Arena>();
            arena.ConfigureMenuBackground(menuBackground, menuBackgroundColor);
            arena.Initialize(font, configuration);
        }

        private void OnValidate()
        {
            if (!Application.isPlaying) return;

            var arena = GetComponent<Arena>();
            if (arena != null) arena.ConfigureMenuBackground(menuBackground, menuBackgroundColor);
        }
    }
}
