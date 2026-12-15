namespace PopAndProfit
{
    public enum MachineStatus { WaitingForInput, Working, OutputBlocked, StorageFull, Idle }

    public interface IMachineStatus
    {
        MachineStatus Status { get; }
        int Count { get; }
        int Capacity { get; }
        MachineUpgrades Upgrades { get; }
    }
}
