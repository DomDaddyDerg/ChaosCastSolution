using System;
using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;

namespace ChaosCast.Helpers
{
    public class VotingManager
    {
        private readonly Dictionary<string, int> votes = new(StringComparer.OrdinalIgnoreCase);
        private string[] currentOptions;
        private string currentCategory;
        private string initiatingViewer;
        private string targetPlayer;
        private IServerPlayer targetServerPlayer;
        private IServerPlayer fromPlayer;
        private Action<string, string, IServerPlayer, string, string> executeAction;
        private ICoreServerAPI sapi;
        private long announceCallbackId;
        private long endCallbackId;
        private int announceIntervalMs;
        private int remainingSeconds;

        public bool IsVoteActive { get; private set; }
        public string ActiveVoteCategory => currentCategory;

        public bool StartVote(
            string category,
            string[] options,
            int durationSeconds,
            int announceIntervalSeconds,
            string viewer,
            string target,
            IServerPlayer targetSP,
            IServerPlayer from,
            ICoreServerAPI serverApi,
            Action<string, string, IServerPlayer, string, string> executeActionDelegate)
        {
            if (IsVoteActive) return false;

            currentCategory = category;
            currentOptions = options;
            initiatingViewer = viewer;
            targetPlayer = target;
            targetServerPlayer = targetSP;
            fromPlayer = from;
            executeAction = executeActionDelegate;
            sapi = serverApi;
            votes.Clear();
            IsVoteActive = true;
            remainingSeconds = durationSeconds;
            announceIntervalMs = announceIntervalSeconds * 1000;

            string optionList = FormatOptions();
            sapi.SendMessageToGroup(GlobalConstants.GeneralChatGroup,
                $"[VOTE] {viewer} started a {category} vote! Choose:\n{optionList}\n  Viewers: send vote action with 1-{options.Length}",
                EnumChatType.Notification);

            announceCallbackId = sapi.Event.RegisterCallback((dt) => AnnounceTally(), announceIntervalMs);
            endCallbackId = sapi.Event.RegisterCallback((dt) => EndVote(), durationSeconds * 1000);

            return true;
        }

        public bool CastVote(string viewer, int optionIndex)
        {
            if (!IsVoteActive) return false;
            if (optionIndex < 1 || optionIndex > currentOptions.Length) return false;

            votes[viewer] = optionIndex;
            return true;
        }

        public Dictionary<int, int> GetCurrentTally()
        {
            var tally = new Dictionary<int, int>();
            for (int i = 1; i <= currentOptions.Length; i++)
                tally[i] = 0;

            foreach (var kvp in votes)
            {
                if (tally.ContainsKey(kvp.Value))
                    tally[kvp.Value]++;
            }

            return tally;
        }

        private void AnnounceTally()
        {
            if (!IsVoteActive) return;

            remainingSeconds -= announceIntervalMs / 1000;
            if (remainingSeconds <= 0) return;

            var tally = GetCurrentTally();
            string tallyStr = string.Join(" | ", currentOptions.Select((opt, i) =>
                $"{opt}: {tally[i + 1]}"));

            sapi.SendMessageToGroup(GlobalConstants.GeneralChatGroup,
                $"[VOTE] {tallyStr} ({remainingSeconds}s remaining, {votes.Count} voters)",
                EnumChatType.Notification);

            announceCallbackId = sapi.Event.RegisterCallback((dt) => AnnounceTally(), announceIntervalMs);
        }

        public void EndVote()
        {
            if (!IsVoteActive) return;
            IsVoteActive = false;

            var tally = GetCurrentTally();
            int maxVotes = tally.Values.Max();

            if (votes.Count == 0 || maxVotes == 0)
            {
                sapi.SendMessageToGroup(GlobalConstants.GeneralChatGroup,
                    $"[VOTE] No votes were cast! Vote cancelled.",
                    EnumChatType.CommandError);
                Cleanup();
                return;
            }

            var winners = tally.Where(kvp => kvp.Value == maxVotes).Select(kvp => kvp.Key).ToList();
            int winnerIndex;
            if (winners.Count > 1)
            {
                var random = new Random();
                winnerIndex = winners[random.Next(winners.Count)];
            }
            else
            {
                winnerIndex = winners[0];
            }

            string winningOption = currentOptions[winnerIndex - 1];
            string tallyStr = string.Join(" | ", currentOptions.Select((opt, i) =>
                $"{opt}: {tally[i + 1]}"));

            string tieNote = winners.Count > 1 ? " (tiebreaker!)" : "";
            sapi.SendMessageToGroup(GlobalConstants.GeneralChatGroup,
                $"[VOTE] {winningOption.ToUpperInvariant()} wins with {maxVotes} votes{tieNote}! ({tallyStr})",
                EnumChatType.Notification);

            try
            {
                executeAction(winningOption.ToLowerInvariant(), targetPlayer, fromPlayer, initiatingViewer, string.Empty);
            }
            catch (Exception ex)
            {
                sapi.Logger.Error("[ChaosCast] Vote winning action '{0}' failed: {1}", winningOption, ex.Message);
            }

            Cleanup();
        }

        public void CancelVote()
        {
            if (!IsVoteActive) return;
            IsVoteActive = false;

            sapi.SendMessageToGroup(GlobalConstants.GeneralChatGroup,
                "[VOTE] Vote has been cancelled by an admin.",
                EnumChatType.CommandError);

            Cleanup();
        }

        private void Cleanup()
        {
            votes.Clear();
            currentOptions = null;
            currentCategory = null;
        }

        private string FormatOptions()
        {
            return string.Join("\n", currentOptions.Select((opt, i) =>
                $"  {i + 1}️⃣ {opt}"));
        }
    }
}
