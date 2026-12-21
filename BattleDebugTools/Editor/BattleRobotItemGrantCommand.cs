using System.Collections.Generic;
using Game;
using UnityEditor;

namespace TryGame.BattleDebugTools.Editor
{
    /// <summary>出战前向指定机器人添加随身物品。只在编辑器中提供，每次点击提交一个完整批次。</summary>
    public static class BattleRobotItemGrantCommand
    {
        // 切区、存档切换、物品拖动或战局进行中不能改写局外携带栏。
        internal static bool TryGetRuntime(out SaveRuntime runtime, out string error)
        {
            runtime = SaveRuntime.Instance;
            error = "请先进入 Play Mode，载入存档并打开家园或备战间。";
            if (!EditorApplication.isPlaying || runtime == null || runtime.Current?.robotRoster?.robots == null)
                return false;
            error = "已出战。请先结束战局，回到家园或备战间再添加道具。";
            if (runtime.Current.battle?.activeRun != null) return false;

            var router = UIRouter.instance;
            error = "请恢复运行，回到家园或备战间主页并关闭游戏弹窗。";
            if (EditorApplication.isPaused || router.IsBusy || !string.IsNullOrEmpty(router.CurrentModalName) ||
                (router.CurrentPageName != nameof(GUIWndHomeMain) &&
                 router.CurrentPageName != nameof(GUIWndBattlePreparationMain)) ||
                GameplayGate.TryEnter(out _, out _) != GameplayAdvanceState.Running) return false;

            error = string.Empty;
            return true;
        }

        // 按物品表 ID 解析实例类型。纪念品有独立的生成记录，不能放在机器人随身容器中。
        internal static bool TryResolveItem(int itemId, out ItemRuntimeDefinition item, out string error)
        {
            item = default;
            error = "请输入大于 0 的物品 ID。";
            if (itemId <= 0 || !TryGameItemInstanceDefinitionResolver.Instance.TryGetDefinition(
                    itemId, out item, out error)) return false;
            if (item.InstanceKind == ItemInstanceKind.Standard ||
                item.InstanceKind == ItemInstanceKind.RobotEquipment) return true;

            error = "该物品不能放入机器人的随身容器。";
            return false;
        }

        // 界面与实际命令使用相同的容量规则。背包和胸挂取决于装备，保险箱取决于当前等级。
        internal static bool TryGetSpace(SaveData save, BattleRobotInstanceSaveData robot,
            RobotContainerType type, IBattleRobotConfigCatalog catalog, out int capacity,
            out List<int> free, out string error)
        {
            capacity = 0;
            free = null;
            error = "目标容器不存在或重复。";
            if (!BattleRobotItemLocationProjection.TryGetContainer(robot, type, out var container)) return false;
            if (!RobotContainerCapacityResolver.TryGetCapacity(save, robot, type,
                    TryGameItemInstanceDefinitionResolver.Instance, catalog, out capacity, out _, out error)) return false;
            if (capacity <= 0)
            {
                error = type == RobotContainerType.InsuranceBox ? "保险箱暂无容量。" : "未装备或没有可用容量。";
                return false;
            }
            free = RobotContainerCapacityResolver.FindFreeWritableCells(container.occupiedSlots, capacity, capacity);
            return true;
        }

        // 界面格号从 1 开始，存档仍使用原始格号。
        internal static string ContainerName(RobotContainerType type) => type switch
        {
            RobotContainerType.Backpack => "背包",
            RobotContainerType.ChestRig => "胸挂",
            RobotContainerType.InsuranceBox => "保险箱",
            _ => "未知容器"
        };

        // 按会话和 UID 重新找机器人，避免误用旧窗口的名册下标或同型号的另一台机器人。
        public static bool TryGrant(long sessionGeneration, string robotUid, RobotContainerType container,
            int itemId, int count, out string message)
        {
            if (!TryGetRuntime(out var runtime, out message)) return false;
            message = "存档已切换，请重新选择机器人。";
            if (!runtime.IsSessionGenerationCurrent(sessionGeneration)) return false;
            message = "数量必须是大于 0 的整数。";
            if (count <= 0) return false;

            var source = runtime.Current;
            long revision = runtime.MutationRevision;
            if (!TryResolveItem(itemId, out var item, out message) ||
                !BattleRobotConfigCatalog.TryLoad(out var catalog, out message) ||
                !BattleRobotRosterIndex.TryCreate(source.robotRoster, out var roster, out message)) return false;

            message = "未找到指定机器人，请重新选择。";
            if (string.IsNullOrWhiteSpace(robotUid) || !roster.TryGetRobot(robotUid, out var robot) ||
                !catalog.TryGetRobot(robot.robotId, out _)) return false;
            if (!TryGetSpace(source, robot, container, catalog, out _, out var free, out message)) return false;
            string label = ContainerName(container);
            if (free.Count < count)
            {
                message = $"{label}只有 {free.Count} 个空格，无法添加 {count} 件。";
                return false;
            }

            // 先在草稿中完成全部实例和位置登记。任一格失败时直接放弃整份草稿。
            var resolver = TryGameItemInstanceDefinitionResolver.Instance;
            if (!BattleRobotSaveDraft.TryCreate(source, out var draft, out message)) return false;
            var save = draft.Value;
            var references = BattleRobotItemLocationProjection.CreateAllReferences(save);
            if (!ItemMutationState.TryCreate(save.itemInstances, references, resolver, out var state, out message))
                return false;

            var cells = new List<int>(count);
            for (int i = 0; i < count; i++)
            {
                var location = BattleRobotItemLocationProjection.CreateContainerToken(robotUid, container, free[i]);
                if (!ItemInstanceCreationService.TryCreateAndPlace(state, sessionGeneration, resolver,
                        item.InstanceKind, itemId, location, null, catalog, out _, out message)) return false;
                cells.Add(free[i] + 1);
            }

            save.itemInstances = state.CreateRegistrySnapshot();
            if (!BattleRobotItemLocationProjection.TryApplyReferences(save, state.CreateLocationSnapshot(), out message))
                return false;

            // 一批只提交一次，沿用现有运行存档的保存时机。
            message = "当前存档或物品已变化，请重试。";
            if (!ReferenceEquals(SaveRuntime.Instance, runtime) || !ReferenceEquals(runtime.Current, source) ||
                !runtime.IsSessionGenerationCurrent(sessionGeneration) || runtime.MutationRevision != revision ||
                source.battle?.activeRun != null) return false;
            if (!draft.TryCommit(out message)) return false;
            runtime.MarkDirty();
            message = $"已向 {robot.customName}（槽位 {robot.rosterSlotId}）的{label}添加 {count} 件物品 {itemId}。" +
                $"格号 {string.Join("、", cells)}。";
            return true;
        }
    }
}
