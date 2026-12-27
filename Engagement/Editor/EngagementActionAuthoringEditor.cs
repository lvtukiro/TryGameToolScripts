using System;
using Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Kind = Game.EngagementActionKind;
using Property = UnityEditor.SerializedProperty;

namespace TryGame.Engagement.Editor
{
    [CustomEditor(typeof(EngagementActionAuthoring))]
    public sealed class EngagementActionAuthoringEditor : UnityEditor.Editor
    {
        private static readonly string[] Kinds = { "未选择", "冲刺", "轻击", "重击", "格挡", "抢攻", "破防攻击", "来袭攻击",
            "敌人防御", "来弹射击", "弱近战", "后撤步", "轻射", "蓄力射击", "冲锋", "举盾推进", "自身换弹", "敌人换弹", "敌方对射", "敌方闪避" };
        private static readonly string[] Buttons = { "攻击", "格挡", "冲刺" };
        private static readonly string[] Operations = { "按下", "保持", "松开" };
        private static readonly Kind[] CloseActions = { Kind.QuickShot, Kind.ChargedShot, Kind.Guard, Kind.Dash };
        private static readonly string[] CloseLabels = { "轻射", "蓄力射击", "格挡", "后撤（空格）" };
        private static readonly string[] ShotLabels = { "轻射", "蓄力射击" };
        private static readonly string[] CloseButtons = { "攻击", "格挡", "后撤（空格）" };

        [InitializeOnLoadMethod]
        private static void RegisterSaveCheck()
        {
            PrefabStage.prefabSaving += root =>
            {
                if (!root.TryGetComponent(out EngagementActionAuthoring action)) return;
                if (!action.TryValidate(out string error, out string warning))
                    Debug.LogError($"{root.name} 交战规则错误。{error}", action);
                else if (warning.Length > 0) Debug.LogWarning($"{root.name} {warning}", action);
            };
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            var rule = serializedObject.FindProperty("rule");
            var kind = (Kind)Choice(rule, "kind", "动作类型", Kinds);
            bool defense = kind == Kind.Defense;
            bool charged = kind == Kind.ChargedShot;
            bool shot = kind == Kind.QuickShot || charged;
            bool advance = kind == Kind.Rush || kind == Kind.ShieldAdvance;
            bool evade = kind == Kind.DuelEvade;
            if (kind == Kind.IncomingAttack || kind == Kind.IncomingShot || kind == Kind.WeakMelee ||
                kind == Kind.Backstep || kind == Kind.EnemyReload || kind == Kind.DuelShot || advance || defense || evade)
                Field(rule, "commandName", "指令显示名称");
            if (advance)
                EditorGUILayout.HelpBox("只在远距离使用。在同一个节点配置轻射（按下攻击键）和蓄力射击（松开攻击键）。", MessageType.Info);
            if (kind == Kind.Rush)
                EditorGUILayout.HelpBox("完美射击打断冲锋，前进填 0 格。普通、失败和未开枪时敌人前进。连续打断只缩小完美区，普通区不变。保留比例填 75 表示下次保留原完美半宽的 75%，两项均为 0 时关闭收窄。", MessageType.Info);
            var heavyShot = rule.FindPropertyRelative("chargedDuelShot");
            if (kind == Kind.DuelShot)
            {
                EditorGUILayout.PropertyField(heavyShot, new GUIContent("敌人发射蓄力弹"));
                EditorGUILayout.HelpBox(heavyShot.boolValue
                    ? "第一节点是抢射。普通轻射互伤，完美轻射削弱，普通蓄力按比例减伤，完美蓄力才打断。第二节点是格挡。漏防伤害也是普通蓄力减伤的起始值，普通格挡单独配伤害，完美格挡免伤。"
                    : "第一节点是抢射。普通命中使敌人射偏，完美打断不耗敌弹。未抢射则在最宽普通窗口结束后发射，第二节点仅允许格挡。两个节点共用一段动画。", MessageType.Info);
            }
            else if (heavyShot.boolValue)
                EditorGUILayout.PropertyField(heavyShot, new GUIContent("敌人发射蓄力弹（需取消）"));
            if (evade)
                EditorGUILayout.HelpBox("每次闪避只能射击一次，可抓前摇或后摇。中间开枪会落空。轻射按下判定，蓄力射击松开判定。敌人不耗弹，玩家只支付射击费用。两组窗口共用一段动画，对齐帧填 0。", MessageType.Info);
            bool shrink = kind == Kind.Rush || kind == Kind.DuelShot || evade;
            Optional(rule, "interruptWindowPercent", "打断后完美半宽保留 (%)", shrink);
            Optional(rule, "minInterruptHalfWidthMs", "最小完美半宽 (ms)", shrink);
            if (kind == Kind.ShieldAdvance)
                EditorGUILayout.HelpBox("举盾推进不受完美射击打断，所有结果均填正数前进格数。轻射完全被挡。蓄力射击命中按蓄力比例削减 AP，蓄满才造成生命伤害。填写满蓄时的最终效果，不再乘射击倍率。", MessageType.Info);
            if (charged)
                EditorGUILayout.HelpBox("按住攻击键达到门槛后，松开时按当前指令判定。可跨指令蓄力，伤害倍率随蓄力增长，蓄满后保持最高值。100% 表示原伤害。", MessageType.Info);
            Optional(rule, "chargeThresholdMs", "蓄力门槛 (ms)", charged);
            Optional(rule, "fullChargeMs", "满蓄时间 (ms)", charged);
            Optional(rule, "fullChargeDamagePercent", "满蓄伤害倍率 (%)", charged);
            if (kind == Kind.Backstep)
                EditorGUILayout.HelpBox("贴身机动指令，只设一个节点和一种冲刺应对。普通、完美保持贴身，位移填 0，分别配置“对方受击削减 AP”。完美可接普通反击，破防时只给免费破防一击。\n" +
                    "冲刺失败与超时的位移填负数，表示拉开距离。只有冲刺失败累计失误，左键打空按我方抢攻动作付费。", MessageType.Info);
            if (kind == Kind.WeakMelee)
                EditorGUILayout.HelpBox("仅贴身可用。格挡成功不反震。普通抢攻按双方伤害结算，完美抢攻打断，失败时可配负数位移。出手费取我方抢攻动作。", MessageType.Info);
            if (kind == Kind.IncomingShot)
                EditorGUILayout.HelpBox("中心时间对应来弹到达玩家。格挡、冲刺和超时只结算一项。位移正数前进，负数后退。后退达到脱离距离时结清本发并返回棋盘，远距离开场不受影响。", MessageType.Info);
            Optional(rule, "retreatExitDistance", "后退脱离距离（格）", kind == Kind.IncomingShot);
            Field(rule, "durationMs", "总时长 (ms)");
            bool counterEligible = EngagementActionRule.SupportsPassiveCounter(kind, heavyShot.boolValue);
            var counter = rule.FindPropertyRelative("allowPassiveCounter");
            if (counterEligible || counter.boolValue)
                EditorGUILayout.PropertyField(counter, new GUIContent(counterEligible ? "可用于敌人被动反制" : "被动反制（需关闭）"));
            Optional(rule, "startApCost", counterEligible ? "反制出手 AP" : "出手 AP",
                counterEligible ? counter.boolValue : kind == Kind.Light || kind == Kind.Heavy || kind == Kind.Preempt || shot);
            if (counterEligible && counter.boolValue)
                EditorGUILayout.HelpBox(kind == Kind.DuelShot
                    ? "普通快射只消耗技能弹药。反制快射沿用技能耗弹和指令距离，实际接管时同时支付反制 AP 与弹药。"
                    : "普通应战免费。实际发动反制时整招只付一次，0 表示免费。反制沿用动作集内的距离限制。", MessageType.Info);
            Optional(rule, "defenseTimeoutRisk", "防御超时反制增量（百分点）", defense);
            var nodes = rule.FindPropertyRelative("nodes");
            bool responseOnly = kind == Kind.Guard || kind == Kind.Preempt || shot || kind == Kind.Reload;
            if (kind == Kind.Reload)
                EditorGUILayout.HelpBox("按 R 开始换弹，时长结束时装满。弹匣容量和耗弹量分别跟随武器与实际技能。", MessageType.Info);
            else if (kind == Kind.EnemyReload)
                EditorGUILayout.HelpBox("缺弹时强制换弹。配置一次冲刺，普通和完美均前进 1 格，失败不位移。", MessageType.Info);
            else if (responseOnly)
                EditorGUILayout.HelpBox("窗口和结果由敌方指令提供。这里的总时长控制响应动画，出手时支付费用。", MessageType.Info);
            if (kind == Kind.Light)
                EditorGUILayout.HelpBox("普通反击使用轻击的总时长作为起手期限。按下时判轻击时机，短按松开时结算。按到重击门槛后只判蓄力。未出手直接放弃，不使用节点超时结果。", MessageType.Info);
            if (defense)
            {
                EditorGUILayout.LabelField("近战进攻者", EditorStyles.boldLabel);
                var ratios = rule.FindPropertyRelative("defense");
                EditorGUILayout.HelpBox("未出手时，防御结束只增加一次反制率。防御结束前已按下攻击键，可继续蓄力至保持上限。\n" +
                    "下方倍率作用于防御方承受的伤害和 AP 削减，AP 四舍五入。100% 保留原值，150% 为原值的 1.5 倍。同一招两项都为 0 时完全抵挡，按该招失败效果结算。", MessageType.Info);
                Field(ratios, "lightDamagePercent", "轻击承伤 (%)");
                Field(ratios, "lightApPercent", "轻击 AP 削减 (%)");
                Field(ratios, "heavyDamagePercent", "重击承伤 (%)");
                Field(ratios, "heavyApPercent", "重击 AP 削减 (%)");
            }
            var bonus = rule.FindPropertyRelative("bonusNodes");
            if (evade)
            {
                DrawEvadeNodes(nodes, "基础闪避", "沿用连续打断对完美窗口的影响。前摇完美命中可追加一次闪避。");
                DrawEvadeNodes(bonus, "追加闪避", "窗口按本组配置生效，不收窄。前摇完美命中也不会再次追加。", nodes);
            }
            else if ((!responseOnly && !defense) || nodes.arraySize > 0)
                Items(nodes, "节点", (n, i) => $"{n.FindPropertyRelative("centerMs").intValue} ms",
                    (n, i) => DrawNode(n, kind, index: i), (n, i) =>
                    {
                        n.FindPropertyRelative("excludeFromStageGrade").boolValue = false;
                        n.FindPropertyRelative("riskMultiplier").floatValue = 1f;
                        if (advance)
                            n.FindPropertyRelative("timeout").FindPropertyRelative("advance").intValue = 1;
                    });
            if (!evade && bonus.arraySize > 0)
                EditorGUILayout.PropertyField(bonus, new GUIContent("追加闪避节点（需清空）"), true);
            var ranged = rule.FindPropertyRelative("rangedNodes");
            bool reload = kind == Kind.EnemyReload;
            if (kind == Kind.IncomingAttack || reload || defense || ranged.arraySize > 0)
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField(reload ? "远程进攻者遇到换弹" : "远程进攻者贴身时", EditorStyles.boldLabel);
                EditorGUILayout.HelpBox(reload ? "配置一次轻射和蓄力射击窗口。射击不会打断敌人换弹。也可同时换弹或继续蓄力。"
                    : defense
                    ? "防御单独配置一个节点。轻射被挡，蓄力命中按比例削减 AP，满蓄才造成生命伤害。仅成功后撤可拉开距离。"
                    : "每刀对应上方一个节点，共用原动画。两组中心时间不同时，画面与判定会有偏差。普通射击互伤，完美射击击退，格挡不反震。",
                    MessageType.Info);
                if (!reload) EditorGUILayout.HelpBox("轻射按下，蓄力松开，格挡与空格后撤均按下。成功后撤时位移填负数。失误受伤按每次计算，仅第二次后撤失误扣除配置的失误 AP。", MessageType.Info);
                Items(ranged, reload ? "换弹射击节点" : "远程贴身节点", (n, i) => $"{n.FindPropertyRelative("centerMs").intValue} ms",
                    (n, i) => DrawNode(n, kind, true), (n, i) =>
                    {
                        if (i < nodes.arraySize)
                            n.FindPropertyRelative("centerMs").intValue = nodes.GetArrayElementAtIndex(i)
                                .FindPropertyRelative("centerMs").intValue;
                        if (i != 0) return;
                        n.FindPropertyRelative("riskMultiplier").floatValue = 1f;
                        var responses = n.FindPropertyRelative("responses");
                        responses.arraySize = reload ? 2 : CloseActions.Length;
                        for (int j = 0; j < responses.arraySize; j++)
                            InitCloseResponse(responses.GetArrayElementAtIndex(j), j, defense || reload);
                    });
            }
            if (serializedObject.ApplyModifiedProperties()) EngagementActionSet.ClearTemplates();

            var authoring = (EngagementActionAuthoring)target;
            if (!authoring.TryValidate(out string error, out string warning))
                EditorGUILayout.HelpBox(error, MessageType.Error);
            else if (warning.Length > 0) EditorGUILayout.HelpBox(warning, MessageType.Warning);
        }

        private static void DrawEvadeNodes(Property nodes, string title, string help, Property basic = null)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(help, MessageType.Info);
            Items(nodes, "射击节点", (n, i) =>
                $"{(i == 0 ? "前摇" : "后摇")}  {n.FindPropertyRelative("centerMs").intValue} ms",
                (n, i) => DrawNode(n, Kind.DuelEvade, index: i), (n, i) =>
                {
                    if (basic != null && i < basic.arraySize)
                        n.FindPropertyRelative("centerMs").intValue = basic.GetArrayElementAtIndex(i)
                            .FindPropertyRelative("centerMs").intValue;
                    n.FindPropertyRelative("riskMultiplier").floatValue = 1f;
                    var responses = n.FindPropertyRelative("responses");
                    responses.arraySize = 2;
                    for (int j = 0; j < responses.arraySize; j++)
                        InitCloseResponse(responses.GetArrayElementAtIndex(j), j, true);
                }, maxCount: 2);
        }

        private static void InitCloseResponse(Property response, int index, bool defense)
        {
            Kind kind = CloseActions[index % CloseActions.Length];
            response.FindPropertyRelative("action").intValue = (int)kind;
            var steps = response.FindPropertyRelative("steps");
            steps.arraySize = 1;
            var inputs = steps.GetArrayElementAtIndex(0).FindPropertyRelative("inputs");
            inputs.arraySize = 1;
            var input = inputs.GetArrayElementAtIndex(0);
            var button = kind == Kind.Dash ? EngagementButton.Dash :
                kind == Kind.Guard ? EngagementButton.Guard : EngagementButton.Attack;
            input.FindPropertyRelative("button").intValue = (int)button;
            input.FindPropertyRelative("operation").intValue = (int)(kind == Kind.ChargedShot ?
                EngagementInputOperation.Release : EngagementInputOperation.Press);
            response.FindPropertyRelative("normal").FindPropertyRelative("advance").intValue = kind == Kind.Dash ? -1 : 0;
            response.FindPropertyRelative("perfect").FindPropertyRelative("advance").intValue = kind == Kind.Dash ? -2 :
                !defense && button == EngagementButton.Attack ? -1 : 0;
        }

        private static void DrawNode(Property node, Kind kind, bool ranged = false, int index = 0)
        {
            bool advance = kind == Kind.Rush || kind == Kind.ShieldAdvance;
            Field(node, "centerMs", "中心时间 (ms)");
            if (!ranged && kind != Kind.DuelEvade)
            {
                var excluded = node.FindPropertyRelative("excludeFromStageGrade");
                excluded.boolValue = !EditorGUILayout.Toggle("参与续段评价", !excluded.boolValue);
            }
            Field(node, "riskMultiplier", "反制增长倍率");
            Items(node.FindPropertyRelative("responses"), "应对",
                (r, i) => ranged && r.FindPropertyRelative("action").intValue == (int)Kind.Dash ?
                    "后撤（空格）" : Label(r.FindPropertyRelative("action"), Kinds),
                (r, i) => DrawResponse(r, kind, ranged),
                (r, i) =>
                {
                    if (kind == Kind.DuelShot || kind == Kind.DuelEvade)
                    {
                        InitCloseResponse(r, kind == Kind.DuelShot && index == 1 ? 2 : i, true);
                        return;
                    }
                    if (ranged)
                    {
                        InitCloseResponse(r, i, kind == Kind.Defense || kind == Kind.EnemyReload);
                        return;
                    }
                    bool dashResponse = kind == Kind.Backstep || kind == Kind.EnemyReload;
                    var option = dashResponse ? Kind.Dash :
                        advance ? (i == 0 ? Kind.QuickShot : Kind.ChargedShot) :
                        kind == Kind.IncomingAttack || kind == Kind.WeakMelee ? (i == 0 ? Kind.Guard : Kind.Preempt) :
                        kind == Kind.IncomingShot ? (i == 0 ? Kind.Guard : Kind.Dash) : kind;
                    r.FindPropertyRelative("action").intValue = (int)option;
                    if (advance || (dashResponse && i == 0))
                    {
                        var steps = r.FindPropertyRelative("steps");
                        steps.arraySize = 1;
                        var inputs = steps.GetArrayElementAtIndex(0).FindPropertyRelative("inputs");
                        inputs.arraySize = 1;
                        var input = inputs.GetArrayElementAtIndex(0);
                        input.FindPropertyRelative("button").intValue = (int)(advance ? EngagementButton.Attack : EngagementButton.Dash);
                        input.FindPropertyRelative("operation").intValue = (int)(option == Kind.ChargedShot ?
                            EngagementInputOperation.Release : EngagementInputOperation.Press);
                        if (kind == Kind.EnemyReload)
                        {
                            r.FindPropertyRelative("normal").FindPropertyRelative("advance").intValue = 1;
                            r.FindPropertyRelative("perfect").FindPropertyRelative("advance").intValue = 1;
                        }
                        else if (advance)
                        {
                            r.FindPropertyRelative("failure").FindPropertyRelative("advance").intValue = 1;
                            r.FindPropertyRelative("normal").FindPropertyRelative("advance").intValue = 1;
                            r.FindPropertyRelative("perfect").FindPropertyRelative("advance").intValue = kind == Kind.Rush ? 0 : 1;
                        }
                    }
                    if (option == Kind.Preempt && kind != Kind.WeakMelee)
                        r.FindPropertyRelative("normalHalfWidthMs").intValue = 0;
                }, maxCount: kind == Kind.DuelEvade ? 2 : int.MaxValue);
            Effect(node, "timeout", kind == Kind.Backstep ? "未追击（漏按、格挡或攻击落空）" :
                kind == Kind.DuelEvade ? "未射击（所有结果填 0）" :
                advance ? "未开枪（含持续蓄力）" : "漏按或超时（仅一次）", kind, ranged: ranged);
        }

        private static void DrawResponse(Property response, Kind kind, bool ranged)
        {
            var prop = response.FindPropertyRelative("action");
            if (kind == Kind.DuelEvade)
            {
                int index = Array.IndexOf(CloseActions, (Kind)prop.intValue, 0, ShotLabels.Length);
                int selected = EditorGUILayout.Popup("应对行为", index, ShotLabels);
                if (selected >= 0) prop.intValue = (int)CloseActions[selected];
            }
            else if (ranged)
            {
                int index = EditorGUILayout.Popup("应对行为", Array.IndexOf(CloseActions, (Kind)prop.intValue), CloseLabels);
                if (index >= 0) prop.intValue = (int)CloseActions[index];
            }
            else Choice(response, "action", "应对行为", Kinds);
            var action = (Kind)prop.intValue;
            if (action == Kind.Heavy)
                EditorGUILayout.HelpBox("重击只判攻击键保持时长。第一档从保持下限开始，后续起点依次递增，达到下一档起点即切换。保持上限仍算成功，超过上限则失败。每次只结算一档效果。", MessageType.Info);
            if (!ranged && kind == Kind.IncomingAttack)
                EditorGUILayout.LabelField("玩家抢攻费用取自自身的抢攻动作。", EditorStyles.miniLabel);
            bool hasNormal = action != Kind.Preempt || kind == Kind.WeakMelee;
            Optional(response, "normalHalfWidthMs", "普通半宽 (ms)", action != Kind.Heavy && hasNormal);
            Optional(response, "perfectHalfWidthMs", "完美半宽 (ms)", action != Kind.Heavy);
            Optional(response, "preemptExtraDamageKey", "完美抢攻额外伤害键（我方技能）", action == Kind.Preempt);
            Items(response.FindPropertyRelative("steps"), "步骤",
                (s, i) => $"同时满足 {s.FindPropertyRelative("inputs").arraySize} 项",
                (s, i) => DrawStep(s, i, ranged ? CloseButtons : Buttons));
            Effect(response, "failure", "失败", kind, action == Kind.Preempt && kind == Kind.WeakMelee, ranged);
            if (hasNormal) Effect(response, "normal", action == Kind.Heavy ? "蓄力档 1（保持下限起）" : "普通", kind, ranged: ranged);
            var tiers = response.FindPropertyRelative("extraChargeTiers");
            if (action == Kind.Heavy || tiers.arraySize > 0)
                Items(tiers, "蓄力档", (t, i) => $"{t.FindPropertyRelative("minHoldMs").intValue} ms 起",
                    (t, i) =>
                    {
                        Field(t, "minHoldMs", "本档起点 (ms)");
                        Effect(t, "effect", "本档效果", Kind.Heavy);
                    }, firstIndex: 2);
            if (action != Kind.Heavy) Effect(response, "perfect", "完美", kind, ranged: ranged);
        }

        private static void DrawStep(Property step, int index, string[] buttons)
        {
            Optional(step, "maxGapMs", "最大间隔 (ms，0 不限)", index > 0);
            Items(step.FindPropertyRelative("inputs"), "输入",
                (input, i) => Label(input.FindPropertyRelative("operation"), Operations) +
                              Label(input.FindPropertyRelative("button"), buttons),
                (input, i) =>
                {
                    Choice(input, "button", "按键", buttons);
                    int op = Choice(input, "operation", "操作", Operations);
                    bool hold = op == (int)EngagementInputOperation.Hold;
                    Optional(input, "minHoldMs", "保持下限 (ms)", hold);
                    Optional(input, "maxHoldMs", "保持上限 (ms)", hold);
                });
        }

        private static void Effect(Property owner, string key, string title, Kind kind, bool weakKnockback = false,
            bool ranged = false)
        {
            var effect = owner.FindPropertyRelative(key);
            effect.isExpanded = EditorGUILayout.Foldout(effect.isExpanded, title, true);
            if (!effect.isExpanded) return;
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField("自身指做出应对的一方", EditorStyles.miniLabel);
                bool evade = kind == Kind.DuelEvade;
                var action = (ranged || kind == Kind.DuelShot || evade) && key != "timeout"
                    ? (Kind)owner.FindPropertyRelative("action").intValue : Kind.Invalid;
                bool retreat = action == Kind.Dash;
                bool shot = action == Kind.QuickShot || action == Kind.ChargedShot;
                bool incoming = kind == Kind.DuelShot ? key == "failure" || key == "timeout" :
                    !evade && (!ranged || (kind == Kind.IncomingAttack &&
                    (key == "failure" || key == "timeout" || (shot && key == "normal"))));
                bool charged = kind == Kind.DuelShot &&
                    owner.serializedObject.FindProperty("rule.chargedDuelShot").boolValue;
                bool chargedDamage = charged && (key == "normal" || (action == Kind.QuickShot && key == "perfect"));
                string damageLabel = charged && action == Kind.ChargedShot && key == "normal" ? "满蓄后自身最低承伤" :
                    charged && action == Kind.QuickShot && key == "perfect" ? "削弱后自身承伤" : "自身受到伤害";
                Optional(effect, "selfDamageKey", damageLabel + "键（敌方技能）", incoming || chargedDamage);
                Optional(effect, "selfApLoss", "自身受击削减 AP", incoming && !retreat);
                Optional(effect, "selfApPenalty", retreat ? "第二次失误扣 AP" : "自身失误扣 AP",
                    retreat ? key == "failure" : incoming);
                if (kind == Kind.ShieldAdvance || (ranged && kind == Kind.Defense))
                {
                    bool hit = (key == "normal" || key == "perfect") &&
                        owner.FindPropertyRelative("action").intValue == (int)Kind.ChargedShot;
                    Optional(effect, "enemyDamageKey", "满蓄附伤键（我方技能）", hit);
                    Optional(effect, "enemyApLoss", "满蓄时对方削减 AP", hit);
                }
                else
                {
                    bool hit = (!ranged && kind != Kind.DuelShot && !evade) || (shot && (key == "normal" || key == "perfect"));
                    Optional(effect, "enemyDamageKey", "对方受到伤害键（我方技能）", hit);
                    Optional(effect, "enemyApLoss", "对方受击削减 AP", hit);
                }
                Optional(effect, "riskGain", "反制增加 (百分点)",
                    kind != Kind.BreakAttack && kind != Kind.EnemyReload && !(evade && key == "timeout"));
                if (ranged)
                    Optional(effect, "advance", retreat ? "后撤格数（填负数）" : "击退格数（填负数）",
                        (retreat && key != "failure") || (kind == Kind.IncomingAttack && shot && key == "perfect"));
                else if (kind == Kind.Backstep && (key == "failure" || key == "timeout"))
                    Field(effect, "advance", "拉开距离（填负数）");
                else if (weakKnockback) Field(effect, "advance", "击退格数（负数后退）");
                else if (kind == Kind.IncomingShot) Field(effect, "advance", "位移格数（正进负退）");
                else if (kind == Kind.Rush || kind == Kind.ShieldAdvance) Field(effect, "advance", "敌人前进格数");
                else Optional(effect, "advance", "前进格数", kind == Kind.Dash || kind == Kind.EnemyReload);
            }
        }

        private static void Items(Property list, string name, Func<Property, int, string> summary,
            Action<Property, int> draw, Action<Property, int> onAdd = null, int firstIndex = 1, int maxCount = int.MaxValue)
        {
            for (int i = 0; i < list.arraySize; i++)
            {
                var item = list.GetArrayElementAtIndex(i);
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        item.isExpanded = EditorGUILayout.Foldout(item.isExpanded,
                            $"{name} {i + firstIndex}   {summary(item, i)}", true);
                        if (i > 0 && SmallButton("上移")) { list.MoveArrayElement(i, i - 1); return; }
                        if (i + 1 < list.arraySize && SmallButton("下移")) { list.MoveArrayElement(i, i + 1); return; }
                        if (SmallButton("移除")) { list.DeleteArrayElementAtIndex(i); return; }
                    }
                    if (item.isExpanded) draw(item, i);
                }
            }
            if (list.arraySize >= maxCount || !GUILayout.Button("添加" + name, EditorStyles.miniButton)) return;
            int next = list.arraySize++;
            var added = list.GetArrayElementAtIndex(next);
            added.isExpanded = true;
            onAdd?.Invoke(added, next);
        }

        private static bool SmallButton(string text) =>
            GUILayout.Button(text, EditorStyles.miniButton, GUILayout.Width(38));

        private static string Label(Property value, string[] labels) =>
            value.intValue >= 0 && value.intValue < labels.Length ? labels[value.intValue] : "无效";

        private static int Choice(Property owner, string key, string title, string[] labels)
        {
            var p = owner.FindPropertyRelative(key);
            p.intValue = EditorGUILayout.Popup(title, p.intValue, labels);
            return p.intValue;
        }

        private static void Field(Property owner, string key, string label) =>
            EditorGUILayout.PropertyField(owner.FindPropertyRelative(key), new GUIContent(label));

        // 修改类型后保留已有值的可见性，防止隐藏的旧参数无法修正。
        private static void Optional(Property owner, string key, string label, bool visible)
        {
            var p = owner.FindPropertyRelative(key);
            bool empty = p.propertyType == SerializedPropertyType.Float ? p.floatValue == 0 : p.intValue == 0;
            if (visible || !empty) EditorGUILayout.PropertyField(p, new GUIContent(visible ? label : label + "（需清零）"));
        }
    }
}
