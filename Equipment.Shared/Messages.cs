namespace Equipment.Shared;

/// <summary>
/// 装置↔画面で使う1メッセージ。1行JSONで送る。
/// Type: start | stop | reset | status
/// State: Idle | Running | Stopped（主に status）
/// </summary>
public sealed record ProtocolMessage(
    string Type,
    string? State = null,
    double? Pressure = null,
    double? Temperature = null,
    int? StepIndex = null,
    string? StepName = null,
    string? Alarm = null);

public static class MessageTypes
{
    public const string Start = "start";
    public const string Stop = "stop";
    public const string Reset = "reset";
    public const string Status = "status";
}

public static class EquipmentStates
{
    public const string Idle = "Idle";
    public const string Running = "Running";
    public const string Stopped = "Stopped";
}
