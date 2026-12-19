using System;

namespace PopAndProfit
{
    [Serializable]
    public sealed class CodeLedgerState
    {
        public int promotionOpeningTarget;
        public int jackpotOrdinal;
        public int promotionalOpenings;
        public bool starterAwarded;
        public bool starterRewardDeferred;
        public CodeLedgerEntryState[] entries;
    }

    [Serializable]
    public struct CodeLedgerEntryState
    {
        public string code;
        public int reward;
        public bool starter;
        public bool opened;
        public bool submitted;
        public int openingOrdinal;
    }
}
