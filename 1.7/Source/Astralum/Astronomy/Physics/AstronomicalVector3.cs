using System;
using UnityEngine;

namespace Astralum.Astronomy.Physics
{
  /// <summary>
  /// An immutable double-precision three-dimensional vector for physical astronomical calculations.
  /// </summary>
  public readonly struct AstronomicalVector3
  {
    public readonly double X;
    public readonly double Y;
    public readonly double Z;

    public AstronomicalVector3(double x, double y, double z)
    {
      X = x;
      Y = y;
      Z = z;
    }

    public static AstronomicalVector3 Zero => new(0d, 0d, 0d);
    public static AstronomicalVector3 Right => new(1d, 0d, 0d);
    public static AstronomicalVector3 Up => new(0d, 1d, 0d);
    public static AstronomicalVector3 Forward => new(0d, 0d, 1d);

    public double SqrMagnitude => X * X + Y * Y + Z * Z;

    public double Magnitude => Math.Sqrt(SqrMagnitude);

    public bool IsFinite =>
      !double.IsNaN(X) && !double.IsInfinity(X) &&
      !double.IsNaN(Y) && !double.IsInfinity(Y) &&
      !double.IsNaN(Z) && !double.IsInfinity(Z);

    public AstronomicalVector3 Normalized
    {
      get
      {
        double magnitude = Magnitude;

        if (!IsFinite || double.IsInfinity(magnitude) || magnitude <= 0d)
          throw new InvalidOperationException("Cannot normalize an invalid astronomical vector.");

        return this / magnitude;
      }
    }

    public static double Dot(AstronomicalVector3 a, AstronomicalVector3 b)
    {
      return a.X * b.X + a.Y * b.Y + a.Z * b.Z;
    }

    public static AstronomicalVector3 Cross(AstronomicalVector3 a, AstronomicalVector3 b)
    {
      return new AstronomicalVector3(
        a.Y * b.Z - a.Z * b.Y,
        a.Z * b.X - a.X * b.Z,
        a.X * b.Y - a.Y * b.X
      );
    }

    public static double Distance(AstronomicalVector3 a, AstronomicalVector3 b)
    {
      return (a - b).Magnitude;
    }

    public static AstronomicalVector3 operator +(AstronomicalVector3 a, AstronomicalVector3 b)
    {
      return new AstronomicalVector3(
        a.X + b.X,
        a.Y + b.Y,
        a.Z + b.Z
      );
    }

    public static AstronomicalVector3 operator -(AstronomicalVector3 a, AstronomicalVector3 b)
    {
      return new AstronomicalVector3(
        a.X - b.X,
        a.Y - b.Y,
        a.Z - b.Z
      );
    }

    public static AstronomicalVector3 operator -(AstronomicalVector3 vector)
    {
      return new AstronomicalVector3(
        -vector.X,
        -vector.Y,
        -vector.Z
      );
    }

    public static AstronomicalVector3 operator *(AstronomicalVector3 vector, double scalar)
    {
      return new AstronomicalVector3(
        vector.X * scalar,
        vector.Y * scalar,
        vector.Z * scalar
      );
    }

    public static AstronomicalVector3 operator *(double scalar, AstronomicalVector3 vector)
    {
      return vector * scalar;
    }

    public static AstronomicalVector3 operator /(AstronomicalVector3 vector, double scalar)
    {
      if (scalar == 0d)
        throw new DivideByZeroException();

      return new AstronomicalVector3(
        vector.X / scalar,
        vector.Y / scalar,
        vector.Z / scalar
      );
    }

    public static AstronomicalVector3 FromVector3(Vector3 vector)
    {
      return new AstronomicalVector3(
        vector.x,
        vector.y,
        vector.z
      );
    }

    public Vector3 ToVector3()
    {
      return new Vector3(
        (float)X,
        (float)Y,
        (float)Z
      );
    }

    public override string ToString()
    {
      return $"({X:G17}, {Y:G17}, {Z:G17})";
    }
  }
}