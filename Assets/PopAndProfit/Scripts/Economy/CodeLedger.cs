using System;
using System.Collections.Generic;

namespace PopAndProfit
{
    public enum RedemptionStatus
    {
        Invalid, Unopened, Duplicate, Losing, Winning
    }

    public readonly struct RedemptionResult
    {
        public RedemptionStatus Status { get; }
        public int Reward { get; }
        public bool IsJackpot { get; }
        public bool Accepted => Status == RedemptionStatus.Losing || Status == RedemptionStatus.Winning;

        public RedemptionResult(RedemptionStatus status, int reward = 0, bool isJackpot = false)
        {
            Status = status;
            Reward = reward;
            IsJackpot = isJackpot;
        }
    }

    public sealed class CodeLedger
    {
        public const int GrandPrize = 1000000;
        private const int STARTER_REWARD = 3;
        private const float MINIMUM_CARRIER_HEIGHT = -20f;

        private sealed class Entry
        {
            public int Reward { get; set; }
            public bool Starter { get; set; }
            public bool IsOpened { get; set; }
            public bool IsSubmitted { get; set; }
            public int OpeningOrdinal { get; set; }
            public BottleCap Carrier { get; set; }
        }

        private readonly Dictionary<string, Entry> entries = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> unsubmittedOpenings = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Random random;
        private readonly GameRules rules;
        private bool starterAwarded;
        private bool starterRewardDeferred;
        private int jackpotOrdinal;
        private int promotionOpeningTarget;
        private string claimedJackpotCode;

        internal int ActiveStock { get; set; }
        public int PendingWins { get; private set; }
        public bool CampaignEnabled => promotionOpeningTarget > 0;
        public int PromotionOpeningTarget => promotionOpeningTarget;
        public int PromotionalOpenings { get; private set; }
        public int UniqueCodesChecked { get; private set; }
        public int BiggestReward { get; private set; }
        public decimal TotalWinnings { get; private set; }
        public bool JackpotClaimed => !string.IsNullOrEmpty(claimedJackpotCode);
        public string ClaimedJackpotCode => claimedJackpotCode;

        public CodeLedger(GameRules rules) : this(rules, new Random())
        {
        }

        internal CodeLedger(GameRules rules, Random random)
        {
            this.rules = rules;
            this.random = random;
            if (rules.MillionDollarCampaign)
            {
                promotionOpeningTarget = rules.PromotionOpeningTarget;
                int firstOpening = rules.FirstJackpotOpening;
                jackpotOrdinal = firstOpening + random.Next(promotionOpeningTarget - firstOpening + 1);
            }
        }

        public string RegisterBottle(bool starter = false)
        {
            string code;
            do
            {
                code = Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant();
            } while (entries.ContainsKey(code));

            entries.Add(code, new Entry
            {
                Starter = starter,
                Reward = CampaignEnabled || starter ? 0 : rules.RollReward(random.NextDouble())
            });
            return code;
        }

        public bool ContainsCode(string code)
        {
            return code != null && entries.ContainsKey(code);
        }

        public bool HasOpened(string code)
        {
            return code != null && entries.TryGetValue(code, out Entry entry) && entry.IsOpened;
        }

        internal void TrackCarrier(string code, BottleCap cap)
        {
            if (CampaignEnabled && code != null && cap != null && entries.TryGetValue(code, out Entry entry) && !entry.IsSubmitted)
            {
                entry.Carrier = cap;
                cap.SetRecoveryLedger(this);
            }
        }

        internal void UntrackCarrier(string code, BottleCap cap)
        {
            if (code != null && entries.TryGetValue(code, out Entry entry) && ReferenceEquals(entry.Carrier, cap))
            {
                entry.Carrier = null;
            }
        }

        public bool Reveal(string code)
        {
            if (code == null || !entries.TryGetValue(code, out Entry entry) || entry.IsOpened)
            {
                return false;
            }

            if (CampaignEnabled)
            {
                entry.OpeningOrdinal = ++PromotionalOpenings;
                entry.Reward = AssignCampaignReward(entry);
                unsubmittedOpenings.Add(code);
            }
            else if (entry.Starter)
            {
                entry.Reward = starterAwarded ? rules.RollReward(random.NextDouble()) : STARTER_REWARD;
                starterAwarded = true;
            }

            if (entry.Reward > 0)
            {
                PendingWins++;
            }
            entry.IsOpened = true;
            return true;
        }

        private int AssignCampaignReward(Entry entry)
        {
            bool qualifiesForStarterReward = !starterAwarded && (entry.Starter || starterRewardDeferred);
            if (entry.OpeningOrdinal == jackpotOrdinal)
            {
                starterRewardDeferred = qualifiesForStarterReward;
                return GrandPrize;
            }

            if (qualifiesForStarterReward)
            {
                starterAwarded = true;
                starterRewardDeferred = false;
                return STARTER_REWARD;
            }

            return rules.RollOrdinaryReward(random.NextDouble());
        }

        public bool TryGetRecoverableCode(out string code)
        {
            // All lost revealed codes can be checked so the recovery entry does not signal the reward.
            foreach (string candidate in unsubmittedOpenings)
            {
                BottleCap cap = entries[candidate].Carrier;
                if (cap == null || cap.transform.position.y < MINIMUM_CARRIER_HEIGHT)
                {
                    code = candidate;
                    return true;
                }
            }

            code = null;
            return false;
        }

        public RedemptionStatus? GetBlockReason(string code)
        {
            if (string.IsNullOrWhiteSpace(code) || !entries.TryGetValue(code.Trim(), out Entry entry))
            {
                return RedemptionStatus.Invalid;
            }

            if (!entry.IsOpened)
            {
                return RedemptionStatus.Unopened;
            }

            return entry.IsSubmitted ? RedemptionStatus.Duplicate : null;
        }

        public RedemptionResult Redeem(string code)
        {
            RedemptionStatus? blockReason = GetBlockReason(code);
            if (blockReason.HasValue)
            {
                return new RedemptionResult(blockReason.Value);
            }

            code = code.Trim();
            Entry entry = entries[code];
            entry.IsSubmitted = true;
            entry.Carrier = null;
            unsubmittedOpenings.Remove(code);
            UniqueCodesChecked++;
            if (entry.Reward > 0)
            {
                PendingWins--;
                BiggestReward = Math.Max(BiggestReward, entry.Reward);
                TotalWinnings += entry.Reward;
            }

            bool isJackpot = CampaignEnabled && entry.OpeningOrdinal == jackpotOrdinal;
            if (isJackpot)
            {
                claimedJackpotCode = code.ToUpperInvariant();
            }
            return new RedemptionResult(entry.Reward > 0 ? RedemptionStatus.Winning : RedemptionStatus.Losing, entry.Reward, isJackpot);
        }

        public CodeLedgerState CaptureState()
        {
            var records = new CodeLedgerEntryState[entries.Count];
            int index = 0;
            foreach (KeyValuePair<string, Entry> pair in entries)
            {
                records[index++] = new CodeLedgerEntryState
                {
                    code = pair.Key,
                    reward = pair.Value.Reward,
                    starter = pair.Value.Starter,
                    opened = pair.Value.IsOpened,
                    submitted = pair.Value.IsSubmitted,
                    openingOrdinal = pair.Value.OpeningOrdinal
                };
            }
            return new CodeLedgerState
            {
                promotionOpeningTarget = promotionOpeningTarget,
                jackpotOrdinal = jackpotOrdinal,
                promotionalOpenings = PromotionalOpenings,
                starterAwarded = starterAwarded,
                starterRewardDeferred = starterRewardDeferred,
                entries = records
            };
        }

        public void RestoreState(CodeLedgerState state)
        {
            if (!IsValidState(state))
            {
                throw new ArgumentException("Invalid code ledger state", nameof(state));
            }

            entries.Clear();
            unsubmittedOpenings.Clear();
            promotionOpeningTarget = state.promotionOpeningTarget;
            jackpotOrdinal = state.jackpotOrdinal;
            PromotionalOpenings = state.promotionalOpenings;
            starterAwarded = state.starterAwarded;
            starterRewardDeferred = state.starterRewardDeferred;
            claimedJackpotCode = null;

            ActiveStock = 0;
            PendingWins = 0;
            UniqueCodesChecked = 0;
            BiggestReward = 0;
            TotalWinnings = 0m;
            foreach (CodeLedgerEntryState record in state.entries)
            {
                entries.Add(record.code, new Entry
                {
                    Reward = record.reward,
                    Starter = record.starter,
                    IsOpened = record.opened,
                    IsSubmitted = record.submitted,
                    OpeningOrdinal = record.openingOrdinal
                });

                if (record.submitted)
                {
                    UniqueCodesChecked++;
                    BiggestReward = Math.Max(BiggestReward, record.reward);
                    TotalWinnings += record.reward;
                    if (CampaignEnabled && record.openingOrdinal == jackpotOrdinal)
                    {
                        claimedJackpotCode = record.code;
                    }
                }
                else if (record.opened)
                {
                    if (CampaignEnabled)
                    {
                        unsubmittedOpenings.Add(record.code);
                    }
                    if (record.reward > 0)
                    {
                        PendingWins++;
                    }
                }
            }
        }

        public static bool IsValidState(CodeLedgerState state)
        {
            if (state == null || state.entries == null ||
                state.promotionOpeningTarget < 0 || state.promotionalOpenings < 0 ||
                state.promotionalOpenings > state.entries.Length)
            {
                return false;
            }

            bool campaign = state.promotionOpeningTarget > 0;
            if (campaign ? state.jackpotOrdinal < 1 || state.jackpotOrdinal > state.promotionOpeningTarget :
                state.jackpotOrdinal != 0 || state.promotionalOpenings != 0)
            {
                return false;
            }

            if (state.starterRewardDeferred && (!campaign || state.starterAwarded ||
                state.promotionalOpenings < state.jackpotOrdinal))
            {
                return false;
            }

            var codes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var ordinals = new HashSet<int>();
            foreach (CodeLedgerEntryState record in state.entries)
            {
                if (!IsCodeIdentifier(record.code) || !codes.Add(record.code) || record.reward < 0 ||
                    record.submitted && !record.opened)
                {
                    return false;
                }
                if (!campaign || !record.opened)
                {
                    if (record.openingOrdinal != 0 || campaign && record.reward != 0)
                    {
                        return false;
                    }
                    continue;
                }

                bool isJackpot = record.openingOrdinal == state.jackpotOrdinal;
                if (record.openingOrdinal < 1 || record.openingOrdinal > state.promotionalOpenings ||
                    !ordinals.Add(record.openingOrdinal) || record.reward > GrandPrize ||
                    isJackpot != (record.reward == GrandPrize))
                {
                    return false;
                }
            }
            return ordinals.Count == state.promotionalOpenings;
        }

        private static bool IsCodeIdentifier(string code)
        {
            if (code == null || code.Length != 8)
            {
                return false;
            }
            foreach (char character in code)
            {
                if (!Uri.IsHexDigit(character))
                {
                    return false;
                }
            }
            return true;
        }
    }
}
