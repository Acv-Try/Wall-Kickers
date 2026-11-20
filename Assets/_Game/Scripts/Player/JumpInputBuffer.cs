/// <summary>
/// Remembers a tap for a short time and tracks whether the pointer is still held.
/// Input arrives in Update but physics consumes it in FixedUpdate, so both need a window.
/// </summary>
public sealed class JumpInputBuffer
{
    private readonly float bufferTime;
    private float requestTime = float.NegativeInfinity;
    private int lastHeldFrame = int.MinValue;

    public JumpInputBuffer(float bufferTime)
    {
        this.bufferTime = bufferTime;
    }

    public void RegisterTap(float now, int frame)
    {
        requestTime = now;
        lastHeldFrame = frame;
    }

    public void RegisterHeld(int frame) => lastHeldFrame = frame;

    public bool HasRequest(float now) => now - requestTime <= bufferTime;

    public void Consume() => requestTime = float.NegativeInfinity;

    // The pointer counts as held if it was reported this frame or the one before.
    public bool IsHeld(int frame) => frame - lastHeldFrame <= 1;

    public void Clear()
    {
        requestTime = float.NegativeInfinity;
        lastHeldFrame = int.MinValue;
    }
}
