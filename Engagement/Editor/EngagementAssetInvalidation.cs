using Game;
using Game.SequenceFrameAnimation;
using UnityEditor;

namespace TryGame.Engagement.Editor
{
    // 改动预制体、序列帧或正式表后，下一次预览必须重新验证。进行中的交战仍持有自己的快照。
    internal sealed class EngagementAssetInvalidation : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            foreach (var paths in new[] { imported, deleted, moved, movedFrom })
            {
                foreach (string path in paths)
                {
                    if (path.StartsWith("Assets/Resources/TryGameRefdataRes/", System.StringComparison.Ordinal)
                        || path.StartsWith("Assets/Resources/TryGameBuildRes/clip_sprite/", System.StringComparison.Ordinal)
                        || path.StartsWith("Assets/Resources/TryGameBuildRes/engagement/actions/", System.StringComparison.Ordinal))
                    {
                        SequenceFrameClipRuntimeCache.Clear();
                        return;
                    }
                }
            }
        }
    }
}
