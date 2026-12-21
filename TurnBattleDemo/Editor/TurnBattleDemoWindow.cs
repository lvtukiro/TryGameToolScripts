using System.Collections.Generic;
using Game;
using UnityEditor;
using UnityEngine;

namespace TryGame.TurnBattleDemo.Editor
{
    /// <summary>
    /// 棋盘回合制 Demo 的配置和启动入口。
    /// 探索中直接打开棋盘，沿用本局出战机器人和随身物品。
    /// </summary>
    public sealed class TurnBattleDemoWindow : EditorWindow
    {
        private static readonly int[] DefaultEnemyRobotIds = { 101, 102, 103, 1001 };
        private string sessionId = "demo_1";
        private int randomSeed = 1;
        private float enemyWaitSeconds = TurnBattleDemoConfiguration.DefaultEnemyWaitSeconds;
        private int maxSwapsPerAlly = TurnBattleDemoConfiguration.DefaultMaxSwapsPerAlly;
        private TurnBattleParticipantSide initiativeSide = TurnBattleParticipantSide.Player;
        private Vector2 scrollPosition;
        private List<TurnBattleDemoParticipantConfiguration> party;
        private List<TurnBattleDemoParticipantConfiguration> enemies;
        private string startError;

        // 打开棋盘试打工具。
        [MenuItem("TryGame/战斗/棋盘回合制 Demo")]
        public static void Open()
        {
            TurnBattleDemoWindow window = GetWindow<TurnBattleDemoWindow>("棋盘回合制 Demo");
            window.minSize = new Vector2(540f, 650f);
            window.EnsureDefaults();
            window.Show();
        }

        // 游戏中进出战局、开关弹窗也会改变试打入口是否可用。
        private void OnInspectorUpdate()
        {
            if (EditorApplication.isPlaying) Repaint();
        }

        // 四组预设和自定义配置共用同一战局入口。
        private void OnGUI()
        {
            EnsureDefaults();
            EditorGUILayout.LabelField("棋盘回合制 Demo", EditorStyles.boldLabel);
            var demo = EditorApplication.isPlaying ? TurnBattleDemoRuntime.ActiveInstance : null;
            bool onBoard = demo != null && demo.IsSceneApplied;
            bool canStart = demo != null && demo.CanStartDemo;
            if (onBoard)
                DrawCurrentRun(demo);
            else
                EditorGUILayout.HelpBox(canStart
                    ? "选择试打或自定义配置可暂停当前战局并打开棋盘。"
                    : "请先进入 Play Mode，选择机器人出战。进入探索后关闭其他游戏窗口，即可打开棋盘。", MessageType.Info);
            EditorGUILayout.HelpBox("仅失败测试由敌人先手。普攻与射程试打使用技能表中的射程。试打保留下方自定义参数。", MessageType.Info);
            enemyWaitSeconds = TurnBattleDemoConfiguration.NormalizeEnemyWaitSeconds(
                EditorGUILayout.FloatField("敌人等待时间（秒）", enemyWaitSeconds));
            EditorGUILayout.LabelField(
                $"试打和自定义配置共用，默认 {TurnBattleDemoConfiguration.DefaultEnemyWaitSeconds} 秒。填 0 时每个敌人仍等待一帧。",
                EditorStyles.miniLabel);
            maxSwapsPerAlly = Mathf.Max(0, EditorGUILayout.IntField("同一友军换位上限", maxSwapsPerAlly));
            EditorGUILayout.LabelField(
                $"本回合与每位友军分别累计成功换位次数。默认 {TurnBattleDemoConfiguration.DefaultMaxSwapsPerAlly} 次，填 0 禁止换位。",
                EditorStyles.miniLabel);
            using (new EditorGUI.DisabledScope(!canStart))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("普攻试打 · 1 对 2", GUILayout.Height(30f)))
                        StartDemo(CreateAttackPreset(2, enemyWaitSeconds, maxSwapsPerAlly));
                    if (GUILayout.Button("射程试打 · 1 对 9", GUILayout.Height(30f)))
                        StartDemo(CreateAttackPreset(9, enemyWaitSeconds, maxSwapsPerAlly));
                }
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("战斗胜负测试 · 1 对 9", GUILayout.Height(30f)))
                        StartDemo(CreateVictoryPreset(enemyWaitSeconds, maxSwapsPerAlly));
                    if (GUILayout.Button("战斗失败测试 · 2 对 4", GUILayout.Height(30f)))
                        StartDemo(CreateDefeatPreset(enemyWaitSeconds, maxSwapsPerAlly));
                }
            }
            EditorGUILayout.LabelField("战斗胜负测试中，玩家攻击可达 3 环，每次造成 50 点伤害，成功后返还 1 AP。", EditorStyles.miniLabel);
            EditorGUILayout.LabelField("失败测试中，我方两人各有 100 点生命。敌人先手并全自动攻击，命中扣 50 点生命。", EditorStyles.miniLabel);
            if (!string.IsNullOrEmpty(startError)) EditorGUILayout.HelpBox(startError, MessageType.Error);

            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
            DrawBasicSettings();
            DrawParticipantList("我方参战者（1～4）", party, true);
            DrawParticipantList("敌方参战者（至少 1）", enemies, false);
            DrawActions(onBoard, canStart);
            EditorGUILayout.EndScrollView();
        }

        // 读取棋盘绑定的出战机器人和三类随身容器，不额外查询仓库。
        private void DrawCurrentRun(TurnBattleDemoRuntime demo)
        {
            var run = demo.ActiveRun;
            EditorGUILayout.LabelField("当前战局", run.RunUid);
            EditorGUILayout.LabelField($"P1 机器人（ID {run.RobotId}）", run.SourceRobotUid);
            EditorGUILayout.LabelField("随身物品实例数",
                $"背包 {run.GetItemCount(RobotContainerType.Backpack)}    " +
                $"胸挂 {run.GetItemCount(RobotContainerType.ChestRig)}    " +
                $"保险箱 {run.GetItemCount(RobotContainerType.InsuranceBox)}");
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("重置当前棋盘"))
                {
                    demo.ResetDemo();
                    startError = demo.ErrorMessage;
                }
                if (GUILayout.Button("返回当前战局"))
                {
                    demo.ReturnToBattle();
                    startError = null;
                }
            }
        }

        // 设置自定义对局和先手。
        private void DrawBasicSettings()
        {
            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField("自定义配置", EditorStyles.boldLabel);
            sessionId = EditorGUILayout.TextField("Session ID", sessionId);
            randomSeed = EditorGUILayout.IntField("随机种子", randomSeed);
            initiativeSide = (TurnBattleParticipantSide)EditorGUILayout.EnumPopup(
                "进入战斗先手", initiativeSide);
        }

        // P1 的角色和机器人 ID 由当局提供，其余参战者使用工具配置。
        private void DrawParticipantList(
            string title,
            List<TurnBattleDemoParticipantConfiguration> values,
            bool isParty)
        {
            EditorGUILayout.Space(10f);
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
            for (int index = 0; index < values.Count; index++)
            {
                if (values[index] == null)
                {
                    values[index] = CreateDefaultParticipant(isParty, index);
                }

                TurnBattleDemoParticipantConfiguration item = values[index];
                EditorGUILayout.BeginVertical("box");
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField((isParty ? "角色 " : "敌人 ") + (index + 1), EditorStyles.boldLabel);
                if (GUILayout.Button("删除", GUILayout.Width(55f)))
                {
                    values.RemoveAt(index);
                    EditorGUILayout.EndHorizontal();
                    EditorGUILayout.EndVertical();
                    break;
                }
                EditorGUILayout.EndHorizontal();

                item.ParticipantId = EditorGUILayout.TextField("参战 ID", item.ParticipantId);
                if (isParty && index == 0)
                    EditorGUILayout.LabelField("P1 的 Character ID 和 Robot ID 自动使用本局出战机器人。", EditorStyles.miniLabel);
                else
                {
                    item.CharacterId = EditorGUILayout.IntField("Character ID", item.CharacterId);
                    item.RobotId = EditorGUILayout.IntField("Robot ID", item.RobotId);
                }
                item.GameplayPackageId = EditorGUILayout.IntField("玩法包 ID", item.GameplayPackageId);
                item.MaxHealth = EditorGUILayout.FloatField("最大生命", item.MaxHealth);
                item.CurrentHealth = EditorGUILayout.FloatField("当前生命", item.CurrentHealth);
                item.Speed = EditorGUILayout.IntField("速度", item.Speed);

                EditorGUILayout.LabelField("行动点", EditorStyles.miniBoldLabel);
                item.MaxActionPoints = EditorGUILayout.IntField("最大行动点", item.MaxActionPoints);
                item.InitialActionPoints = EditorGUILayout.IntField("初始行动点", item.InitialActionPoints);
                item.NormalTurnRestore = EditorGUILayout.IntField("每回合恢复", item.NormalTurnRestore);
                item.SpecialTurnRestore = EditorGUILayout.IntField("特殊恢复", item.SpecialTurnRestore);

                if (isParty)
                {
                    item.AssignCenter = EditorGUILayout.Toggle("占用中心位置", item.AssignCenter);
                    using (new EditorGUI.DisabledScope(!item.AssignCenter))
                    {
                        item.CenterDirection = (TurnBattleBoardDirection)EditorGUILayout.EnumPopup(
                            "中心方向", item.CenterDirection);
                    }
                }

                EditorGUILayout.EndVertical();
            }

            using (new EditorGUI.DisabledScope(values.Count >= (isParty ? 4 : 32)))
            {
                if (GUILayout.Button(isParty ? "新增我方角色" : "新增敌人"))
                {
                    values.Add(CreateDefaultParticipant(isParty, values.Count));
                }
            }
        }

        // 在当前战局中应用自定义配置。
        private void DrawActions(bool onBoard, bool canStart)
        {
            EditorGUILayout.Space(14f);
            EditorGUILayout.LabelField("操作", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(!canStart))
            {
                string buttonText = onBoard ? "用自定义配置重开棋盘" : "用自定义配置打开棋盘";
                if (GUILayout.Button(buttonText, GUILayout.Height(32f)))
                {
                    StartDemo(BuildConfiguration());
                }
            }

            EditorGUILayout.HelpBox("棋盘参数只属于本次运行，不写入正式存档。", MessageType.Info);
        }

        // 生成普攻和射程试打配置。
        internal static TurnBattleDemoConfiguration CreateAttackPreset(int enemyCount,
            float enemyWaitSeconds = TurnBattleDemoConfiguration.DefaultEnemyWaitSeconds,
            int maxSwapsPerAlly = TurnBattleDemoConfiguration.DefaultMaxSwapsPerAlly)
        {
            var config = new TurnBattleDemoConfiguration
            {
                SessionId = "demo_attack_1v" + enemyCount,
                RandomSeed = 17,
                EnemyWaitSeconds = enemyWaitSeconds,
                MaxSwapsPerAlly = Mathf.Max(0, maxSwapsPerAlly),
                InitiativeSide = TurnBattleParticipantSide.Player,
            };
            config.Party.Add(CreateDefaultParticipant(true, 0));
            for (int i = 0; i < enemyCount; i++)
                config.Enemies.Add(CreateDefaultParticipant(false, i));
            return config;
        }

        // 生成胜利测试配置。
        public static TurnBattleDemoConfiguration CreateVictoryPreset(
            float enemyWaitSeconds = TurnBattleDemoConfiguration.DefaultEnemyWaitSeconds,
            int maxSwapsPerAlly = TurnBattleDemoConfiguration.DefaultMaxSwapsPerAlly)
        {
            var config = CreateAttackPreset(9, enemyWaitSeconds, maxSwapsPerAlly);
            config.SessionId = "demo_victory_1v9";
            config.VictoryTest = true;
            foreach (var enemy in config.Enemies)
            {
                enemy.MaxHealth = 100f;
                enemy.CurrentHealth = enemy.MaxHealth;
            }
            return config;
        }

        // 生成敌人先手的失败测试配置。
        public static TurnBattleDemoConfiguration CreateDefeatPreset(
            float enemyWaitSeconds = TurnBattleDemoConfiguration.DefaultEnemyWaitSeconds,
            int maxSwapsPerAlly = TurnBattleDemoConfiguration.DefaultMaxSwapsPerAlly)
        {
            var config = CreateAttackPreset(4, enemyWaitSeconds, maxSwapsPerAlly);
            config.SessionId = "demo_defeat_2v4";
            config.DefeatTest = true;
            config.InitiativeSide = TurnBattleParticipantSide.Enemy;
            var second = CreateDefaultParticipant(true, 1);
            second.CenterDirection = TurnBattleBoardDirection.South;
            config.Party.Add(second);
            return config;
        }

        // 首次打开和切换预设均由运行时核对当前战局。
        internal void StartDemo(TurnBattleDemoConfiguration config)
        {
            if (config.InitiativeSide == TurnBattleParticipantSide.Invalid)
            {
                startError = "进入战斗先手不能为 Invalid。";
                return;
            }

            if (config.Party.Count < 1 || config.Party.Count > 4 || config.Enemies.Count < 1)
            {
                startError = "我方需要 1～4 个单位，敌方至少需要 1 个单位。";
                return;
            }

            var demo = EditorApplication.isPlaying ? TurnBattleDemoRuntime.ActiveInstance : null;
            if (demo == null)
            {
                startError = "请先进入 Play Mode 并出战。";
                return;
            }

            startError = demo.TryStartDemo(config, out string error) ? null : error;
        }

        // 将当前编辑值复制到单次试打配置。
        private TurnBattleDemoConfiguration BuildConfiguration()
        {
            return new TurnBattleDemoConfiguration
            {
                SessionId = sessionId,
                RandomSeed = randomSeed,
                EnemyWaitSeconds = enemyWaitSeconds,
                MaxSwapsPerAlly = Mathf.Max(0, maxSwapsPerAlly),
                InitiativeSide = initiativeSide,
                Party = CloneParticipants(party),
                Enemies = CloneParticipants(enemies),
            };
        }

        // 隔离工具内的编辑值与运行中的参战单位。
        private static List<TurnBattleDemoParticipantConfiguration> CloneParticipants(
            List<TurnBattleDemoParticipantConfiguration> source)
        {
            var result = new List<TurnBattleDemoParticipantConfiguration>(source.Count);
            for (int index = 0; index < source.Count; index++)
            {
                TurnBattleDemoParticipantConfiguration item = source[index];
                result.Add(new TurnBattleDemoParticipantConfiguration
                {
                    ParticipantId = item.ParticipantId,
                    CharacterId = item.CharacterId,
                    RobotId = item.RobotId,
                    GameplayPackageId = item.GameplayPackageId,
                    MaxHealth = item.MaxHealth,
                    CurrentHealth = item.CurrentHealth,
                    Speed = item.Speed,
                    MaxActionPoints = item.MaxActionPoints,
                    InitialActionPoints = item.InitialActionPoints,
                    NormalTurnRestore = item.NormalTurnRestore,
                    SpecialTurnRestore = item.SpecialTurnRestore,
                    AssignCenter = item.AssignCenter,
                    CenterDirection = item.CenterDirection,
                });
            }
            return result;
        }

        // 首次打开时初始化自定义队伍。
        private void EnsureDefaults()
        {
            if (party == null)
            {
                party = new List<TurnBattleDemoParticipantConfiguration>
                {
                    CreateDefaultParticipant(true, 0),
                };
            }

            if (enemies == null)
            {
                enemies = new List<TurnBattleDemoParticipantConfiguration>
                {
                    CreateDefaultParticipant(false, 0),
                    CreateDefaultParticipant(false, 1),
                };
            }
        }

        // 构造新增参战者的默认属性。
        private static TurnBattleDemoParticipantConfiguration CreateDefaultParticipant(bool isParty, int index)
        {
            int robotId = isParty ? 1 : DefaultEnemyRobotIds[index % DefaultEnemyRobotIds.Length];
            return new TurnBattleDemoParticipantConfiguration
            {
                ParticipantId = isParty ? "player_" + (index + 1) : "enemy_" + (index + 1),
                CharacterId = robotId,
                RobotId = robotId,
                GameplayPackageId = 0,
                MaxHealth = isParty ? 100f : 80f,
                CurrentHealth = isParty ? 100f : 80f,
                Speed = isParty ? 10 : 8,
                MaxActionPoints = 6,
                InitialActionPoints = 3,
                NormalTurnRestore = 3,
                SpecialTurnRestore = 3,
                AssignCenter = isParty,
                CenterDirection = (TurnBattleBoardDirection)(index % 4),
            };
        }

    }
}
