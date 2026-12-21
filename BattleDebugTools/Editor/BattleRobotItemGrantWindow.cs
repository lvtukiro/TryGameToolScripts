using Game;
using UnityEditor;
using UnityEngine;

namespace TryGame.BattleDebugTools.Editor
{
    /// <summary>手动准备机器人出战物资。仅显示当前存档中的实例，保留选择时只记 UID。</summary>
    public sealed class BattleRobotItemGrantWindow : EditorWindow
    {
        private string selectedUid;
        private long generation;
        private string itemIdText = "6001";
        private string countText = "1";
        private string status;
        private MessageType statusType;
        private Vector2 scroll;

        // 从战斗工具菜单打开，也可从家园作弊工具直接定位一台机器人。
        [MenuItem("TryGame/战斗/给机器人添加道具")]
        public static void Open() => OpenFor(null);

        // 记住被点击的具体实例，不根据机器人型号或列表顺序猜测目标。
        internal static void OpenFor(string robotUid)
        {
            var window = GetWindow<BattleRobotItemGrantWindow>("机器人随身道具");
            window.minSize = new Vector2(420f, 350f);
            if (!string.IsNullOrEmpty(robotUid) && SaveRuntime.Instance != null)
            {
                window.generation = SaveRuntime.Instance.SessionGeneration;
                window.selectedUid = robotUid;
                window.status = null;
            }
            window.Show();
        }

        // 同步出战、读档以及装卸背包后变化的容量。
        private void OnInspectorUpdate() => Repaint();

        // 关闭存档或进入战局后，不保留旧会话的添加按钮。
        private void OnGUI()
        {
            EditorGUILayout.LabelField("出战前添加随身道具", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("按物品表 ID 添加到所选机器人的空格。会随当前存档一起保存，建议使用测试档。", MessageType.Info);
            if (!BattleRobotItemGrantCommand.TryGetRuntime(out var runtime, out string reason))
            {
                EditorGUILayout.HelpBox(reason, MessageType.Warning);
                return;
            }
            using (var view = new EditorGUILayout.ScrollViewScope(scroll))
            {
                scroll = view.scrollPosition;
                var robot = DrawRobotPicker(runtime);
                if (robot == null) return;
                EditorGUILayout.Space(6f);
                EditorGUI.BeginChangeCheck();
                itemIdText = EditorGUILayout.TextField("物品 ID", itemIdText);
                countText = EditorGUILayout.TextField("每次添加数量", countText);
                if (EditorGUI.EndChangeCheck()) status = null;

                int.TryParse(itemIdText, out int itemId);
                if (!BattleRobotItemGrantCommand.TryResolveItem(itemId, out var item, out reason) ||
                    !BattleRobotConfigCatalog.TryLoad(out var catalog, out reason))
                {
                    EditorGUILayout.HelpBox(reason, MessageType.Warning);
                    return;
                }
                string name = string.IsNullOrEmpty(item.NameLanguageKey) ? null : Lang.Get(item.NameLanguageKey);
                if (string.IsNullOrWhiteSpace(name) || name == item.NameLanguageKey) name = $"物品 {itemId}";
                bool boardItem = item.ItemType == ItemRuntimeType.BattleSupply &&
                    TryGameConfigProvider.GetItem(itemId)?.BoardActionId > 0;
                EditorGUILayout.LabelField("物品名称", boardItem ? name : name + "（未配置棋盘使用行为）");
                if (!int.TryParse(countText, out int count) || count <= 0)
                {
                    EditorGUILayout.HelpBox("数量必须是大于 0 的整数。", MessageType.Warning);
                    return;
                }

                EditorGUILayout.Space(8f);
                EditorGUILayout.LabelField("点击目标容器添加", EditorStyles.boldLabel);
                DrawContainer(runtime.Current, robot, catalog, RobotContainerType.Backpack, itemId, count);
                DrawContainer(runtime.Current, robot, catalog, RobotContainerType.ChestRig, itemId, count);
                DrawContainer(runtime.Current, robot, catalog, RobotContainerType.InsuranceBox, itemId, count);
                if (!string.IsNullOrEmpty(status)) EditorGUILayout.HelpBox(status, statusType);
            }
        }

        // 只有一台时默认选中，多台同型号也按槽位和 UID 区分。目标失效后要求重新选择。
        private BattleRobotInstanceSaveData DrawRobotPicker(SaveRuntime runtime)
        {
            var robots = runtime.Current.robotRoster.robots;
            if (generation != runtime.SessionGeneration)
            {
                generation = runtime.SessionGeneration;
                selectedUid = robots.Count == 1 ? robots[0]?.uid : null;
                status = null;
            }
            if (robots.Count == 0)
            {
                EditorGUILayout.HelpBox("当前没有机器人，请先在备战间生产一台。", MessageType.Info);
                return null;
            }

            var labels = new string[robots.Count + 1];
            labels[0] = "请选择机器人";
            int index = 0;
            for (int i = 0; i < robots.Count; i++)
            {
                var robot = robots[i];
                if (robot == null) continue;
                labels[i + 1] = $"槽位 {robot.rosterSlotId}   {robot.customName}   型号 {robot.robotId}" +
                    (robot.repairWorkRemaining > 0d ? "（损毁）" : "");
                if (robot.uid == selectedUid) index = i + 1;
            }
            int choice = EditorGUILayout.Popup("目标机器人", index, labels);
            var selected = choice > 0 ? robots[choice - 1] : null;
            if (selectedUid != selected?.uid) status = null;
            selectedUid = selected?.uid;
            if (selected != null)
                EditorGUILayout.SelectableLabel(selectedUid, EditorStyles.miniLabel,
                    GUILayout.Height(EditorGUIUtility.singleLineHeight));
            return selected;
        }

        // 逐个容器展示可写空位。按钮只提交一次，空位不足时整批禁用。
        private void DrawContainer(SaveData save, BattleRobotInstanceSaveData robot,
            IBattleRobotConfigCatalog catalog, RobotContainerType type, int itemId, int count)
        {
            bool available = BattleRobotItemGrantCommand.TryGetSpace(save, robot, type, catalog,
                out int capacity, out var free, out string error);
            string info = !available ? error : $"空格 {free.Count} / {capacity}" +
                (free.Count < count ? "（空间不足）" : "");
            using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField(info, EditorStyles.wordWrappedMiniLabel);
                using (new EditorGUI.DisabledScope(!available || free.Count < count))
                {
                    string label = BattleRobotItemGrantCommand.ContainerName(type);
                    if (!GUILayout.Button("添加到" + label, GUILayout.Width(128f), GUILayout.Height(25f))) return;
                    bool success = BattleRobotItemGrantCommand.TryGrant(generation, selectedUid, type,
                        itemId, count, out status);
                    statusType = success ? MessageType.Info : MessageType.Error;
                    if (success && GUIWndBattlePreparationMain.instance.isOpened)
                        GUIWndBattlePreparationMain.instance.RefreshAfterMutation();
                }
            }
        }
    }
}
