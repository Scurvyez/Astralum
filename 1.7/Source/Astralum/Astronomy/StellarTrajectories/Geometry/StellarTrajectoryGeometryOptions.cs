using System;

namespace Astralum.Astronomy.StellarTrajectories.Geometry
{
  public sealed class StellarTrajectoryGeometryOptions : IEquatable<StellarTrajectoryGeometryOptions>
  {
    public const double DefaultRibbonWidthDegrees = 0.16d;

    public const double DefaultMinimumAngularSeparationDegrees = 0.0001d;

    public const double DefaultMaximumMiterScale = 2d;

    public const int DefaultMaxVerticesPerChunk = 40000;
    public const int AbsoluteMaxVerticesPerChunk = 40000;

    private const double DegToRad = Math.PI / 180d;

    public float SphereRadius { get; }

    public double RibbonWidthDegrees { get; }

    public double RibbonWidthRadians => RibbonWidthDegrees * DegToRad;

    public double HalfRibbonWidthRadians => RibbonWidthRadians * 0.5d;

    public double MinimumAngularSeparationDegrees { get; }

    public double MinimumAngularSeparationRadians => MinimumAngularSeparationDegrees * DegToRad;

    public double MaximumMiterScale { get; }

    public int MaxVerticesPerChunk { get; }

    public int MaxVertexPairsPerChunk => MaxVerticesPerChunk / 2;

    public StellarTrajectoryGeometryOptions(float sphereRadius, double ribbonWidthDegrees = DefaultRibbonWidthDegrees,
      double minimumAngularSeparationDegrees = DefaultMinimumAngularSeparationDegrees,
      double maximumMiterScale = DefaultMaximumMiterScale, int maxVerticesPerChunk = DefaultMaxVerticesPerChunk)
    {
      if (!float.IsFinite(sphereRadius) || sphereRadius <= 0f)
      {
        throw new ArgumentOutOfRangeException(nameof(sphereRadius), 
          "The celestial sphere radius must be finite and positive.");
      }

      if (!double.IsFinite(ribbonWidthDegrees) || ribbonWidthDegrees <= 0d || ribbonWidthDegrees >= 180d)
      {
        throw new ArgumentOutOfRangeException(nameof(ribbonWidthDegrees), 
          "The ribbon width must be finite and between zero and 180 degrees.");
      }

      if (!double.IsFinite(minimumAngularSeparationDegrees) || minimumAngularSeparationDegrees <= 0d || 
          minimumAngularSeparationDegrees >= ribbonWidthDegrees)
      {
        throw new ArgumentOutOfRangeException(nameof(minimumAngularSeparationDegrees), 
          "The minimum angular separation must be finite, positive and smaller than the ribbon width.");
      }

      if (!double.IsFinite(maximumMiterScale) || maximumMiterScale < 1d)
      {
        throw new ArgumentOutOfRangeException(nameof(maximumMiterScale), 
          "The maximum miter scale must be finite and at least one.");
      }

      if (maxVerticesPerChunk < 4 || maxVerticesPerChunk > AbsoluteMaxVerticesPerChunk || maxVerticesPerChunk % 2 != 0)
      {
        throw new ArgumentOutOfRangeException(nameof(maxVerticesPerChunk), 
          $"The mesh vertex limit must be an even number between 4 and {AbsoluteMaxVerticesPerChunk}.");
      }

      SphereRadius = sphereRadius;
      RibbonWidthDegrees = ribbonWidthDegrees;

      MinimumAngularSeparationDegrees =
        minimumAngularSeparationDegrees;

      MaximumMiterScale = maximumMiterScale;
      MaxVerticesPerChunk = maxVerticesPerChunk;
    }

    public bool Equals(StellarTrajectoryGeometryOptions other)
    {
      if (ReferenceEquals(this, other))
        return true;

      if (other == null)
        return false;

      return SphereRadius == other.SphereRadius &&
             RibbonWidthDegrees == other.RibbonWidthDegrees &&
             MinimumAngularSeparationDegrees == other.MinimumAngularSeparationDegrees &&
             MaximumMiterScale == other.MaximumMiterScale &&
             MaxVerticesPerChunk == other.MaxVerticesPerChunk;
    }

    public override bool Equals(object obj)
    {
      return obj is StellarTrajectoryGeometryOptions other && Equals(other);
    }

    public override int GetHashCode()
    {
      return HashCode.Combine(SphereRadius, RibbonWidthDegrees, MinimumAngularSeparationDegrees,
        MaximumMiterScale, MaxVerticesPerChunk);
    }

    public override string ToString()
    {
      return
        $"Radius: {SphereRadius:G6} | " +
        $"Width: {RibbonWidthDegrees:G6} deg | " +
        $"Min. separation: " +
        $"{MinimumAngularSeparationDegrees:G6} deg | " +
        $"Miter limit: {MaximumMiterScale:G6} | " +
        $"Chunk limit: {MaxVerticesPerChunk}";
    }
  }
}