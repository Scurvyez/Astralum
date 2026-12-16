using System;
using Astralum.Astronomy.Physics;
using UnityEngine;

namespace Astralum.Astronomy.StellarTrajectories.Geometry
{
  public static class StellarTrajectoryProjectionUtil
  {
    public const double UnitDirectionTolerance = 1e-10d;

    public const double MinimumNormalizableMagnitude = 1e-12d;

    public const double AntipodalToleranceRadians = 1e-8d;

    private static readonly AstronomicalVector3 Zero = new(0d, 0d, 0d);

    public static bool IsUnitDirection(AstronomicalVector3 direction)
    {
      if (!direction.IsFinite)
        return false;

      double magnitude = direction.Magnitude;

      return double.IsFinite(magnitude) && Math.Abs(magnitude - 1d) <= UnitDirectionTolerance;
    }

    private static void RequireUnitDirection(AstronomicalVector3 direction, string parameterName)
    {
      if (!IsUnitDirection(direction))
      {
        throw new ArgumentException("The supplied direction must be finite and normalized.", parameterName);
      }
    }

    private static void RequireSphereRadius(float sphereRadius)
    {
      if (!float.IsFinite(sphereRadius) || sphereRadius <= 0f)
      {
        throw new ArgumentOutOfRangeException(nameof(sphereRadius), "The celestial sphere radius must be finite and positive.");
      }
    }

    public static bool TryNormalize(AstronomicalVector3 vector, out AstronomicalVector3 normalized)
    {
      normalized = Zero;

      if (!vector.IsFinite)
        return false;

      double magnitude = vector.Magnitude;

      if (!double.IsFinite(magnitude) || magnitude <= MinimumNormalizableMagnitude)
      {
        return false;
      }

      AstronomicalVector3 result = vector / magnitude;

      if (!IsUnitDirection(result))
        return false;

      normalized = result;

      return true;
    }
    
    public static AstronomicalVector3 ProjectToSphere(AstronomicalVector3 inertialDirection, float sphereRadius)
    {
      RequireUnitDirection(inertialDirection, nameof(inertialDirection));

      RequireSphereRadius(sphereRadius);

      AstronomicalVector3 direction = inertialDirection / inertialDirection.Magnitude;

      return direction * (double)sphereRadius;
    }

    public static Vector3 ToMeshVertex(AstronomicalVector3 position)
    {
      if (!position.IsFinite)
      {
        throw new ArgumentException("The vertex position must be finite.", nameof(position));
      }

      Vector3 vertex = new Vector3((float)position.X, (float)position.Y, (float)position.Z);

      if (!float.IsFinite(vertex.x) || !float.IsFinite(vertex.y) || !float.IsFinite(vertex.z))
      {
        throw new ArgumentException("The vertex cannot be represented in single precision.", nameof(position));
      }

      return vertex;
    }
    
    public static double AngularSeparationRadians(AstronomicalVector3 first, AstronomicalVector3 second)
    {
      RequireUnitDirection(first, nameof(first));
      RequireUnitDirection(second, nameof(second));

      AstronomicalVector3 cross = AstronomicalVector3.Cross(first, second);
      double dot = AstronomicalVector3.Dot(first, second);

      return Math.Atan2(cross.Magnitude, dot);
    }

    public static bool AreNearlyAntipodal(AstronomicalVector3 first, AstronomicalVector3 second)
    {
      double separation = AngularSeparationRadians(first, second);

      return Math.PI - separation <= AntipodalToleranceRadians;
    }
    
    public static AstronomicalVector3 ProjectOntoTangentPlane(AstronomicalVector3 vector,
      AstronomicalVector3 radialDirection)
    {
      if (!vector.IsFinite)
      {
        throw new ArgumentException("The projected vector must be finite.", nameof(vector));
      }

      RequireUnitDirection(radialDirection, nameof(radialDirection));

      AstronomicalVector3 normal = radialDirection / radialDirection.Magnitude;
      double radialComponent = AstronomicalVector3.Dot(vector, normal);

      return vector - normal * radialComponent;
    }

    public static bool TryGetOutgoingTangent(AstronomicalVector3 currentDirection, AstronomicalVector3 nextDirection, 
      out AstronomicalVector3 tangent)
    {
      tangent = Zero;

      RequireUnitDirection(currentDirection, nameof(currentDirection));
      RequireUnitDirection(nextDirection, nameof(nextDirection));

      if (AreNearlyAntipodal(currentDirection, nextDirection))
      {
        return false;
      }

      AstronomicalVector3 greatCircleNormal = AstronomicalVector3.Cross(currentDirection, nextDirection);

      if (!TryNormalize(greatCircleNormal, out AstronomicalVector3 planeNormal))
      {
        return false;
      }

      AstronomicalVector3 projected = AstronomicalVector3.Cross(planeNormal, currentDirection);

      return TryNormalize(projected, out tangent);
    }

    public static bool TryGetIncomingTangent(AstronomicalVector3 previousDirection, AstronomicalVector3 currentDirection,
      out AstronomicalVector3 tangent)
    {
      tangent = Zero;

      RequireUnitDirection(previousDirection, nameof(previousDirection));
      RequireUnitDirection(currentDirection, nameof(currentDirection));

      if (AreNearlyAntipodal(previousDirection, currentDirection))
      {
        return false;
      }

      AstronomicalVector3 greatCircleNormal = AstronomicalVector3.Cross(previousDirection, currentDirection);

      if (!TryNormalize(greatCircleNormal, out AstronomicalVector3 planeNormal))
      {
        return false;
      }

      AstronomicalVector3 projected = AstronomicalVector3.Cross(planeNormal, currentDirection);

      return TryNormalize(projected, out tangent);
    }
    
    public static bool TryGetLateralDirection(AstronomicalVector3 radialDirection, AstronomicalVector3 tangent,
      out AstronomicalVector3 lateralDirection)
    {
      lateralDirection = Zero;

      RequireUnitDirection(radialDirection, nameof(radialDirection));
      RequireUnitDirection(tangent, nameof(tangent));

      AstronomicalVector3 lateral = AstronomicalVector3.Cross(radialDirection, tangent);

      return TryNormalize(lateral, out lateralDirection);
    }

    public static bool TryGetTangentBisector(AstronomicalVector3 radialDirection, AstronomicalVector3 incomingTangent,
      AstronomicalVector3 outgoingTangent, out AstronomicalVector3 bisector)
    {
      bisector = Zero;

      RequireUnitDirection(radialDirection, nameof(radialDirection));
      RequireUnitDirection(incomingTangent, nameof(incomingTangent));
      RequireUnitDirection(outgoingTangent, nameof(outgoingTangent));

      AstronomicalVector3 combined = incomingTangent + outgoingTangent;
      AstronomicalVector3 projected = ProjectOntoTangentPlane(combined, radialDirection);

      return TryNormalize(projected, out bisector);
    }
    
    public static AstronomicalVector3 OffsetOnSphere(AstronomicalVector3 radialDirection,
      AstronomicalVector3 lateralDirection, double angularOffsetRadians, float sphereRadius)
    {
      RequireUnitDirection(radialDirection, nameof(radialDirection));
      RequireUnitDirection(lateralDirection, nameof(lateralDirection));
      RequireSphereRadius(sphereRadius);

      if (!double.IsFinite(angularOffsetRadians) || Math.Abs(angularOffsetRadians) >= Math.PI * 0.5d)
      {
        throw new ArgumentOutOfRangeException(nameof(angularOffsetRadians), 
          "The angular offset must be finite and strictly between -90 and 90 degrees.");
      }

      double alignment = AstronomicalVector3.Dot(radialDirection, lateralDirection);

      if (Math.Abs(alignment) > UnitDirectionTolerance)
      {
        throw new ArgumentException("The lateral direction must be perpendicular to the radial direction.", 
          nameof(lateralDirection));
      }

      AstronomicalVector3 normal = radialDirection / radialDirection.Magnitude;
      AstronomicalVector3 projectedLateral = ProjectOntoTangentPlane(lateralDirection, normal);

      if (!TryNormalize(projectedLateral, out AstronomicalVector3 lateral))
      {
        throw new ArgumentException("The lateral direction is geometrically invalid.", nameof(lateralDirection));
      }

      double cos = Math.Cos(angularOffsetRadians);
      double sin = Math.Sin(angularOffsetRadians);

      AstronomicalVector3 offsetDirection = normal * cos + lateral * sin;

      return ProjectToSphere(offsetDirection, sphereRadius);
    }

    public static void GetRibbonEdgePositions(AstronomicalVector3 radialDirection, AstronomicalVector3 lateralDirection,
      double halfWidthRadians, float sphereRadius, out AstronomicalVector3 negativeEdge, out AstronomicalVector3 positiveEdge)
    {
      if (!double.IsFinite(halfWidthRadians) || halfWidthRadians <= 0d || halfWidthRadians >= Math.PI * 0.5d)
      {
        throw new ArgumentOutOfRangeException(nameof(halfWidthRadians), 
          "The ribbon half-width must be finite and strictly between zero and 90 degrees.");
      }

      negativeEdge = OffsetOnSphere(radialDirection, lateralDirection, -halfWidthRadians, sphereRadius);
      positiveEdge = OffsetOnSphere(radialDirection, lateralDirection, halfWidthRadians, sphereRadius);
    }
  }
}