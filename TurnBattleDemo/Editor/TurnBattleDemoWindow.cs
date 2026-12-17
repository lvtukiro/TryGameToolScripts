using System;
using System.Collections.Generic;
using Game;
using UnityEditor;
using UnityEngine;

namespace TryGame.TurnBattleDemo.Editor
{
    /// <summary>
    /// 棋盘回合制 Demo 的配置和启动入口。
    /// 配置写入一次性运行上下文，不新增正式配置表，也不直接加载 Unity Scene。
    /// </summary>
    public sealed class TurnBattleDemoWindow : EditorWindow
    {
        private static readonly int[] DefaultEnemyRobotIds = { 101, 102, 103, 1001 };
        private string sessionId = "demo_1";
        private int randomSeed = 1;
        private TurnBattleParticipantSide initiativeSide = TurnBattleParticipantSide.Player;
        private Vector2 scrollPosition;
        private List<TurnBattleDemoParticipantConfiguration> party;
        private List<TurnBattleDemoParticipantConfiguration> enemies;
        private string statusMessage = "尚未启动棋盘 Demo。";
        private MessageType statusType = MessageType.Info;

        [MenuItem("TryGame/战斗/棋盘回合制 Demo")]
        public static void Open()
        {
            TurnBattleDemoWindow window = GetWindow<TurnBattleDemoWindow>("棋盘回合制 Demo");
            window.minSize = new Vector2(540f, 650f);
            window.EnsureDefaults();
            window.Show();
        }

        private void OnGUI()
        {
            EnsureDefaults();
            EditorGUILayout.LabelField("棋盘回合制 Demo", EditorStyles.boldLabel);
            bool onBoard = EditorApplication.isPlaying && TurnBattleDemoRuntime.ActiveInstance != null &&
                           TurnBattleDemoRuntime.ActiveInstance.IsSceneApplied;
            EditorGUILayout.HelpBox((onBoard ? "点击试打会重开当前棋盘。" : "进入 Play Mode 并打开家园后可直接试打。") +
                "临时配置使用战士 1 空手、玩家先手，射程取自技能表。保留下方自定义参数。", MessageType.Info);
            using (new EditorGUI.DisabledScope(!EditorApplication.isPlaying))
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("普攻试打 · 1 对 2", GUILayout.Height(30f)))
                    StartDemo(CreateAttackPreset(2));
                if (GUILayout.Button("射程试打 · 1 对 9", GUILayout.Height(30f)))
                    StartDemo(CreateAttackPreset(9));
            }
            EditorGUILayout.HelpBox(statusMessage, statusType);

            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
            DrawBasicSettings();
            DrawParticipantList("我方参战者（1～4）", party, true);
            DrawParticipantList("敌方参战者（至少 1）", enemies, false);
            DrawActions(onBoard);
            EditorGUILayout.EndScrollView();
        }

        private void DrawBasicSettings()
        {
            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField("自定义配置", EditorStyles.boldLabel);
            sessionId = EditorGUILayout.TextField("Session ID", sessionId);
            randomSeed = EditorGUILayout.IntField("随机种子", randomSeed);
            initiativeSide = (TurnBattleParticipantSide)EditorGUILayout.EnumPopup(
                "进入战斗先手", initiativeSide);
        }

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
                item.CharacterId = EditorGUILayout.IntField("Character ID", item.CharacterId);
                item.RobotId = EditorGUILayout.IntField("Robot ID", item.RobotId);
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

        private void DrawActions(bool onBoard)
        {
            EditorGUILayout.Space(14f);
            EditorGUILayout.LabelField("操作", EditorStyles.boldLabel);
            bool isPlayModeTransition = EditorApplication.isPlayingOrWillChangePlaymode &&
                !EditorApplication.isPlaying;
            using (new EditorGUI.DisabledScope(isPlayModeTransition))
            {
                string buttonText = !EditorApplication.isPlaying ? "请先进入 Play Mode"
                    : onBoard ? "用自定义配置重开棋盘" : "通过 WorldZone 进入棋盘 Demo";
                if (GUILayout.Button(buttonText, GUILayout.Height(32f)))
                {
                    StartDemo(BuildConfiguration());
                }
            }

            if (onBoard)
            {
                if (GUILayout.Button("重置当前 Demo"))
                    TurnBattleDemoRuntime.ActiveInstance.ResetDemo();
            }

            EditorGUILayout.HelpBox("棋盘参数只属于本次运行，不写入正式存档。", MessageType.Info);
        }

        internal static TurnBattleDemoConfiguration CreateAttackPreset(int enemyCount)
        {
            var config = new TurnBattleDemoConfiguration
            {
                SessionId = "demo_attack_1v" + enemyCount,
                RandomSeed = 17,
                InitiativeSide = TurnBattleParticipantSide.Player,
            };
            config.Party.Add(CreateDefaultParticipant(true, 0));
            for (int i = 0; i < enemyCount; i++)
                config.Enemies.Add(CreateDefaultParticipant(false, i));
            return config;
        }

        internal void StartDemo(TurnBattleDemoConfiguration config)
        {
            if (config.InitiativeSide == TurnBattleParticipantSide.Invalid)
            {
                SetStatus("进入战斗先手不能为 Invalid。", MessageType.Error);
                return;
            }

            if (config.Party.Count < 1 || config.Party.Count > 4 || config.Enemies.Count < 1)
            {
                SetStatus("我方需要 1～4 个单位，敌方至少需要 1 个单位。", MessageType.Error);
                return;
            }

            if (!EditorApplication.isPlaying)
            {
                SetStatus("请先进入 Play Mode，再通过运行时 WorldZone 事务打开棋盘 Demo。", MessageType.Info);
                return;
            }

            // 已在棋盘上时沿用当前相机和返回路径，避免向同一个 WorldZone 再发起进入事务。
            var demo = TurnBattleDemoRuntime.ActiveInstance;
            if (demo != null && demo.IsSceneApplied)
            {
                demo.SetConfiguration(config);
                demo.ResetDemo();
                SetStatus("已重开棋盘：" + config.SessionId, MessageType.Info);
                return;
            }

            TurnBattleDemoLaunchContext.SetPending(config);
            if (!RuntimeSessionRequestGateway.RequestWorldZoneTransition(
                    TurnBattleDemoWorldZoneCompatibility.WorldZoneId,
                    success =>
                    {
                        SetStatus(
                            success ? "已进入棋盘：" + config.SessionId :
                                "进入棋盘 Demo 失败，请查看 Unity Console。",
                            success ? MessageType.Info : MessageType.Error);
                    }))
            {
                SetStatus("WorldZone 请求未能启动，请确认正式游戏已完成 Bootstrap 初始化。", MessageType.Error);
            }
        }

        private TurnBattleDemoConfiguration BuildConfiguration()
        {
            return new TurnBattleDemoConfiguration
            {
                SessionId = sessionId,
                RandomSeed = randomSeed,
                InitiativeSide = initiativeSide,
                Party = CloneParticipants(party),
                Enemies = CloneParticipants(enemies),
            };
        }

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

        private void SetStatus(string message, MessageType type)
        {
            statusMessage = message;
            statusType = type;
            Repaint();
        }

    }
}
