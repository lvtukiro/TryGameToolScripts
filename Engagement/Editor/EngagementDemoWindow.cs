using Game;
using UnityEditor;
using UnityEngine;

namespace TryGame.Engagement.Editor
{
    /// <summary>按双方机器人和逻辑武器读取正式普攻。手动模式仅预览场景布局。</summary>
    public sealed class EngagementDemoWindow : EditorWindow
    {
        [SerializeField] private string playerId = "player_1";
        [SerializeField] private float playerHealth = 100f;
        [SerializeField] private float playerMax = 100f;
        [SerializeField] private int playerActionPoints = 6;
        [SerializeField] private int playerMaxActionPoints = 6;
        [SerializeField] private int playerRobotId = 1;
        [SerializeField] private int playerLeftWeaponId;
        [SerializeField] private int playerRightWeaponId;
        [SerializeField] private string enemyId = "enemy_1";
        [SerializeField] private float enemyHealth = 120f;
        [SerializeField] private float enemyMax = 120f;
        [SerializeField] private int enemyActionPoints = 6;
        [SerializeField] private int enemyMaxActionPoints = 6;
        [SerializeField] private int enemyRobotId = 101;
        [SerializeField] private int enemyLeftWeaponId;
        [SerializeField] private int enemyRightWeaponId;
        [SerializeField] private int distance = 1;
        [SerializeField] private bool manualPreview;
        [SerializeField] private bool animationOnly;
        [SerializeField] private bool repeatCommands;
        [SerializeField] private int commandSeed;
        [SerializeField] private bool fixedCounterRoll;
        [SerializeField] private int counterRoll;
        [SerializeField] private int skillId;
        [SerializeField] private int resolvedSkillId;
        private Vector2 scroll;
        private string error;
        private EngagementSession previewSession;
        private int selectedMotion;
        private int sampleMs;
        private string[] motionLabels;

        [MenuItem("TryGame/战斗/2D 局部交战 Demo")]
        public static void Open()
        {
            var window = GetWindow<EngagementDemoWindow>("2D 局部交战 Demo");
            window.minSize = new Vector2(390f, 450f);
            window.Show();
        }

        private void OnInspectorUpdate()
        {
            if (EditorApplication.isPlaying) Repaint();
        }

        private void OnGUI()
        {
            var controller = EditorApplication.isPlaying ? EngagementController.ActiveInstance : null;
            if (controller != null && controller.IsActive)
            {
                scroll = EditorGUILayout.BeginScrollView(scroll);
                DrawCurrent(controller);
                EditorGUILayout.EndScrollView();
                return;
            }

            previewSession = null;
            scroll = EditorGUILayout.BeginScrollView(scroll);
            if (controller == null)
                EditorGUILayout.HelpBox("进入 Play Mode，等待启动页、家园或备战间加载完成。", MessageType.Info);
            EditorGUI.BeginChangeCheck();
            manualPreview = EditorGUILayout.ToggleLeft("仅预览场景（手填技能 ID，无交战类型）", manualPreview);
            if (!manualPreview)
                animationOnly = EditorGUILayout.ToggleLeft("仅预览动画（拖动时间，不进行判定）", animationOnly);
            EditorGUILayout.HelpBox(manualPreview
                ? "手填编号只用于界面展示。两个编号均填 0 可预览无技能入场。"
                : "按正式配置读取双方普攻。逻辑武器填装备定义 ID，空手填 0，双手武器在左右两栏填相同 ID。", MessageType.Info);
            DrawActor("我方", ref playerId, ref playerHealth, ref playerMax,
                ref playerActionPoints, ref playerMaxActionPoints);
            if (!manualPreview) DrawLoadout(ref playerRobotId, ref playerLeftWeaponId, ref playerRightWeaponId);
            DrawActor("敌方", ref enemyId, ref enemyHealth, ref enemyMax,
                ref enemyActionPoints, ref enemyMaxActionPoints);
            if (!manualPreview) DrawLoadout(ref enemyRobotId, ref enemyLeftWeaponId, ref enemyRightWeaponId);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("交战参数", EditorStyles.boldLabel);
            distance = EditorGUILayout.IntField("目标环数（0 直接贴身）", distance);
            if (!manualPreview && !animationOnly)
            {
                if (GUILayout.Button("游侠对无人机（3 环）"))
                {
                    SetRangerTrial(1);
                    enemyRobotId = 102;
                }
                if (GUILayout.Button("游侠对无人机 · 敌人首发蓄力（3 环）"))
                {
                    SetRangerTrial(2);
                    enemyRobotId = 102;
                }
                if (GUILayout.Button("游侠对无人机 · 敌人首发闪避（3 环）"))
                {
                    SetRangerTrial(8);
                    enemyRobotId = 102;
                }
                if (GUILayout.Button("游侠对无人机 · 反制判定（3 环）"))
                {
                    SetRangerTrial(8);
                    enemyRobotId = 102;
                    counterRoll = 0;
                }
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("游侠连续打断（3 环）")) SetRangerTrial(9);
                if (GUILayout.Button("游侠举盾破防（3 环）")) SetRangerTrial(3);
                EditorGUILayout.EndHorizontal();
                if (GUILayout.Button("游侠最后一发破防（3 环）")) SetRangerTrial(1);
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("贴身·普通攻击")) SetRangerTrial(1, 0);
                if (GUILayout.Button("贴身·三连斩")) SetRangerTrial(0, 0);
                if (GUILayout.Button("贴身·防御")) SetRangerTrial(4, 0);
                EditorGUILayout.EndHorizontal();
                if (playerRobotId == 3 && playerLeftWeaponId == 0 && playerRightWeaponId == 0 && enemyRobotId == 101)
                {
                    EditorGUILayout.HelpBox(distance == 0
                        ? "左键射击，右键格挡，空格后撤。三连斩每刀分别应对，完美射击或成功后撤会中断余下攻击。预设反制抽值为 99，改为 0 可试反制。"
                        : repeatCommands && commandSeed == 1 && distance == 3
                        ? "前两次冲锋各轻射一发，至少一次完美。第三次冲锋按住左键，等举盾时在完美区松手。空弹破防时按 R 换弹或收手，不能再补射。"
                        : "种子 9 可连续打断冲锋。种子 3 先冲锋再举盾，从第一条开始按住左键，第二条蓄满后在色带内松手，再点击一次破防射击。预设将反制抽值固定为 99，改为 0 可试反制。", MessageType.Info);
                    EditorGUILayout.HelpBox("R 换弹，清除蓄力并占用一次应对。贴身时当心敌人挥刀。", MessageType.Info);
                }
                repeatCommands = EditorGUILayout.ToggleLeft("固定指令随机种子（复现同一组指令）", repeatCommands);
                if (repeatCommands) commandSeed = EditorGUILayout.IntField("指令随机种子", commandSeed);
                if (playerRobotId == 3 && enemyRobotId == 102 && playerLeftWeaponId == 0 && playerRightWeaponId == 0 &&
                    enemyLeftWeaponId == 0 && enemyRightWeaponId == 0)
                    EditorGUILayout.HelpBox("快射可用普通抢射打偏或完美抢射打断。蓄力弹需长按左键在完美区松手才能打断。来弹时右键格挡。\n闪避前后摇二选一。前摇完美可追加一次更容易的闪避，后摇和追加时完美增伤。闪避或换弹时可安全按 R 补弹。\n反制预设可在首发闪避点第二段绿区，或先点第一段绿区压制，再对追加闪避开枪。只有趁闪避或换弹开枪且未压制时，敌人才有机会反制。", MessageType.Info);
                else if (enemyRobotId == 102 && enemyLeftWeaponId == 0 && enemyRightWeaponId == 0)
                    EditorGUILayout.HelpBox("无人机每发射两次就需要换弹。隔着距离换弹时可按空格接近。贴身试打将目标环数填 0，种子 2 首招后撤步，种子 1 首招弱近战。", MessageType.Info);
                fixedCounterRoll = EditorGUILayout.ToggleLeft("固定反制抽值（仅独立试演）", fixedCounterRoll);
                if (fixedCounterRoll) counterRoll = EditorGUILayout.IntSlider("反制抽值", counterRoll, 0, 99);
                EditorGUILayout.HelpBox("反制抽值小于当前反制率才触发。填 0 可验证有风险时的触发，填 99 可复查低风险时的普通反击。敌人须能支付费用。试演只展示请求，不执行反制。", MessageType.Info);
            }
            if (manualPreview)
            {
                skillId = EditorGUILayout.IntField("技能入口 ID", skillId);
                resolvedSkillId = EditorGUILayout.IntField("实际技能 ID", resolvedSkillId);
            }
            if (EditorGUI.EndChangeCheck() || controller == null) error = null;

            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(controller == null))
            {
                if (GUILayout.Button(manualPreview ? "预览场景" : "开始独立试演", GUILayout.Height(30f)))
                    StartPreview(controller);
            }
            if (!string.IsNullOrEmpty(error)) EditorGUILayout.HelpBox(error, MessageType.Error);
            EditorGUILayout.EndScrollView();
        }

        private void SetRangerTrial(int seed, int rings = 3)
        {
            playerRobotId = 3;
            enemyRobotId = 101;
            playerLeftWeaponId = playerRightWeaponId = enemyLeftWeaponId = enemyRightWeaponId = 0;
            distance = rings;
            playerHealth = playerMax = 100;
            enemyHealth = enemyMax = 120;
            playerActionPoints = playerMaxActionPoints = enemyActionPoints = enemyMaxActionPoints = 6;
            repeatCommands = fixedCounterRoll = true;
            commandSeed = seed;
            counterRoll = 99;
            error = null;
        }

        private static void DrawActor(string title, ref string id, ref float health, ref float max,
            ref int actionPoints, ref int maxActionPoints)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
            id = EditorGUILayout.TextField("参战 ID", id);
            health = EditorGUILayout.FloatField("当前生命", health);
            max = EditorGUILayout.FloatField("生命上限", max);
            actionPoints = EditorGUILayout.IntField("当前行动点", actionPoints);
            maxActionPoints = EditorGUILayout.IntField("行动点上限", maxActionPoints);
        }

        private static void DrawLoadout(ref int robot, ref int left, ref int right)
        {
            robot = EditorGUILayout.IntField("机器人 ID", robot);
            left = EditorGUILayout.IntField("左逻辑武器 ID", left);
            right = EditorGUILayout.IntField("右逻辑武器 ID", right);
        }

        private static bool TryResolve(string side, int robot, int left, int right,
            out int entry, out BattleSkillDefinition skill, out string message)
        {
            entry = 0;
            skill = null;
            if (robot <= 0 || left < 0 || right < 0)
            {
                message = $"{side}机器人 ID 必须为正，逻辑武器 ID 不能为负。";
                return false;
            }

            var equipment = new BattleSkillEquipmentContext(robot, left, right);
            if (new BattleBasicAttackResolver().TryResolveBasicAttack(robot, equipment, out entry, out skill, out message))
            {
                if (EngagementContext.IsSupported(skill.EngagementType))
                    return true;
                message = $"普攻 {skill.Id} 缺少有效交战类型。";
            }
            message = $"{side}机器人 {robot}  左 {left}  右 {right}\n{message}";
            return false;
        }

        private void StartPreview(EngagementController controller)
        {
            if (string.IsNullOrWhiteSpace(playerId) || string.IsNullOrWhiteSpace(enemyId) ||
                playerId.Trim() == enemyId.Trim())
                error = "双方角色 ID 不能为空或相同。";
            else if (!(playerHealth > 0 && playerHealth <= playerMax && playerMax <= float.MaxValue &&
                       enemyHealth > 0 && enemyHealth <= enemyMax && enemyMax <= float.MaxValue))
                error = "双方生命值必须大于 0，且不能超过各自的生命上限。";
            else if (playerActionPoints < 0 || playerActionPoints > playerMaxActionPoints)
                error = "我方行动点不能为负数或超过上限。";
            else if (enemyActionPoints < 0 || enemyActionPoints > enemyMaxActionPoints)
                error = "敌方行动点不能为负数或超过上限。";
            else if (distance < 0)
                error = "初始距离不能为负数。";
            else if (manualPreview && (skillId < 0 || resolvedSkillId < 0 || (skillId == 0) != (resolvedSkillId == 0)))
                error = "两个技能 ID 请同时填正整数，或同时填 0。";
            else
            {
                EngagementContext context;
                if (manualPreview)
                    context = new EngagementContext(
                        new EngagementActor(playerId.Trim(), playerHealth, playerMax, playerActionPoints, playerMaxActionPoints),
                        new EngagementActor(enemyId.Trim(), enemyHealth, enemyMax, enemyActionPoints, enemyMaxActionPoints),
                        skillId, resolvedSkillId, distance);
                else
                {
                    if (!TryResolve("我方", playerRobotId, playerLeftWeaponId, playerRightWeaponId,
                            out int playerEntry, out var playerSkill, out error) ||
                        !TryResolve("敌方", enemyRobotId, enemyLeftWeaponId, enemyRightWeaponId,
                            out int enemyEntry, out var enemySkill, out error)) return;
                    var player = new EngagementActor(playerId.Trim(), playerHealth, playerMax,
                        playerActionPoints, playerMaxActionPoints, characterId: playerRobotId,
                        leftWeaponId: playerLeftWeaponId, rightWeaponId: playerRightWeaponId, robotId: playerRobotId);
                    var enemy = new EngagementActor(enemyId.Trim(), enemyHealth, enemyMax,
                        enemyActionPoints, enemyMaxActionPoints, characterId: enemyRobotId,
                        leftWeaponId: enemyLeftWeaponId, rightWeaponId: enemyRightWeaponId, robotId: enemyRobotId);
                    context = new EngagementContext(player, enemy, playerEntry, playerSkill.Id, distance,
                        playerSkill.EngagementType, enemySkill.EngagementType, enemyEntry, enemySkill.Id);
                }
                if (controller.TryStartStandalone(context, out error, animationOnly || manualPreview,
                        repeatCommands ? commandSeed : (int?)null, fixedCounterRoll ? counterRoll : (int?)null)
                    && !animationOnly && !manualPreview)
                    EditorApplication.ExecuteMenuItem("Window/General/Game");
            }
        }

        private void DrawCurrent(EngagementController controller)
        {
            var session = controller.Session;
            var data = session.Context;
            EditorGUILayout.LabelField(controller.IsStandalone ? "独立试演中" : "游戏内交战中", EditorStyles.boldLabel);
            DrawCurrentActor("我方", data.Player, session.Player);
            DrawCurrentActor("敌方", data.Enemy, session.Enemy);
            EditorGUILayout.LabelField("目标环数", data.Distance == 0 ? "直接贴身" : $"第 {data.Distance} 环");
            if (data.PlayerType == EngagementType.Invalid)
                EditorGUILayout.LabelField("场景预览", data.SkillId == 0 ? "无技能" : $"{data.SkillId} → {data.ResolvedSkillId}");
            else
            {
                DrawSkill("我方普攻", data.SkillId, data.ResolvedSkillId, data.PlayerType);
                DrawSet("我方动作集", controller.PlayerSet);
                DrawSkill("敌方普攻", data.EnemySkillId, data.EnemyResolvedSkillId, data.EnemyType);
                DrawSet("敌方动作集", controller.EnemySet);
            }
            EditorGUILayout.Space();
            if (!controller.IsReady) EditorGUILayout.LabelField("正在等待交战窗口就绪…");
            else if (controller.PlayerActions != null)
            {
                EditorGUILayout.LabelField("装配就绪", $"我方待机 {controller.PlayerActions.Idle.ActionId}，敌方待机 {controller.EnemyCommands.Idle.ActionId}");
                var combat = controller.Fight;
                if (combat != null)
                {
                    EditorGUILayout.LabelField("交战距离", $"入场 {combat.InitialDistance} 格，当前 {combat.Distance} 格");
                    EditorGUILayout.LabelField("本场指令种子", combat.CommandSeed.ToString());
                    if (combat.CounterEnabled)
                    {
                        EditorGUILayout.LabelField("敌人反制", $"累计 {combat.Risk:0.##}%　已判 {combat.CounterChecks} 次");
                        if (combat.CounterChecks > 0)
                            EditorGUILayout.LabelField("上次抽值", $"{combat.LastCounterRoll:0.##}　" +
                                (combat.CounterRequest == null ? "未触发" : $"触发 {combat.CounterRequest.CommandName}"));
                    }
                }
                if (combat is RangedDuelEngagement duel)
                {
                    EditorGUILayout.LabelField("当前蓄力", $"{duel.HeldMs} / {duel.MaxHoldMs} ms");
                    EditorGUILayout.LabelField("连续完美打断", duel.PerfectInterrupts.ToString());
                    EditorGUILayout.HelpBox(duel.EnemyEvading
                        ? (duel.BonusEvade ? "追加闪避的两个完美区均增伤，不再追加。" : "前摇完美可追加一次闪避，后摇完美增伤。") +
                          "每条闪避只可开一枪，中间无法命中。可按 R 换弹或按住左键保留蓄力。"
                        : "瞄准和来弹属于同一条指令。敌人蓄力时只有完美蓄力抢射能打断。发射后仅能格挡，蓄力弹普通格挡仍会受伤。对方换弹时可按 R 安全补弹，或按住左键把蓄力留给下一发。", MessageType.Info);
                }
                else if (combat is RangedEngagement ranged)
                {
                    EditorGUILayout.LabelField("当前蓄力", $"{ranged.HeldMs} / {ranged.MaxHoldMs} ms");
                    EditorGUILayout.LabelField("连续完美打断", ranged.PerfectInterrupts.ToString());
                    EditorGUILayout.LabelField("后撤失误", $"{ranged.RetreatFailures} / 2");
                    EditorGUILayout.HelpBox($"左键短按看按下时机，按住满 {ranged.MinHoldMs} ms 后改看松开时机。" +
                        "举盾或防御时轻射被挡，蓄力射击削减 AP。贴身挥刀时完美射击击退，普通互伤。右键格挡和空格后撤会取消蓄力。\n" +
                        "R 换弹会取消蓄力，敌人仍会行动。破防射击免 AP，仍需余弹。破防时换弹或收手都会用掉这次机会。", MessageType.Info);
                }
                else if (combat is MeleeEngagement fight)
                {
                    EditorGUILayout.HelpBox(data.EnemyType == EngagementType.Ranged
                        ? "射击时空格冲刺或右键格挡，连续两次完美弹反前进 1 格。敌人换弹时按空格，冲刺成功前进 1 格。\n" +
                          "弱近战时右键格挡不反震，左键抢攻普通互伤、完美打断、失败被击退。\n" +
                          "后撤步时空格追击，追上保持贴身并削敌 AP。完美且 AP 足够可接轻击或重击，破防时只给免费破防一击。\n" +
                          $"左键打空消耗 {fight.PreemptCost} AP，格挡或漏按会追丢，只有冲刺失误才累计失败。收手时结清本招，不追加攻击。"
                        : "空格冲刺，右键格挡，左键抢攻或破防一击。整招完美格挡后，反击可点左键轻击或按住转重击。敌人防御时短按会被挡。\n小兵首招种子 7 普通攻击，17 三连斩，4 防御。", MessageType.Info);
                }
                else if (controller.IsStandalone) DrawMotionPreview(controller);
            }
            else EditorGUILayout.HelpBox("当前仅预览交战场景。实战需要我方自身行为与敌方应战指令。", MessageType.Info);
            if (!controller.IsStandalone)
                EditorGUILayout.HelpBox("请在游戏内结束本次交战。", MessageType.Info);
            else if (GUILayout.Button(controller.Fight == null ? "结束试演并返回" : "申请收手", GUILayout.Height(30f)))
                controller.Return();
        }

        private void DrawMotionPreview(EngagementController controller)
        {
            var player = controller.PlayerActions.Motions;
            var enemy = controller.EnemyCommands.Motions;
            if (previewSession != controller.Session)
            {
                previewSession = controller.Session;
                selectedMotion = sampleMs = 0;
                motionLabels = new string[1 + player.Count + enemy.Count];
                motionLabels[0] = "双方待机";
                for (int i = 0; i < player.Count; i++)
                    motionLabels[i + 1] = player[i].Rule.kind switch
                    {
                        EngagementActionKind.Dash => "我方冲刺",
                        EngagementActionKind.Light => "我方轻击",
                        EngagementActionKind.Heavy => "我方重击",
                        EngagementActionKind.Guard => "我方格挡",
                        EngagementActionKind.Preempt => "我方抢攻",
                        EngagementActionKind.BreakAttack => controller.Session.Context.PlayerType == EngagementType.Ranged
                            ? "我方破防射击" : "我方破防攻击",
                        EngagementActionKind.QuickShot => "我方轻射",
                        EngagementActionKind.ChargedShot => "我方蓄力射击",
                        EngagementActionKind.Reload => "我方换弹",
                        _ => player[i].Rule.kind.ToString()
                    };
                for (int i = 0; i < enemy.Count; i++)
                    motionLabels[player.Count + i + 1] = $"敌方 · {enemy[i].Rule.CommandName}（{enemy[i].ClipCount} 段）";
            }
            int choice = EditorGUILayout.Popup("仅预览动画", selectedMotion, motionLabels);
            if (choice != selectedMotion) sampleMs = 0;
            selectedMotion = choice;
            bool isEnemy = choice > player.Count;
            int index = choice - 1 - (isEnemy ? player.Count : 0);
            if (choice > 0)
            {
                var motion = isEnemy ? enemy[index] : player[index];
                sampleMs = EditorGUILayout.IntSlider("动作时间 (ms)", sampleMs, 0, motion.Rule.durationMs);
                using (new EditorGUILayout.HorizontalScope())
                    foreach (var node in motion.Rule.nodes)
                        if (GUILayout.Button($"定位 {node.centerMs} ms")) sampleMs = node.centerMs;
                var clip = motion.Sample(sampleMs, out int frame);
                EditorGUILayout.LabelField("序列帧", $"动画 {clip.ActionId}，帧序号 {frame}");
            }
            controller.PreviewMotion(isEnemy, index, sampleMs);
        }

        private void OnDisable()
        {
            var controller = EngagementController.ActiveInstance;
            if (controller && controller.Session == previewSession) controller.PreviewMotion(false, -1, 0);
            previewSession = null;
        }

        private static void DrawSet(string label, RefData.BattleEngagementSet? set)
        {
            if (!set.HasValue)
            {
                EditorGUILayout.LabelField(label, "未配置，预览交战类型");
                return;
            }
            var row = set.Value;
            EditorGUILayout.LabelField(label, $"{row.Id}  {row.Name}");
            EditorGUILayout.LabelField("行为 / 指令", $"{row.ActionsLength} 个自身行为，{row.CommandsLength} 条应战指令");
        }

        private static void DrawCurrentActor(string side, EngagementActor actor, EngagementCombatant current)
        {
            EditorGUILayout.LabelField($"{side}  {actor.Id}", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"生命  {current.Health:0.##}/{actor.MaxHealth:0.##}     AP  {current.ActionPoints}/{actor.MaxActionPoints}");
        }

        private static void DrawSkill(string side, int entry, int resolved, EngagementType type)
        {
            string label = type == EngagementType.Melee ? "近战" : "远程";
            EditorGUILayout.LabelField(side, $"{entry} → {resolved}   {label}");
        }
    }
}
