namespace Astralum.Astronomy.StellarTrajectories
{
  public enum StellarTrajectoryRefreshReason
  {
    None = 0,
    CacheEmpty,
    PhysicalSystemChanged,
    SamplingOptionsChanged,
    OutsideCachedWindow,
    RefreshThresholdReached,
    GeometryOptionsChanged
  }
}