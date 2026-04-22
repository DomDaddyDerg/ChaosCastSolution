using System;
using Vintagestory.API.Server;

namespace ChaosCast.Helpers
{
    public static class CustomActionExecutor
    {
        private const int MaxAccumulatedDelayMs = 60_000;
        private const int MaxRepeatCount = 10;

        public static void Execute(
            string customActionId,
            CustomActionDefinition definition,
            string targetPlayer,
            IServerPlayer fromPlayer,
            string triggeringViewer,
            string extraData,
            ICoreServerAPI sapi,
            ChaosCastConfig config,
            KarmaManager karmaManager,
            Action<string, string, IServerPlayer, string, string> executeBuiltInAction)
        {
            if (definition.Steps == null || definition.Steps.Count == 0)
            {
                sapi.Logger.Warning("[CustomAction] '{0}' has no steps defined", customActionId);
                return;
            }

            int accumulatedDelay = 0;

            for (int i = 0; i < definition.Steps.Count; i++)
            {
                var step = definition.Steps[i];

                if (string.IsNullOrWhiteSpace(step.Action))
                    continue;

                accumulatedDelay += Math.Max(0, step.Delay);
                if (accumulatedDelay > MaxAccumulatedDelayMs)
                {
                    sapi.Logger.Warning("[CustomAction] '{0}' exceeded max delay ({1}ms) at step {2}, clamping",
                        customActionId, MaxAccumulatedDelayMs, i);
                    accumulatedDelay = MaxAccumulatedDelayMs;
                }

                int repeatCount = Math.Clamp(step.RepeatCount, 1, MaxRepeatCount);

                string stepTarget = ResolveStepTarget(step.OverrideTarget, targetPlayer, fromPlayer);
                string stepExtra = !string.IsNullOrWhiteSpace(step.ExtraData) ? step.ExtraData : extraData;

                int capturedDelay = accumulatedDelay;
                int capturedIndex = i;
                string capturedAction = step.Action.ToLowerInvariant();
                string capturedCondition = step.Condition;
                var capturedFailBehavior = step.ConditionFailBehavior;
                string capturedTarget = stepTarget;
                string capturedExtra = stepExtra;
                int capturedRepeat = repeatCount;

                if (capturedDelay <= 0)
                {
                    ExecuteStep(customActionId, capturedIndex, capturedAction, capturedCondition,
                        capturedFailBehavior, capturedTarget, fromPlayer, triggeringViewer, capturedExtra,
                        capturedRepeat, sapi, config, karmaManager, executeBuiltInAction);
                }
                else
                {
                    sapi.Event.RegisterCallback((dt) =>
                    {
                        ExecuteStep(customActionId, capturedIndex, capturedAction, capturedCondition,
                            capturedFailBehavior, capturedTarget, fromPlayer, triggeringViewer, capturedExtra,
                            capturedRepeat, sapi, config, karmaManager, executeBuiltInAction);
                    }, capturedDelay);
                }
            }
        }

        private static void ExecuteStep(
            string customActionId,
            int stepIndex,
            string action,
            string condition,
            ConditionFailBehavior failBehavior,
            string targetPlayer,
            IServerPlayer fromPlayer,
            string triggeringViewer,
            string extraData,
            int repeatCount,
            ICoreServerAPI sapi,
            ChaosCastConfig config,
            KarmaManager karmaManager,
            Action<string, string, IServerPlayer, string, string> executeBuiltInAction)
        {
            try
            {
                // Evaluate condition
                if (!string.IsNullOrWhiteSpace(condition))
                {
                    IServerPlayer conditionTarget = PlayerResolver.ResolveTarget(sapi, targetPlayer, fromPlayer, config, out _);

                    bool conditionMet = ConditionEvaluator.Evaluate(condition, conditionTarget, sapi, karmaManager);

                    if (!conditionMet)
                    {
                        if (failBehavior == ConditionFailBehavior.Abort)
                        {
                            sapi.Logger.Debug("[CustomAction] '{0}' step {1} condition '{2}' failed → aborting chain",
                                customActionId, stepIndex, condition);
                        }
                        else
                        {
                            sapi.Logger.Debug("[CustomAction] '{0}' step {1} condition '{2}' failed → skipping",
                                customActionId, stepIndex, condition);
                        }
                        return;
                    }
                }

                // Execute the built-in action (with repeats)
                for (int r = 0; r < repeatCount; r++)
                {
                    try
                    {
                        executeBuiltInAction(action, targetPlayer, fromPlayer, triggeringViewer, extraData);
                    }
                    catch (Exception ex)
                    {
                        sapi.Logger.Error("[CustomAction] '{0}' step {1} action '{2}' repeat {3} failed: {4}",
                            customActionId, stepIndex, action, r + 1, ex.Message);
                    }
                }
            }
            catch (Exception ex)
            {
                sapi.Logger.Error("[CustomAction] '{0}' step {1} error: {2}", customActionId, stepIndex, ex.Message);
            }
        }

        private static string ResolveStepTarget(string overrideTarget, string defaultTarget, IServerPlayer fromPlayer)
        {
            if (string.IsNullOrWhiteSpace(overrideTarget))
                return defaultTarget;

            return overrideTarget.ToLowerInvariant() switch
            {
                "self" => fromPlayer?.PlayerName ?? defaultTarget,
                _ => overrideTarget
            };
        }
    }
}
