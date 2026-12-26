#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.EditorTools
{
    /// <summary>
    /// 两个资源构建器共用场景层级约定。挂点由场景持有，重建预制体时只补运行时绑定。
    /// </summary>
    internal static class ExploreWorldSceneBindings
    {
        internal const string ScenePath =
            "Assets/Resources/TryGameBuildRes/scene/Home_01.unity";
        internal const string CameraType = "Game.HomeSceneCameraController";
        internal const string BootstrapType = "Game.TryGameRuntimeBootstrap";

        internal static void BindOrValidate(
            string runtimeTypeName,
            string worldName,
            string sceneRootName,
            string bootstrapField,
            bool bind)
        {
            Scene previousActive = SceneManager.GetActiveScene();
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            bool wasLoaded = scene.IsValid() && scene.isLoaded;
            try
            {
                if (!wasLoaded)
                {
                    scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
                }

                GameObject[] roots = scene.GetRootGameObjects();
                Transform world = roots.Single(root => root.name == "WorldRoot").transform;
                RequireChild(RequireChild(world, "HomeWorld"), "HomeSceneRoot");
                Transform explore = RequireChild(world, "ExploreWorld");
                Transform owner = RequireChild(world, worldName);
                Transform mount = RequireChild(owner, sceneRootName);
                Transform turnBattle = RequireChild(explore, "TurnBattleSceneRoot");
                Transform engagement = RequireChild(explore, "EngagementSceneRoot");
                Component camera = FindUniqueComponent(roots, CameraType);
                Component bootstrap = FindUniqueComponent(roots, BootstrapType);
                Component runtime = FindUniqueComponent(roots, runtimeTypeName, optional: bind);
                if (runtime != null && runtime.transform != owner)
                {
                    throw new InvalidOperationException(
                        $"{runtimeTypeName} must be attached to WorldRoot/{worldName}.");
                }

                // 其它编辑尚未保存时，禁止自动构建把整份场景一并写回。
                bool canWrite = bind && !scene.isDirty;
                if (runtime == null)
                {
                    if (!canWrite)
                    {
                        throw new InvalidOperationException($"Cannot add {runtimeTypeName} to a dirty scene.");
                    }
                    runtime = owner.gameObject.AddComponent(
                        BattlePreparationEditorUiFactory.ResolveRuntimeComponentType(runtimeTypeName));
                }

                bool changed = EnsureReference(runtime, "sceneRoot", mount, canWrite);
                changed |= EnsureReference(runtime, "sceneCameraController", camera, canWrite);
                changed |= EnsureReference(bootstrap, bootstrapField, runtime, canWrite);
                changed |= EnsureReference(bootstrap, "turnBattleSceneRoot", turnBattle, canWrite);
                changed |= EnsureReference(bootstrap, "engagementSceneRoot", engagement, canWrite);
                if (changed)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    if (!EditorSceneManager.SaveScene(scene))
                    {
                        throw new IOException($"Failed to save scene: {ScenePath}");
                    }
                }
            }
            finally
            {
                if (!wasLoaded && scene.IsValid() && scene.isLoaded)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
                if (previousActive.IsValid() && previousActive.isLoaded)
                {
                    SceneManager.SetActiveScene(previousActive);
                }
            }
        }

        private static Transform RequireChild(Transform parent, string name)
        {
            Transform[] matches = parent.Cast<Transform>().Where(child => child.name == name).ToArray();
            if (matches.Length != 1)
            {
                throw new InvalidOperationException(
                    $"Expected exactly one {parent.name}/{name}, found {matches.Length}.");
            }
            return matches[0];
        }

        private static Component FindUniqueComponent(
            GameObject[] roots,
            string typeName,
            bool optional = false)
        {
            Type type = BattlePreparationEditorUiFactory.ResolveRuntimeComponentType(typeName);
            Component[] matches = roots.SelectMany(root => root.GetComponentsInChildren(type, true)).ToArray();
            if (matches.Length == 0 && optional)
            {
                return null;
            }
            if (matches.Length != 1)
            {
                throw new InvalidOperationException(
                    $"Expected exactly one {typeName} in {ScenePath}, found {matches.Length}.");
            }
            return matches[0];
        }

        private static bool EnsureReference(
            Component component,
            string field,
            UnityEngine.Object expected,
            bool canWrite)
        {
            if (BattlePreparationEditorUiFactory.FindRequiredProperty(component, field)
                    .objectReferenceValue == expected)
            {
                return false;
            }
            if (!canWrite)
            {
                throw new InvalidOperationException(
                    $"{component.GetType().Name}.{field} must reference {expected.name}.");
            }
            BattlePreparationEditorUiFactory.SetObject(component, field, expected);
            return true;
        }
    }
}
#endif
