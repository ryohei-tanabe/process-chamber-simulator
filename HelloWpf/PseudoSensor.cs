namespace HelloWpf;

/// <summary>
/// 疑似センサ。画面とは独立して「今の値」と「1回分の更新」だけを持つ。
/// </summary>
public sealed class PseudoSensor
{
    public double Target { get; }
    public double Value { get; private set; }

    public PseudoSensor(double target = 100, double initialValue = 0)
    {
        Target = target;
        Value = initialValue;
    }

    /// <summary>1ティック分だけ値を進める。</summary>
    public void Tick()
    {
        Value += (Target - Value) * 0.1 + (Random.Shared.NextDouble() - 0.5);
    }

    public void Reset()
    {
        Value = 0;
    }
}
