namespace Astralum.Astronomy.Physics.Time
{
  /// <summary>
  /// Defines the absolute game tick at which a stellar system's initial astronomical state is established.
  /// </summary>
  public readonly struct AstronomicalEpoch
  {
    public readonly long AbsoluteTicks;

    public AstronomicalEpoch(long absoluteTicks)
    {
      AbsoluteTicks = absoluteTicks;
    }

    public long ElapsedTicksAt(long absoluteTicks)
    {
      return checked(absoluteTicks - AbsoluteTicks);
    }

    public override string ToString()
    {
      return $"Epoch: {AbsoluteTicks} absolute ticks";
    }
  }
}