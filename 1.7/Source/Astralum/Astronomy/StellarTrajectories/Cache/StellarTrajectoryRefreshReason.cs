namespace Astralum.Astronomy.StellarTrajectories.Cache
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