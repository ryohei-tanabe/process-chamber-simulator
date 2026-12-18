using Equipment.Shared;

namespace Equipment.HardwareSim;

/// <summary>疑似チャンバ。圧力・温度を目標へ近づけ、固定2ステップのレシピを進める。</summary>
internal sealed class Chamber
{
    private static readonly RecipeStep[] Recipe =
    [
        new RecipeStep("Heat", 760, 150, 25),          // ① 加熱
        new RecipeStep("Depressurize", 10, 150, 25)  // ② 減圧
    ];

    private double _targetPressure = 760;
    private double _targetTemperature = 25;
    private int _stepIndex = -1;
    private int _stepTicksRemaining;

    public string State { get; private set; } = EquipmentStates.Idle;
    public double Pressure { get; private set; } = 760;
    public double Temperature { get; private set; } = 25;
    public int StepIndex => _stepIndex;
    public string Alarm { get; private set; } = "";

    public void Start()
    {
        if (State != EquipmentStates.Idle)
        {
            return;
        }

        State = EquipmentStates.Running;
        Alarm = "";
        _stepIndex = 0;
        ApplyCurrentStep();
    }

    public void Stop(string alarm = "")
    {
        State = EquipmentStates.Stopped;
        Alarm = alarm;
        _stepIndex = -1;
        _stepTicksRemaining = 0;
        _targetPressure = 760;
        _targetTemperature = 25;
    }

    public void Reset()
    {
        if (State != EquipmentStates.Stopped)
        {
            return;
        }

        State = EquipmentStates.Idle;
        Alarm = "";
        Pressure = 760;
        Temperature = 25;
        _targetPressure = 760;
        _targetTemperature = 25;
        _stepIndex = -1;
    }

    public void InjectPressureSpike()
    {
        Pressure = 1500;
        Console.WriteLine("[fault] pressure spiked to 1500");
    }

    public void Tick()
    {
        Pressure += (_targetPressure - Pressure) * 0.1 + (Random.Shared.NextDouble() - 0.5);
        Temperature += (_targetTemperature - Temperature) * 0.1 + (Random.Shared.NextDouble() - 0.5) * 0.2;

        if (State != EquipmentStates.Running || _stepIndex < 0)
        {
            return;
        }

        _stepTicksRemaining--;
        if (_stepTicksRemaining > 0)
        {
            return;
        }

        _stepIndex++;
        if (_stepIndex >= Recipe.Length)
        {
            State = EquipmentStates.Idle;
            Alarm = "";
            _stepIndex = -1;
            _targetPressure = 760;
            _targetTemperature = 25;
            Console.WriteLine("[recipe] completed → Idle");
            return;
        }

        ApplyCurrentStep();
    }

    public ProtocolMessage ToStatus() => new(
        Type: MessageTypes.Status,
        State: State,
        Pressure: Math.Round(Pressure, 1),
        Temperature: Math.Round(Temperature, 1),
        StepIndex: _stepIndex,
        StepName: CurrentStepName(),
        Alarm: Alarm);

    private string? CurrentStepName() =>
        _stepIndex >= 0 && _stepIndex < Recipe.Length ? Recipe[_stepIndex].Name : null;

    private void ApplyCurrentStep()
    {
        var step = Recipe[_stepIndex];
        _targetPressure = step.TargetPressure;
        _targetTemperature = step.TargetTemperature;
        _stepTicksRemaining = step.DurationTicks;
        Console.WriteLine($"[recipe] step {_stepIndex} {step.Name}: P→{step.TargetPressure}, T→{step.TargetTemperature}");
    }

    private sealed record RecipeStep(
        string Name,
        double TargetPressure,
        double TargetTemperature,
        int DurationTicks);
}
