#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Game.EditorTools
{
    /// <summary>
    /// 生成 2.0i 三栏搜刮 Addition 预制体。格子只是界面实例，
    /// 工具不会创建、复制或修改任何正式物品数据。
    /// </summary>
    internal static class BattleLootUiPrefabBuilder
    {
        private const string PrefabPath =
            "Assets/Resources/TryGameBuildRes/gui/ui_game/win_battle_loot.prefab";
        private const string Marker = "__BattleLootUi_v2_0i_6_accessible_grids";
        private const string MonoType = "Game.GUIMonoBattleLoot";
        private const string ItemViewType = "Game.BattleLootItemView";
        private const string ContainerCellType =
            "Game.BattleLootRobotContainerCellView";
        private const string LootSkillSlotType =
            "Game.BattleLootSkillSlotView";
        private const string LootSkillViewType =
            "Game.BattleLootSkillView";
        /// <summary>
        /// 重建当前 `BattleLootUiPrefabBuilder` 实例。
        /// </summary>

        [MenuItem("TryGame/战斗世界区/重建 2.0i 搜刮界面", false, 435)]
        private static void Rebuild()
        {
            GameObject root = BattlePreparationEditorUiFactory.NewUiObject(
                "win_battle_loot",
                null);
            try
            {
                BattlePreparationEditorUiFactory.Stretch(
                    root.GetComponent<RectTransform>());
                BattlePreparationEditorUiFactory.AddImage(
                    root,
                    new Color(0f, 0f, 0f, 0.68f),
                    null,
                    true);
                Component mono = BattlePreparationEditorUiFactory.AddRuntimeComponent(
                    root,
                    MonoType);

                GameObject panel = BattlePreparationEditorUiFactory.AddPanel(
                    "Panel",
                    root.transform,
                    new Color(0.025f, 0.045f, 0.08f, 0.98f),
                    true);
                BattlePreparationEditorUiFactory.Place(
                    panel.GetComponent<RectTransform>(),
                    new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f),
                    Vector2.zero,
                    new Vector2(1490f, 884f));

                Text title = BattlePreparationEditorUiFactory.AddTextChild(
                    "Title",
                    panel.transform,
                    "战利品",
                    30,
                    TextAnchor.MiddleLeft,
                    new Color(0.82f, 0.94f, 1f, 1f),
                    12f);
                BattlePreparationEditorUiFactory.SetRect(
                    title.rectTransform,
                    new Vector2(0f, 1f),
                    new Vector2(0.55f, 1f),
                    new Vector2(22f, -64f),
                    new Vector2(-12f, -14f));

                Text owner = BattlePreparationEditorUiFactory.AddTextChild(
                    "Owner",
                    panel.transform,
                    string.Empty,
                    16,
                    TextAnchor.MiddleLeft,
                    new Color(0.54f, 0.68f, 0.78f, 1f),
                    12f);
                BattlePreparationEditorUiFactory.SetRect(
                    owner.rectTransform,
                    new Vector2(0.55f, 1f),
                    new Vector2(0.82f, 1f),
                    new Vector2(0f, -62f),
                    new Vector2(0f, -16f));

                BattlePreparationEditorUiFactory.ButtonParts close =
                    BattlePreparationEditorUiFactory.AddButton(
                        "Close",
                        panel.transform,
                        "关闭",
                        new Color(0.24f, 0.34f, 0.45f, 1f),
                        18);
                BattlePreparationEditorUiFactory.SetRect(
                    close.Rect,
                    new Vector2(1f, 1f),
                    new Vector2(1f, 1f),
                    new Vector2(-154f, -58f),
                    new Vector2(-20f, -14f));

                // 左栏直接沿用机器人详情的身体装备位置，不再使用临时通用网格。
                Text playerEquipmentTitle = BattlePreparationEditorUiFactory.AddTextChild(
                    "PlayerEquipmentTitle",
                    panel.transform,
                    "装备",
                    21,
                    TextAnchor.MiddleLeft,
                    new Color(0.76f, 0.88f, 0.96f, 1f),
                    10f);
                BattlePreparationEditorUiFactory.SetRect(
                    playerEquipmentTitle.rectTransform,
                    new Vector2(0.02f, 0.90f),
                    new Vector2(0.32f, 0.90f),
                    new Vector2(10f, -24f),
                    new Vector2(-10f, 24f));
                RectTransform playerEquipmentRootObject =
                    BattlePreparationEditorUiFactory.NewRect(
                        "PlayerEquipmentSlots",
                        panel.transform,
                        new Vector2(0.02f, 0.385f),
                        new Vector2(0.32f, 0.876f),
                        Vector2.zero,
                        Vector2.zero);
                // 武器使用独立的左/右武器格，放在对应手部格的外侧，
                // 不再作为扩展格堆叠到装备区底部。
                var captions = new List<GUIMonoBattleLoot.Caption>();
                BattleLootEquipmentSlotView[] playerEquipmentSlots =
                    CreateEquipmentSlots(playerEquipmentRootObject, captions);

                Text skillTitle = BattlePreparationEditorUiFactory.AddTextChild(
                    "SkillTitle",
                    panel.transform,
                    "脑部技能",
                    20,
                    TextAnchor.MiddleLeft,
                    new Color(0.76f, 0.88f, 0.96f, 1f),
                    6f);
                BattlePreparationEditorUiFactory.SetRect(
                    skillTitle.rectTransform, new Vector2(0.02f, 0.34f), new Vector2(0.32f, 0.38f),
                    new Vector2(10f, 0f), new Vector2(-10f, 0f));
                GameObject skillSlotRootObject = CreateSkillGrid(
                    panel.transform, "SkillSlots", 0.245f, 0.34f);
                BattleLootSkillSlotView skillSlotTemplate =
                    CreateSkillSlotTemplate(
                        skillSlotRootObject.transform,
                        "SkillSlotTemplate");
                skillSlotTemplate.gameObject.SetActive(false);

                Text availableSkillTitle = BattlePreparationEditorUiFactory.AddTextChild(
                    "AvailableSkillTitle",
                    panel.transform,
                    "可用技能",
                    20,
                    TextAnchor.MiddleLeft,
                    new Color(0.76f, 0.88f, 0.96f, 1f),
                    4f);
                BattlePreparationEditorUiFactory.SetRect(
                    availableSkillTitle.rectTransform, new Vector2(0.02f, 0.204f), new Vector2(0.32f, 0.242f),
                    new Vector2(10f, 0f), new Vector2(-10f, 0f));
                GameObject availableSkillRootObject = CreateSkillGrid(
                    panel.transform, "AvailableSkills", 0.016f, 0.204f);
                BattleLootSkillView availableSkillTemplate =
                    CreateSkillTemplate(
                        availableSkillRootObject.transform,
                        "AvailableSkillTemplate");
                availableSkillTemplate.gameObject.SetActive(false);

                // 右栏不再把装备和物资拆成两个独立区域，而是复制左栏、
                // 中栏的布局顺序放进同一个纵向 ScrollRect。这样敌人装备多、
                // 背包格多时，玩家只需拖动右栏即可查看完整内容。
                BattlePreparationEditorUiFactory.ScrollParts rightScroll =
                    BattlePreparationEditorUiFactory.AddVerticalScroll(
                        "RightScroll",
                        panel.transform,
                        12f,
                        new Vector4(8f, 8f, 8f, 8f),
                        false,
                        Vector2.zero,
                        1);
                // 右栏 Content 的子项是带 LayoutElement 的固定高度区段。
                // AddVerticalScroll 为通用列表默认关闭 childControlHeight，
                // 会让这些区段退回到零高度并全部叠在 Content 顶部；这里必须
                // 让 VerticalLayoutGroup 读取每个区段的 preferredHeight。
                VerticalLayoutGroup rightContentLayout =
                    rightScroll.Content.GetComponent<VerticalLayoutGroup>();
                if (rightContentLayout != null)
                {
                    rightContentLayout.childControlHeight = true;
                    rightContentLayout.childForceExpandHeight = false;
                }
                BattlePreparationEditorUiFactory.SetRect(
                    rightScroll.ScrollRect.GetComponent<RectTransform>(),
                    new Vector2(0.68f, 0.06f),
                    new Vector2(1f, 0.90f),
                    new Vector2(10f, 8f),
                    new Vector2(-20f, -8f));

                // 右侧整块空白区域是统一的丢出落点。它放在格子 ScrollRect
                // 的下层：格子命中时仍优先执行移动/装备，只有松手处没有格子
                // 时才由运行时按这个 RectTransform 判定为丢出。
                RectTransform groundDropArea =
                    BattlePreparationEditorUiFactory.NewRect(
                        "GroundDropArea",
                        panel.transform,
                        new Vector2(0.68f, 0.06f),
                        new Vector2(1f, 0.90f),
                        new Vector2(10f, 8f),
                        new Vector2(-20f, -8f));
                BattlePreparationEditorUiFactory.AddImage(
                    groundDropArea.gameObject,
                    new Color(0.08f, 0.16f, 0.22f, 0.18f),
                    null,
                    true);
                groundDropArea.SetSiblingIndex(
                    rightScroll.ScrollRect.transform.GetSiblingIndex());

                RectTransform rightEquipmentSection = CreateRightSection(
                    rightScroll.Content,
                    "RightEquipmentSection",
                    "装备",
                    490f);
                RectTransform rightEquipmentRootObject =
                    BattlePreparationEditorUiFactory.NewRect(
                        "RightEquipmentSlots", rightEquipmentSection, new Vector2(.02f, 0f), new Vector2(.98f, 1f),
                        new Vector2(0f, 12f), new Vector2(0f, -42f));
                BattleLootEquipmentSlotView[] rightEquipmentSlots =
                    CreateEquipmentSlots(rightEquipmentRootObject, captions);

                RectTransform rightBackpackSection = CreateRightSection(
                    rightScroll.Content,
                    "RightBackpackSection",
                    "背包",
                    190f);
                RectTransform rightBackpackRootObject = CreateSectionGridRoot(
                    rightBackpackSection,
                    "RightBackpackItems",
                    4,
                    92f);
                BattleLootItemView rightBackpackTemplate = CreateItemTemplate(
                    rightBackpackRootObject,
                    "RightBackpackCellTemplate",
                    new Vector2(92f, 92f));
                rightBackpackTemplate.gameObject.SetActive(false);

                RectTransform rightChestRigSection = CreateRightSection(
                    rightScroll.Content,
                    "RightChestRigSection",
                    "胸挂",
                    190f);
                RectTransform rightChestRigRootObject = CreateSectionGridRoot(
                    rightChestRigSection,
                    "RightChestRigItems",
                    4,
                    92f);
                BattleLootItemView rightChestRigTemplate = CreateItemTemplate(
                    rightChestRigRootObject,
                    "RightChestRigCellTemplate",
                    new Vector2(92f, 92f));
                rightChestRigTemplate.gameObject.SetActive(false);

                RectTransform rightInsuranceSection = CreateRightSection(
                    rightScroll.Content,
                    "RightInsuranceBoxSection",
                    "保险箱",
                    190f);
                RectTransform rightInsuranceRootObject = CreateSectionGridRoot(
                    rightInsuranceSection,
                    "RightInsuranceBoxItems",
                    4,
                    92f);
                BattleLootItemView rightInsuranceTemplate = CreateItemTemplate(
                    rightInsuranceRootObject,
                    "RightInsuranceBoxCellTemplate",
                    new Vector2(92f, 92f));
                rightInsuranceTemplate.gameObject.SetActive(false);

                RectTransform mapItemsSection = CreateRightSection(
                    rightScroll.Content,
                    "MapItemsSection",
                    "物资点内容",
                    260f);
                RectTransform itemRootObject = CreateSectionGridRoot(
                    mapItemsSection,
                    "MapItems",
                    3,
                    122f);
                BattleLootItemView itemTemplate = CreateItemTemplate(
                    itemRootObject,
                    "ItemTemplate",
                    new Vector2(122f, 122f));
                itemTemplate.gameObject.SetActive(false);

                // 搜刮窗口打开后由运行时根据来源切换这些段；默认关闭，
                // 避免预制体加载的一瞬间把四个右栏段同时显示出来。
                rightEquipmentSection.gameObject.SetActive(false);
                rightBackpackSection.gameObject.SetActive(false);
                rightChestRigSection.gameObject.SetActive(false);
                rightInsuranceSection.gameObject.SetActive(false);
                mapItemsSection.gameObject.SetActive(false);

                // 中栏仍然是玩家自己的随身容器，顺序与仓库详情一致。
                Text backpackTitle = BattlePreparationEditorUiFactory.AddTextChild(
                    "BackpackTitle",
                    panel.transform,
                    "背包",
                    21,
                    TextAnchor.MiddleLeft,
                    new Color(0.76f, 0.88f, 0.96f, 1f),
                    8f);
                BattlePreparationEditorUiFactory.SetRect(
                    backpackTitle.rectTransform,
                    new Vector2(0.35f, 0.90f),
                    new Vector2(0.65f, 0.90f),
                    new Vector2(10f, -24f),
                    new Vector2(-10f, 24f));
                GameObject backpackRootObject = CreateContainerRoot(
                    panel.transform,
                    "BackpackItems",
                    new Vector2(0.35f, 0.62f),
                    new Vector2(0.65f, 0.883f));
                BattleLootRobotContainerCellView backpackCellTemplate =
                    CreateContainerCellTemplate(
                    backpackRootObject.transform,
                    "BackpackCellTemplate");
                backpackCellTemplate.gameObject.SetActive(false);

                Text chestRigTitle = BattlePreparationEditorUiFactory.AddTextChild(
                    "ChestRigTitle",
                    panel.transform,
                    "胸挂",
                    21,
                    TextAnchor.MiddleLeft,
                    new Color(0.76f, 0.88f, 0.96f, 1f),
                    8f);
                BattlePreparationEditorUiFactory.SetRect(
                    chestRigTitle.rectTransform,
                    new Vector2(0.35f, 0.60f),
                    new Vector2(0.65f, 0.60f),
                    new Vector2(10f, -24f),
                    new Vector2(-10f, 24f));
                GameObject chestRigRootObject = CreateContainerRoot(
                    panel.transform,
                    "ChestRigItems",
                    new Vector2(0.35f, 0.32f),
                    new Vector2(0.65f, 0.583f));
                BattleLootRobotContainerCellView chestRigCellTemplate =
                    CreateContainerCellTemplate(
                    chestRigRootObject.transform,
                    "ChestRigCellTemplate");
                chestRigCellTemplate.gameObject.SetActive(false);

                Text insuranceTitle = BattlePreparationEditorUiFactory.AddTextChild(
                    "InsuranceTitle",
                    panel.transform,
                    "保险箱",
                    21,
                    TextAnchor.MiddleLeft,
                    new Color(0.76f, 0.88f, 0.96f, 1f),
                    8f);
                BattlePreparationEditorUiFactory.SetRect(
                    insuranceTitle.rectTransform,
                    new Vector2(0.35f, 0.29f),
                    new Vector2(0.65f, 0.29f),
                    new Vector2(10f, -24f),
                    new Vector2(-10f, 24f));
                GameObject insuranceRootObject = CreateContainerRoot(
                    panel.transform,
                    "InsuranceItems",
                    new Vector2(0.35f, 0.025f),
                    new Vector2(0.65f, 0.273f));
                BattleLootRobotContainerCellView insuranceCellTemplate =
                    CreateContainerCellTemplate(
                    insuranceRootObject.transform,
                    "InsuranceCellTemplate");
                insuranceCellTemplate.gameObject.SetActive(false);

                GameObject dragLayerObject = BattlePreparationEditorUiFactory.NewUiObject(
                    "DragLayer",
                    panel.transform);
                // 拖拽层本身必须保持激活，运行时只开关 DragIcon；否则旧预制体
                // 即使打开了图标，父节点 inactive 仍然不会跟随鼠标绘制。
                dragLayerObject.SetActive(true);
                BattlePreparationEditorUiFactory.Stretch(
                    dragLayerObject.GetComponent<RectTransform>());
                dragLayerObject.transform.SetAsLastSibling();

                // 和仓库预制体保持相同的层级：DragLayer 是稳定的全屏坐标平面，
                // DragIcon 是其子节点。不能把图标 Image 直接挂在 DragLayer 上，
                // 否则移动图标时会连坐标基准一起移动，造成拖拽图标闪烁偏移。
                GameObject dragIconObject =
                    BattlePreparationEditorUiFactory.NewUiObject(
                        "DragIcon",
                        dragLayerObject.transform);
                Image dragIcon = BattlePreparationEditorUiFactory.AddImage(
                    dragIconObject,
                    Color.white,
                    null,
                    false,
                    true);
                BattlePreparationEditorUiFactory.Place(
                    dragIcon.rectTransform,
                    new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f),
                    Vector2.zero,
                    new Vector2(96f, 96f));
                dragIcon.raycastTarget = false;
                dragIconObject.SetActive(false);

                Text unavailable = BattlePreparationEditorUiFactory.AddTextChild(
                    "Unavailable",
                    panel.transform,
                    "战利品暂不可用",
                    20,
                    TextAnchor.MiddleCenter,
                    new Color(0.68f, 0.74f, 0.8f, 1f),
                    8f);
                BattlePreparationEditorUiFactory.Stretch(
                    unavailable.rectTransform,
                    20f);
                unavailable.gameObject.SetActive(false);

                var ui = (GUIMonoBattleLoot)mono;
                ui.panel = panel.GetComponent<RectTransform>();
                captions.Add(Caption(close.Text, "#UI_Common_Close"));
                captions.Add(Caption(playerEquipmentTitle, "#UI_RobotDetail_Equipment"));
                captions.Add(Caption(skillTitle, "#UI_BattleLoot_BrainSkills"));
                captions.Add(Caption(availableSkillTitle, "#UI_BattleLoot_AvailableSkills"));
                captions.Add(Caption(backpackTitle, "#UI_ItemLocation_Backpack"));
                captions.Add(Caption(chestRigTitle, "#UI_ItemLocation_ChestRig"));
                captions.Add(Caption(insuranceTitle, "#UI_ItemLocation_InsuranceBox"));
                captions.Add(Caption(SectionTitle(rightEquipmentSection), "#UI_RobotDetail_Equipment"));
                captions.Add(Caption(SectionTitle(rightBackpackSection), "#UI_ItemLocation_Backpack"));
                captions.Add(Caption(SectionTitle(rightChestRigSection), "#UI_ItemLocation_ChestRig"));
                captions.Add(Caption(SectionTitle(rightInsuranceSection), "#UI_ItemLocation_InsuranceBox"));
                captions.Add(Caption(SectionTitle(mapItemsSection), "#UI_BattleLoot_Contents"));
                ui.captions = captions.ToArray();

                BattlePreparationEditorUiFactory.SetObject(mono, "titleText", title);
                BattlePreparationEditorUiFactory.SetObject(mono, "ownerText", owner);
                BattlePreparationEditorUiFactory.SetObject(mono, "closeButton", close.Button);
                BattlePreparationEditorUiFactory.SetObject(mono, "closeButtonText", close.Text);
                BattlePreparationEditorUiFactory.SetObject(
                    mono,
                    "itemsScrollRoot",
                    rightScroll.ScrollRect.GetComponent<RectTransform>());
                BattlePreparationEditorUiFactory.SetObject(
                    mono,
                    "rightEquipmentSectionRoot",
                    rightEquipmentSection);
                BattlePreparationEditorUiFactory.SetObject(
                    mono,
                    "rightEquipmentRoot",
                    rightEquipmentRootObject);
                List<UnityEngine.Object> rightEquipmentSlotObjects =
                    new List<UnityEngine.Object>(rightEquipmentSlots.Length);
                for (int index = 0; index < rightEquipmentSlots.Length; index++)
                {
                    rightEquipmentSlotObjects.Add(rightEquipmentSlots[index]);
                }
                BattlePreparationEditorUiFactory.SetObjects(
                    mono,
                    "rightEquipmentSlots",
                    rightEquipmentSlotObjects);
                BattlePreparationEditorUiFactory.SetObject(
                    mono,
                    "rightBackpackSectionRoot",
                    rightBackpackSection);
                BattlePreparationEditorUiFactory.SetObject(
                    mono,
                    "rightBackpackRoot",
                    rightBackpackRootObject);
                BattlePreparationEditorUiFactory.SetObject(
                    mono,
                    "rightBackpackTemplate",
                    rightBackpackTemplate);
                BattlePreparationEditorUiFactory.SetObject(
                    mono,
                    "rightChestRigSectionRoot",
                    rightChestRigSection);
                BattlePreparationEditorUiFactory.SetObject(
                    mono,
                    "rightChestRigRoot",
                    rightChestRigRootObject);
                BattlePreparationEditorUiFactory.SetObject(
                    mono,
                    "rightChestRigTemplate",
                    rightChestRigTemplate);
                BattlePreparationEditorUiFactory.SetObject(
                    mono,
                    "rightInsuranceBoxSectionRoot",
                    rightInsuranceSection);
                BattlePreparationEditorUiFactory.SetObject(
                    mono,
                    "rightInsuranceBoxRoot",
                    rightInsuranceRootObject);
                BattlePreparationEditorUiFactory.SetObject(
                    mono,
                    "rightInsuranceBoxTemplate",
                    rightInsuranceTemplate);
                BattlePreparationEditorUiFactory.SetObject(
                    mono,
                    "mapItemsSectionRoot",
                    mapItemsSection);
                BattlePreparationEditorUiFactory.SetObject(
                    mono,
                    "groundDropArea",
                    groundDropArea);
                BattlePreparationEditorUiFactory.SetObject(
                    mono,
                    "playerEquipmentRoot",
                    playerEquipmentRootObject);
                List<UnityEngine.Object> playerEquipmentSlotObjects =
                    new List<UnityEngine.Object>(playerEquipmentSlots.Length);
                for (int index = 0; index < playerEquipmentSlots.Length; index++)
                {
                    playerEquipmentSlotObjects.Add(playerEquipmentSlots[index]);
                }
                BattlePreparationEditorUiFactory.SetObjects(
                    mono,
                    "playerEquipmentSlots",
                    playerEquipmentSlotObjects);
                BattlePreparationEditorUiFactory.SetObject(
                    mono,
                    "skillSlotRoot",
                    skillSlotRootObject.GetComponent<RectTransform>());
                BattlePreparationEditorUiFactory.SetObject(
                    mono,
                    "skillSlotTemplate",
                    skillSlotTemplate);
                BattlePreparationEditorUiFactory.SetObject(
                    mono,
                    "availableSkillRoot",
                    availableSkillRootObject.GetComponent<RectTransform>());
                BattlePreparationEditorUiFactory.SetObject(
                    mono,
                    "availableSkillTemplate",
                    availableSkillTemplate);
                BattlePreparationEditorUiFactory.SetObject(
                    mono,
                    "itemRoot",
                    itemRootObject.GetComponent<RectTransform>());
                BattlePreparationEditorUiFactory.SetObject(mono, "itemTemplate", itemTemplate);
                BattlePreparationEditorUiFactory.SetObject(
                    mono,
                    "backpackRoot",
                    backpackRootObject.GetComponent<RectTransform>());
                BattlePreparationEditorUiFactory.SetObject(
                    mono,
                    "backpackCellTemplate",
                    backpackCellTemplate);
                BattlePreparationEditorUiFactory.SetObject(
                    mono,
                    "chestRigRoot",
                    chestRigRootObject.GetComponent<RectTransform>());
                BattlePreparationEditorUiFactory.SetObject(
                    mono,
                    "chestRigCellTemplate",
                    chestRigCellTemplate);
                BattlePreparationEditorUiFactory.SetObject(
                    mono,
                    "insuranceBoxRoot",
                    insuranceRootObject.GetComponent<RectTransform>());
                BattlePreparationEditorUiFactory.SetObject(
                    mono,
                    "insuranceBoxCellTemplate",
                    insuranceCellTemplate);
                BattlePreparationEditorUiFactory.SetObject(
                    mono,
                    "dragLayer",
                    dragLayerObject.GetComponent<RectTransform>());
                BattlePreparationEditorUiFactory.SetObject(
                    mono,
                    "dragIcon",
                    dragIcon);
                BattlePreparationEditorUiFactory.SetObject(mono, "unavailableText", unavailable);
                BattlePreparationEditorUiFactory.AddBuilderMarker(root, Marker);
                BattlePreparationEditorUiFactory.SavePrefab(root, PrefabPath);
                Debug.Log($"[BattleLootUiPrefabBuilder] 已生成 {PrefabPath}");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }
        private static GUIMonoBattleLoot.Caption Caption(Text target, string key)
        {
            return new GUIMonoBattleLoot.Caption { target = target, languageKey = key };
        }

        private static Text SectionTitle(RectTransform section)
        {
            return section.Find("Title").GetComponent<Text>();
        }

        private static BattleLootEquipmentSlotView[] CreateEquipmentSlots(
            RectTransform parent, List<GUIMonoBattleLoot.Caption> captions)
        {
            // 固定面板位置仅供预览，运行时优先用机器人实际槽位定义的名称。
            var layout = new (int slot, string label, string key, float x, float y)[]
            {
                (9, "脑部", "#RobotPosition_Brain", .5f, .875f),
                (1, "头部", "#RobotPosition_Head", .5f, .625f),
                (2, "上身", "#RobotPosition_Body", .5f, .375f),
                (3, "左手", "#RobotPosition_LeftHand", .3f, .375f),
                (4, "右手", "#RobotPosition_RightHand", .7f, .375f),
                (10, "左武器", "#RobotPosition_LeftWeapon", .1f, .375f),
                (11, "右武器", "#RobotPosition_RightWeapon", .9f, .375f),
                (5, "左腿", "#RobotPosition_LeftLeg", .36f, .125f),
                (6, "右腿", "#RobotPosition_RightLeg", .64f, .125f),
                (7, "背包", "#RobotPosition_Backpack", .1f, .75f),
                (8, "胸挂", "#RobotPosition_ChestRig", .9f, .75f),
            };
            var slots = new BattleLootEquipmentSlotView[layout.Length];
            for (int index = 0; index < slots.Length; index++)
            {
                var entry = layout[index];
                var slot = CreateEquipmentSlot(parent, $"Equipment_{entry.slot}", entry.slot, entry.label);
                BattlePreparationEditorUiFactory.Place(
                    slot.GetComponent<RectTransform>(), new Vector2(entry.x, entry.y),
                    new Vector2(.5f, .5f), Vector2.zero, new Vector2(76f, 96f));
                captions.Add(Caption(slot.positionNameText, entry.key));
                slots[index] = slot;
            }
            return slots;
        }

        /// <summary>
        /// 创建容器根节点。
        /// </summary>

        private static GameObject CreateContainerRoot(
            Transform parent,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax)
        {
            // 这里直接复用仓库 BuildContainerGrid 的滚动容器结构：
            // 搜刮格仍然使用自己的 BattleLootRobotContainerCellView，
            // 这样可以在同一套仓库布局上增加搜索遮罩和搜刮拖拽，而不会再造
            // 一套容易出现锚点/ContentSizeFitter 尺寸问题的容器。
            GameObject panel = BattlePreparationEditorUiFactory.NewUiObject(name, parent);
            BattlePreparationEditorUiFactory.SetRect(
                panel.GetComponent<RectTransform>(),
                anchorMin,
                anchorMax,
                new Vector2(8f, 8f),
                new Vector2(-8f, -8f));
            BattlePreparationEditorUiFactory.AddImage(
                panel,
                BattlePreparationEditorUiFactory.PanelLightColor,
                null,
                true);
            // 容器标题已在栏外，内部只保留可滚动格子。
            var scroll = BattlePreparationEditorUiFactory.AddVerticalScroll(
                "CellsScroll", panel.transform, 7f, new Vector4(8f, 8f, 8f, 8f),
                true, new Vector2(74f, 74f), 5);
            BattlePreparationEditorUiFactory.Stretch(scroll.ScrollRect.GetComponent<RectTransform>());
            scroll.Content.GetComponent<GridLayoutGroup>().childAlignment = TextAnchor.UpperCenter;
            return scroll.Content.gameObject;
        }

        /// <summary>
        /// 创建右栏统一滚动内容中的一个固定段。段高度由运行时按容器容量
        /// 微调，标题和格子都留在同一 Content 下，避免嵌套 ScrollRect 抢夺滚轮。
        /// </summary>
        private static RectTransform CreateRightSection(
            Transform parent,
            string name,
            string title,
            float preferredHeight)
        {
            GameObject section = BattlePreparationEditorUiFactory.NewUiObject(
                name,
                parent);
            RectTransform sectionRect = section.GetComponent<RectTransform>();
            BattlePreparationEditorUiFactory.AddImage(
                section,
                BattlePreparationEditorUiFactory.PanelLightColor,
                null,
                true);
            LayoutElement layout = section.AddComponent<LayoutElement>();
            layout.minHeight = preferredHeight;
            layout.preferredHeight = preferredHeight;
            layout.flexibleHeight = 0f;

            Text label = BattlePreparationEditorUiFactory.AddTextChild(
                "Title",
                section.transform,
                title,
                18,
                TextAnchor.MiddleLeft,
                BattlePreparationEditorUiFactory.AccentColor,
                8f);
            BattlePreparationEditorUiFactory.SetRect(
                label.rectTransform,
                new Vector2(0.02f, 1f), new Vector2(0.98f, 1f),
                new Vector2(4f, -40f), new Vector2(-4f, -2f));
            return sectionRect;
        }
        /// <summary>
        /// 创建区段网格根节点。
        /// </summary>

        private static RectTransform CreateSectionGridRoot(
            Transform section,
            string name,
            int columnCount,
            float cellSize)
        {
            GameObject root = BattlePreparationEditorUiFactory.NewUiObject(
                name,
                section);
            RectTransform rect = root.GetComponent<RectTransform>();
            BattlePreparationEditorUiFactory.SetRect(
                rect,
                new Vector2(0.02f, 0f), new Vector2(0.98f, 1f),
                new Vector2(0f, 12f), new Vector2(0f, -42f));
            GridLayoutGroup grid = root.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(cellSize, cellSize);
            grid.spacing = new Vector2(7f, 7f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = Mathf.Max(1, columnCount);
            grid.childAlignment = TextAnchor.UpperCenter;
            return rect;
        }
        /// <summary>
        /// 创建装备槽位。
        /// </summary>

        private static BattleLootEquipmentSlotView CreateEquipmentSlot(
            Transform parent,
            string name,
            int layoutSlotId,
            string label)
        {
            GameObject slot = BattlePreparationEditorUiFactory.NewUiObject(name, parent);
            Image background = BattlePreparationEditorUiFactory.AddImage(
                slot,
                new Color(0.12f, 0.18f, 0.24f, 1f),
                null,
                false);

            GameObject iconObject = BattlePreparationEditorUiFactory.NewUiObject(
                "Icon",
                slot.transform);
            BattlePreparationEditorUiFactory.Stretch(
                iconObject.GetComponent<RectTransform>(),
                8f);
            Image icon = BattlePreparationEditorUiFactory.AddImage(
                iconObject,
                Color.white,
                null,
                false,
                true);

            GameObject highlightObject = BattlePreparationEditorUiFactory.NewUiObject(
                "DropHighlight",
                slot.transform);
            BattlePreparationEditorUiFactory.Stretch(
                highlightObject.GetComponent<RectTransform>(),
                0f);
            Image dropHighlight = BattlePreparationEditorUiFactory.AddImage(
                highlightObject,
                new Color(0.22f, 0.92f, 0.42f, 0.72f),
                null,
                false);
            dropHighlight.raycastTarget = false;
            highlightObject.SetActive(false);

            AddCaptionBackground(slot.transform, .72f, 1f);
            Text positionName = BattlePreparationEditorUiFactory.AddTextChild(
                "PositionName",
                slot.transform,
                label,
                11,
                TextAnchor.UpperCenter,
                new Color(0.86f, 0.92f, 0.96f, 1f),
                2f);
            BattlePreparationEditorUiFactory.SetRect(
                positionName.rectTransform,
                new Vector2(0f, 0.72f), new Vector2(1f, 1f),
                new Vector2(1f, 0f), new Vector2(-1f, -1f));
            FitCaption(positionName, 10, 15);
            BattlePreparationEditorUiFactory.SetRect(icon.rectTransform, Vector2.zero, new Vector2(1f, .72f),
                new Vector2(4f, 3f), new Vector2(-4f, 0f));

            Text cell = BattlePreparationEditorUiFactory.AddTextChild(
                "Cell",
                slot.transform,
                string.Empty,
                11,
                TextAnchor.LowerLeft,
                Color.white,
                3f);
            BattleLootEquipmentSlotView view =
                (BattleLootEquipmentSlotView)
                    BattlePreparationEditorUiFactory.AddRuntimeComponent(
                        slot,
                        "Game.BattleLootEquipmentSlotView");
            view.EditorConfigure(
                layoutSlotId,
                background,
                icon,
                null,
                positionName,
                cell,
                dropHighlight);
            return view;
        }
        private static GameObject CreateSkillGrid(
            Transform parent, string name, float bottom, float top)
        {
            var scroll = BattlePreparationEditorUiFactory.AddVerticalScroll(
                name, parent, 6f, new Vector4(4f, 4f, 4f, 4f), true, new Vector2(66f, 66f), 6);
            scroll.ScrollRect.GetComponent<Image>().color = BattlePreparationEditorUiFactory.PanelLightColor;
            BattlePreparationEditorUiFactory.SetRect(
                scroll.ScrollRect.GetComponent<RectTransform>(),
                new Vector2(.02f, bottom), new Vector2(.32f, top), Vector2.zero, Vector2.zero);
            scroll.Content.GetComponent<GridLayoutGroup>().childAlignment = TextAnchor.UpperCenter;
            return scroll.Content.gameObject;
        }

        private static void AddCaptionBackground(Transform root, float bottom, float top)
        {
            RectTransform rect = BattlePreparationEditorUiFactory.NewRect(
                "CaptionBar", root, new Vector2(0f, bottom), new Vector2(1f, top), Vector2.zero, Vector2.zero);
            var image = BattlePreparationEditorUiFactory.AddImage(
                rect.gameObject, new Color(.035f, .075f, .12f, .93f), null, false);
            image.raycastTarget = false;
        }

        private static void FitCaption(Text value, int min, int max)
        {
            value.supportRichText = false;
            value.alignment = TextAnchor.MiddleCenter;
            value.resizeTextForBestFit = true;
            value.resizeTextMinSize = min;
            value.resizeTextMaxSize = max;
            value.fontSize = max;
            var shadow = value.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(.015f, .03f, .06f, 1f);
            shadow.effectDistance = new Vector2(1f, -1f);
        }

        private static void LayoutSkill(Image icon, Text name)
        {
            BattlePreparationEditorUiFactory.SetRect(icon.rectTransform,
                new Vector2(0f, .35f), Vector2.one, new Vector2(6f, 0f), new Vector2(-6f, -2f));
            BattlePreparationEditorUiFactory.SetRect(name.rectTransform,
                Vector2.zero, new Vector2(1f, .35f), new Vector2(1f, 1f), new Vector2(-1f, 0f));
            FitCaption(name, 8, 12);
        }

        private static BattleLootRobotContainerCellView CreateContainerCellTemplate(
            Transform parent,
            string name)
        {
            GameObject cell = BattlePreparationEditorUiFactory.NewUiObject(name, parent);
            BattlePreparationEditorUiFactory.Place(
                cell.GetComponent<RectTransform>(),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(62f, 62f));
            Image background = BattlePreparationEditorUiFactory.AddImage(
                cell,
                new Color(0.12f, 0.18f, 0.24f, 1f),
                null,
                false);

            GameObject iconObject = BattlePreparationEditorUiFactory.NewUiObject(
                "Icon",
                cell.transform);
            BattlePreparationEditorUiFactory.Stretch(
                iconObject.GetComponent<RectTransform>(),
                10f);
            Image icon = BattlePreparationEditorUiFactory.AddImage(
                iconObject,
                Color.white,
                null,
                false,
                true);

            GameObject maskObject = BattlePreparationEditorUiFactory.NewUiObject(
                "Mask",
                cell.transform);
            BattlePreparationEditorUiFactory.Stretch(
                maskObject.GetComponent<RectTransform>(),
                0f);
            Image mask = BattlePreparationEditorUiFactory.AddImage(
                maskObject,
                new Color(0.035f, 0.065f, 0.095f, 1f),
                null,
                false);

            GameObject highlightObject = BattlePreparationEditorUiFactory.NewUiObject(
                "Highlight",
                cell.transform);
            BattlePreparationEditorUiFactory.Stretch(
                highlightObject.GetComponent<RectTransform>(),
                0f);
            Image highlight = BattlePreparationEditorUiFactory.AddImage(
                highlightObject,
                new Color(0.22f, 0.92f, 0.42f, 0.72f),
                null,
                false);
            highlight.raycastTarget = false;
            highlightObject.SetActive(false);

            Text cellText = BattlePreparationEditorUiFactory.AddTextChild(
                "Cell",
                cell.transform,
                string.Empty,
                13,
                TextAnchor.UpperLeft,
                Color.white,
                4f);
            BattleLootRobotContainerCellView view =
                (BattleLootRobotContainerCellView)
                    BattlePreparationEditorUiFactory.AddRuntimeComponent(
                        cell,
                        ContainerCellType);
            view.EditorConfigure(background, icon, mask, highlight, cellText);
            return view;
        }
        /// <summary>
        /// 创建物品模板。
        /// </summary>

        private static BattleLootItemView CreateItemTemplate(
            Transform parent,
            string name,
            Vector2 size)
        {
            GameObject item = BattlePreparationEditorUiFactory.NewUiObject(name, parent);
            BattlePreparationEditorUiFactory.Place(
                item.GetComponent<RectTransform>(),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                size);
            Image background = BattlePreparationEditorUiFactory.AddImage(
                item,
                new Color(0.15f, 0.24f, 0.32f, 1f),
                null,
                false);

            GameObject iconObject = BattlePreparationEditorUiFactory.NewUiObject("Icon", item.transform);
            BattlePreparationEditorUiFactory.Stretch(iconObject.GetComponent<RectTransform>(), 12f);
            Image icon = BattlePreparationEditorUiFactory.AddImage(iconObject, Color.white, null, false, true);

            GameObject maskObject = BattlePreparationEditorUiFactory.NewUiObject("Mask", item.transform);
            BattlePreparationEditorUiFactory.Stretch(maskObject.GetComponent<RectTransform>(), 0f);
            Image mask = BattlePreparationEditorUiFactory.AddImage(
                maskObject,
                new Color(0.035f, 0.065f, 0.095f, 1f),
                null,
                false);

            AddCaptionBackground(item.transform, 0f, .45f);
            GameObject progressObject = BattlePreparationEditorUiFactory.NewUiObject("Progress", item.transform);
            BattlePreparationEditorUiFactory.SetRect(
                progressObject.GetComponent<RectTransform>(),
                new Vector2(0.08f, 0.3f),
                new Vector2(0.92f, 0.4f),
                Vector2.zero,
                Vector2.zero);
            Image progress = BattlePreparationEditorUiFactory.AddImage(
                progressObject,
                new Color(0.2f, 0.75f, 1f, 0.95f),
                null,
                false);
            progress.type = Image.Type.Filled;
            progress.fillMethod = Image.FillMethod.Horizontal;
            progress.fillOrigin = 0;
            progress.fillAmount = 0f;
            progressObject.SetActive(false);

            Text cell = BattlePreparationEditorUiFactory.AddTextChild(
                "Cell",
                item.transform,
                string.Empty,
                13,
                TextAnchor.UpperLeft,
                Color.white,
                4f);
            Text state = BattlePreparationEditorUiFactory.AddTextChild(
                "State",
                item.transform,
                string.Empty,
                13,
                TextAnchor.LowerCenter,
                Color.white,
                4f);
            Text nameText = BattlePreparationEditorUiFactory.AddTextChild(
                "Name",
                item.transform,
                string.Empty,
                11,
                TextAnchor.LowerLeft,
                Color.white,
                4f);
            BattlePreparationEditorUiFactory.SetRect(icon.rectTransform,
                new Vector2(.08f, .43f), new Vector2(.92f, .96f), Vector2.zero, Vector2.zero);
            BattlePreparationEditorUiFactory.SetRect(state.rectTransform,
                Vector2.zero, new Vector2(1f, .19f), new Vector2(1f, 1f), new Vector2(-1f, 0f));
            BattlePreparationEditorUiFactory.SetRect(nameText.rectTransform,
                new Vector2(0f, .19f), new Vector2(1f, .45f), new Vector2(1f, 0f), new Vector2(-1f, 0f));
            FitCaption(state, 10, 14);
            FitCaption(nameText, 9, 14);
            BattleLootItemView view = (BattleLootItemView)
                BattlePreparationEditorUiFactory.AddRuntimeComponent(item, ItemViewType);
            view.EditorConfigure(background, icon, mask, progress, nameText, state, cell);
            return view;
        }
        /// <summary>
        /// 创建技能槽位模板。
        /// </summary>

        private static BattleLootSkillSlotView CreateSkillSlotTemplate(
            Transform parent,
            string name)
        {
            GameObject slot = BattlePreparationEditorUiFactory.NewUiObject(name, parent);
            BattlePreparationEditorUiFactory.Place(
                slot.GetComponent<RectTransform>(),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(52f, 52f));
            Image background = BattlePreparationEditorUiFactory.AddImage(
                slot,
                new Color(0.12f, 0.18f, 0.24f, 1f),
                null,
                false);
            GameObject iconObject = BattlePreparationEditorUiFactory.NewUiObject(
                "Icon",
                slot.transform);
            BattlePreparationEditorUiFactory.Stretch(
                iconObject.GetComponent<RectTransform>(),
                7f);
            Image icon = BattlePreparationEditorUiFactory.AddImage(
                iconObject,
                Color.white,
                null,
                false,
                true);
            GameObject highlightObject = BattlePreparationEditorUiFactory.NewUiObject(
                "Highlight",
                slot.transform);
            BattlePreparationEditorUiFactory.Stretch(
                highlightObject.GetComponent<RectTransform>(),
                0f);
            Image highlight = BattlePreparationEditorUiFactory.AddImage(
                highlightObject,
                new Color(0.22f, 0.92f, 0.42f, 0.72f),
                null,
                false);
            highlight.raycastTarget = false;
            highlightObject.SetActive(false);
            Text slotText = BattlePreparationEditorUiFactory.AddTextChild(
                "Slot",
                slot.transform,
                string.Empty,
                11,
                TextAnchor.UpperLeft,
                Color.white,
                2f);
            Text nameText = BattlePreparationEditorUiFactory.AddTextChild(
                "Name",
                slot.transform,
                string.Empty,
                8,
                TextAnchor.LowerCenter,
                Color.white,
                1f);
            BattleLootSkillSlotView view =
                (BattleLootSkillSlotView)
                    BattlePreparationEditorUiFactory.AddRuntimeComponent(
                        slot,
                        LootSkillSlotType);
            LayoutSkill(icon, nameText);
            view.EditorConfigure(1, background, icon, highlight, slotText, nameText);
            return view;
        }
        /// <summary>
        /// 创建技能模板。
        /// </summary>

        private static BattleLootSkillView CreateSkillTemplate(
            Transform parent,
            string name)
        {
            GameObject skill = BattlePreparationEditorUiFactory.NewUiObject(name, parent);
            BattlePreparationEditorUiFactory.Place(
                skill.GetComponent<RectTransform>(),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(52f, 52f));
            Image background = BattlePreparationEditorUiFactory.AddImage(
                skill,
                new Color(0.12f, 0.18f, 0.24f, 1f),
                null,
                false);
            GameObject iconObject = BattlePreparationEditorUiFactory.NewUiObject(
                "Icon",
                skill.transform);
            BattlePreparationEditorUiFactory.Stretch(
                iconObject.GetComponent<RectTransform>(),
                7f);
            Image icon = BattlePreparationEditorUiFactory.AddImage(
                iconObject,
                Color.white,
                null,
                false,
                true);
            Text nameText = BattlePreparationEditorUiFactory.AddTextChild(
                "Name",
                skill.transform,
                string.Empty,
                8,
                TextAnchor.LowerCenter,
                Color.white,
                1f);
            BattleLootSkillView view =
                (BattleLootSkillView)
                    BattlePreparationEditorUiFactory.AddRuntimeComponent(
                        skill,
                        LootSkillViewType);
            LayoutSkill(icon, nameText);
            view.EditorConfigure(background, icon, nameText);
            return view;
        }
    }
}
#endif
