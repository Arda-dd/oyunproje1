using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Game.Editor.Setup
{
    /// <summary>
    /// Builds animation clips and an Animator Controller for a chef from the sprites in
    /// Assets/Art/Chefs/{Player|Opponent}. Existing assets are updated in place so their GUIDs stay stable.
    /// </summary>
    internal static class ChefArt
    {
        public const string Folder = "Assets/Art/Chefs";
        public const string BodyPath = "Body";

        private const float IdleFps = 8f;
        private const float WalkFps = 12f;
        private const float CookFps = 16f;
        private const float ThrowFps = 10f;
        private const float MoveThreshold = 0.15f;

        public sealed class Result
        {
            public Sprite IdleSprite;
            public RuntimeAnimatorController Controller;
        }

        /// <param name="character">"Player" or "Opponent" (folder name).</param>
        public static Result Ensure(string character)
        {
            string prefix = character.ToLowerInvariant();
            string spriteFolder = $"{Folder}/{character}";
            string animFolder = $"{Folder}/Animations/{character}";
            EditorSetupUtil.EnsureFolder(animFolder);

            Sprite[] idle = LoadFrames(spriteFolder, prefix, "idle", 6);
            Sprite[] walk = LoadFrames(spriteFolder, prefix, "walk", 8);
            Sprite[] hit = LoadFrames(spriteFolder, prefix, "hit", 3);
            Sprite[] jump = LoadFrames(spriteFolder, prefix, "jumpStart", 2);

            if (idle.Length == 0)
            {
                Debug.LogWarning($"[Setup] No chef sprites found in {spriteFolder}. Chef keeps the placeholder.");
                return null;
            }

            AnimationClip idleClip = EnsureClip($"{animFolder}/Idle.anim", idle, IdleFps, true);
            AnimationClip walkClip = EnsureClip($"{animFolder}/Walk.anim", Or(walk, idle), WalkFps, true);
            AnimationClip cookClip = EnsureClip($"{animFolder}/Cook.anim", idle, CookFps, true);
            AnimationClip frozenClip = EnsureClip($"{animFolder}/Frozen.anim",
                new[] { hit.Length > 1 ? hit[1] : idle[0] }, 1f, true);
            AnimationClip throwClip = EnsureClip($"{animFolder}/Throw.anim",
                Concat(Or(jump, idle), idle[0]), ThrowFps, false);

            var controller = EnsureController($"{animFolder}/{character}Chef.controller",
                idleClip, walkClip, cookClip, frozenClip, throwClip);

            return new Result { IdleSprite = idle[0], Controller = controller };
        }

        private static Sprite[] LoadFrames(string folder, string prefix, string anim, int count)
        {
            var frames = new List<Sprite>(count);
            for (int i = 0; i < count; i++)
            {
                Sprite sprite = ItemArt.LoadAsSprite($"{folder}/{prefix}_{anim}_{i}.png");
                if (sprite != null) frames.Add(sprite);
            }
            return frames.ToArray();
        }

        private static Sprite[] Or(Sprite[] frames, Sprite[] fallback) => frames.Length > 0 ? frames : fallback;

        private static Sprite[] Concat(Sprite[] frames, Sprite last)
        {
            var list = new List<Sprite>(frames) { last };
            return list.ToArray();
        }

        private static AnimationClip EnsureClip(string path, Sprite[] frames, float fps, bool loop)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, path);
            }

            clip.ClearCurves();
            clip.frameRate = fps;

            var keys = new ObjectReferenceKeyframe[frames.Length + 1];
            for (int i = 0; i < frames.Length; i++)
                keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = frames[i] };
            // Repeat the last frame so it is shown for a full frame before looping/ending.
            keys[frames.Length] = new ObjectReferenceKeyframe { time = frames.Length / fps, value = frames[frames.Length - 1] };

            var binding = EditorCurveBinding.PPtrCurve(BodyPath, typeof(SpriteRenderer), "m_Sprite");
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            EditorUtility.SetDirty(clip);
            return clip;
        }

        private static AnimatorController EnsureController(string path, AnimationClip idle, AnimationClip walk,
            AnimationClip cook, AnimationClip frozen, AnimationClip throwClip)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(path);

            foreach (AnimatorControllerParameter p in controller.parameters)
                controller.RemoveParameter(p);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("IsWorking", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsFrozen", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Throw", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            foreach (ChildAnimatorState child in sm.states) sm.RemoveState(child.state);
            foreach (AnimatorStateTransition t in sm.anyStateTransitions) sm.RemoveAnyStateTransition(t);

            AnimatorState idleState = sm.AddState("Idle");
            AnimatorState walkState = sm.AddState("Walk");
            AnimatorState cookState = sm.AddState("Cook");
            AnimatorState frozenState = sm.AddState("Frozen");
            AnimatorState throwState = sm.AddState("Throw");
            idleState.motion = idle;
            walkState.motion = walk;
            cookState.motion = cook;
            frozenState.motion = frozen;
            throwState.motion = throwClip;
            sm.defaultState = idleState;

            Snap(idleState.AddTransition(walkState)).AddCondition(AnimatorConditionMode.Greater, MoveThreshold, "Speed");
            Snap(walkState.AddTransition(idleState)).AddCondition(AnimatorConditionMode.Less, MoveThreshold, "Speed");
            Snap(idleState.AddTransition(cookState)).AddCondition(AnimatorConditionMode.If, 0f, "IsWorking");
            Snap(cookState.AddTransition(idleState)).AddCondition(AnimatorConditionMode.IfNot, 0f, "IsWorking");

            AnimatorStateTransition toFrozen = Snap(sm.AddAnyStateTransition(frozenState));
            toFrozen.AddCondition(AnimatorConditionMode.If, 0f, "IsFrozen");
            toFrozen.canTransitionToSelf = false;
            Snap(frozenState.AddTransition(idleState)).AddCondition(AnimatorConditionMode.IfNot, 0f, "IsFrozen");

            AnimatorStateTransition toThrow = Snap(sm.AddAnyStateTransition(throwState));
            toThrow.AddCondition(AnimatorConditionMode.If, 0f, "Throw");
            toThrow.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsFrozen");
            toThrow.canTransitionToSelf = false;
            AnimatorStateTransition throwEnd = throwState.AddTransition(idleState);
            throwEnd.hasExitTime = true;
            throwEnd.exitTime = 1f;
            throwEnd.duration = 0f;

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static AnimatorStateTransition Snap(AnimatorStateTransition t)
        {
            t.hasExitTime = false;
            t.duration = 0f;
            return t;
        }
    }
}
