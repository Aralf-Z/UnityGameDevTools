using UnityEngine;

namespace Sanmon.SurvivorDemo
{
    public sealed partial class Arena
    {
        private GameObject _menuBackdrop;
        private Camera _menuBackgroundCamera;
        private bool _showingMenuBackdrop;
        private bool _gameCameraWasEnabled;

        private void BuildMenuBackdrop()
        {
            _menuBackdrop = new GameObject("Survivor Menu Closeup");
            _menuBackdrop.transform.SetParent(_world, false);
            // 独立布景远离战斗区域, 主菜单构图不受玩家位置和敌人状态影响.
            _menuBackdrop.transform.localPosition = new Vector3(200, 0, 200);
            BuildMenuScenery(_menuBackdrop.transform);
            var cameraObject = new GameObject("Survivor Menu Camera") { tag = "MainCamera" };
            cameraObject.transform.SetParent(_menuBackdrop.transform, false);
            cameraObject.transform.localPosition = new Vector3(7, 4.3f, -9);
            var focus = _menuBackdrop.transform.TransformPoint(new Vector3(-2, 1.1f, 0));
            cameraObject.transform.LookAt(focus);
            _menuBackgroundCamera = cameraObject.AddComponent<Camera>();
            _menuBackgroundCamera.fieldOfView = 38;
            _menuBackgroundCamera.nearClipPlane = 0.1f;
            _menuBackgroundCamera.farClipPlane = 50;
            _menuBackgroundCamera.clearFlags = CameraClearFlags.SolidColor;
            _menuBackgroundCamera.backgroundColor = Palette.Shadow;
            _menuBackgroundCamera.targetDisplay = _camera.targetDisplay;
            _menuBackgroundCamera.depth = _camera.depth + 1;
            _menuBackgroundCamera.enabled = false;
            _menuBackdrop.SetActive(false);
        }

        private void BuildMenuScenery(Transform parent)
        {
            Shape("Closeup Floor", PrimitiveType.Cube, parent, new Vector3(0, -0.15f, 0), new Vector3(24, 0.3f, 24), Palette.Floor);
            for (var coordinate = -8; coordinate <= 8; coordinate += 4)
            {
                Shape("Closeup Grid X", PrimitiveType.Cube, parent, new Vector3(coordinate, 0.006f, 0), new Vector3(0.025f, 0.012f, 24), Palette.Grid);
                Shape("Closeup Grid Z", PrimitiveType.Cube, parent, new Vector3(0, 0.006f, coordinate), new Vector3(24, 0.012f, 0.025f), Palette.Grid);
            }
            Shape("Closeup Player Marker", PrimitiveType.Cylinder, parent, new Vector3(3, 0.03f, 0), new Vector3(2.1f, 0.03f, 2.1f), Palette.Player);
            var player = _enemyVisuals.CreatePlayer(parent).transform;
            player.localPosition = new Vector3(3, 0, 0);
            player.localScale *= 1.4f;
            player.localRotation = Quaternion.Euler(0, 155, 0);
            Shape("Closeup Pillar", PrimitiveType.Cylinder, parent, new Vector3(5, 2, 4), new Vector3(2.2f, 2, 2.2f), Palette.Violet);
            Shape("Closeup Pillar Left", PrimitiveType.Cylinder, parent, new Vector3(-5, 1.5f, 3), new Vector3(1.8f, 1.5f, 1.8f), Palette.Violet);
            Shape("Closeup Block", PrimitiveType.Cube, parent, new Vector3(-4, 0.8f, -1), new Vector3(1.6f, 1.6f, 1.6f), Palette.Tank);
            var enemyRoot = new GameObject("Closeup Enemy Piece").transform;
            enemyRoot.SetParent(parent, false);
            enemyRoot.localPosition = new Vector3(-1, 0, 4);
            var enemy = _enemyVisuals.Create(enemyRoot);
            var definition = System.Array.Find(_enemyCatalog.enemies, item => item.archetype == "Warrior") ?? _enemyCatalog.enemies[0];
            _enemyVisuals.Apply(enemy, definition, EnemyVisuals.ModelScale(definition, 0.5f));
            enemy.transform.localRotation = Quaternion.Euler(0, 155, 0);
        }

        private void RefreshMenuBackdrop()
        {
            if (_menuBackdrop == null || _camera == null) return;

            var visible = IsInMainMenu && MenuBackground == MenuBackground.Scene;
            if (visible == _showingMenuBackdrop) return;

            if (visible)
            {
                _gameCameraWasEnabled = _camera.enabled;
                _camera.enabled = false;
            }
            else _camera.enabled = _gameCameraWasEnabled;
            _menuBackdrop.SetActive(visible);
            _menuBackgroundCamera.enabled = visible;
            _showingMenuBackdrop = visible;
        }

        private void ReleaseMenuBackdrop()
        {
            if (!_showingMenuBackdrop) return;

            if (_camera != null) _camera.enabled = _gameCameraWasEnabled;
            if (_menuBackgroundCamera != null) _menuBackgroundCamera.enabled = false;
            _showingMenuBackdrop = false;
        }
    }
}
