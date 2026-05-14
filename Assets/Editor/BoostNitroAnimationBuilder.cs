#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace SpeedClone.EditorTools
{
    public static class BoostNitroAnimationBuilder
    {
        private const string OutputFolder = "Assets/Resources/Boost";
        private const string ClipPath = "Assets/Resources/Boost/Car1BoostNitro.anim";
        private const string ControllerPath = "Assets/Resources/Boost/Car1BoostNitro.controller";
        private static readonly string[] FramePaths =
        {
            "Assets/Modals/boot/animaiton/1.png",
            "Assets/Modals/boot/animaiton/2.png",
            "Assets/Modals/boot/animaiton/3.png",
            "Assets/Modals/boot/animaiton/4.png"
        };

        [MenuItem("Speed Clone/Build Car 1 Boost Animation")]
        public static void BuildCar1BoostAnimation()
        {
            EnsureFolder("Assets", "Resources");
            EnsureFolder("Assets/Resources", "Boost");

            List<Sprite> frames = FramePaths
                .Select(AssetDatabase.LoadAssetAtPath<Sprite>)
                .Where(sprite => sprite != null)
                .ToList();

            if (frames.Count == 0)
            {
                Debug.LogWarning("[SpeedClone] No boost sprites found in Assets/Modals/boot/animaiton.");
                return;
            }

            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipPath);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, ClipPath);
            }

            clip.frameRate = 18f;

            EditorCurveBinding spriteBinding = new EditorCurveBinding
            {
                type = typeof(SpriteRenderer),
                path = string.Empty,
                propertyName = "m_Sprite"
            };

            ObjectReferenceKeyframe[] keys = new ObjectReferenceKeyframe[frames.Count];
            for (int i = 0; i < frames.Count; i++)
            {
                keys[i] = new ObjectReferenceKeyframe
                {
                    time = i / clip.frameRate,
                    value = frames[i]
                };
            }

            AnimationUtility.SetObjectReferenceCurve(clip, spriteBinding, keys);
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            settings.stopTime = keys.Length / clip.frameRate;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);

            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            }

            AnimatorControllerLayer layer = controller.layers[0];
            AnimatorStateMachine stateMachine = layer.stateMachine;
            AnimatorState state = stateMachine.states.FirstOrDefault(entry => entry.state.name == "BoostLoop").state;
            if (state == null)
            {
                state = stateMachine.AddState("BoostLoop");
                stateMachine.defaultState = state;
            }

            state.motion = clip;
            EditorUtility.SetDirty(controller);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[SpeedClone] Car 1 boost animation and controller are ready.");
        }

        private static void EnsureFolder(string parent, string child)
        {
            string target = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(target))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }
    }
}
#endif
