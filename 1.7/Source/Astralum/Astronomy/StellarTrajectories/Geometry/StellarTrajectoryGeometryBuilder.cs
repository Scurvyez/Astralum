using System;
using System.Collections.Generic;
using Astralum.Astronomy.Physics;
using Astralum.Astronomy.StellarTrajectories.Sampling;
using UnityEngine;

namespace Astralum.Astronomy.StellarTrajectories.Geometry
{
  public static class StellarTrajectoryGeometryBuilder
  {
    private readonly struct CenterlinePoint
    {
      public AstronomicalVector3 Direction { get; }

      public double AngularDistance { get; }

      public CenterlinePoint(AstronomicalVector3 direction, double angularDistance)
      {
        Direction = direction;
        AngularDistance = angularDistance;
      }
    }

    private readonly struct RibbonCrossSection
    {
      public Vector3 NegativeEdge { get; }

      public Vector3 PositiveEdge { get; }

      public float LongitudinalUV { get; }

      public RibbonCrossSection(Vector3 negativeEdge, Vector3 positiveEdge, float longitudinalUV)
      {
        NegativeEdge = negativeEdge;
        PositiveEdge = positiveEdge;
        LongitudinalUV = longitudinalUV;
      }
    }
    
    public static StellarTrajectoryGeometrySet Build(StellarTrajectorySet trajectories,
      StellarTrajectoryGeometryOptions options)
    {
      if (trajectories == null)
        throw new ArgumentNullException(nameof(trajectories));

      if (options == null)
        throw new ArgumentNullException(nameof(options));

      StellarTrajectoryGeometry[] geometries = new StellarTrajectoryGeometry[trajectories.StarCount];

      for (int i = 0; i < trajectories.StarCount; i++)
      {
        geometries[i] = Build(trajectories.Trajectories[i], options);
      }

      return new StellarTrajectoryGeometrySet(trajectories, options, geometries);
    }

    public static StellarTrajectoryGeometry Build(StellarTrajectory trajectory, StellarTrajectoryGeometryOptions options)
    {
      if (trajectory == null)
        throw new ArgumentNullException(nameof(trajectory));

      if (options == null)
        throw new ArgumentNullException(nameof(options));

      List<List<CenterlinePoint>> centerlineStrips = BuildCenterlineStrips(trajectory, options,
        out double totalAngularDistance);

      List<StellarTrajectoryMeshData> chunks = new List<StellarTrajectoryMeshData>();

      if (totalAngularDistance <= 0d)
      {
        return new StellarTrajectoryGeometry(trajectory, chunks);
      }

      foreach (List<CenterlinePoint> strip in centerlineStrips)
      {
        BuildRibbonStrip(strip, totalAngularDistance, options, chunks);
      }

      return new StellarTrajectoryGeometry(trajectory, chunks);
    }
    
    private static List<List<CenterlinePoint>> BuildCenterlineStrips(StellarTrajectory trajectory,
      StellarTrajectoryGeometryOptions options, out double totalAngularDistance)
    {
      List<List<CenterlinePoint>> strips = new List<List<CenterlinePoint>>();
      List<CenterlinePoint> currentStrip = new List<CenterlinePoint>(trajectory.SampleCount);

      totalAngularDistance = 0d;

      double compensation = 0d;

      AstronomicalVector3 firstDirection = trajectory.FirstSample.InertialDirection;

      currentStrip.Add(new CenterlinePoint(firstDirection, 0d));

      for (int i = 1; i < trajectory.SampleCount; i++)
      {
        AstronomicalVector3 direction = trajectory.Samples[i].InertialDirection;
        CenterlinePoint previous = currentStrip[currentStrip.Count - 1];

        double separation = StellarTrajectoryProjectionUtil.AngularSeparationRadians(previous.Direction, direction);

        if (separation <= options.MinimumAngularSeparationRadians)
        {
          continue;
        }

        if (Math.PI - separation <= StellarTrajectoryProjectionUtil.AntipodalToleranceRadians)
        {
          CompleteCenterlineStrip(strips, currentStrip);

          currentStrip =
          [
            new CenterlinePoint(direction, totalAngularDistance)
          ];

          continue;
        }

        // compensated summation of drawable angular distance
        double corrected = separation - compensation;
        double nextDistance = totalAngularDistance + corrected;

        compensation = (nextDistance - totalAngularDistance) - corrected;

        totalAngularDistance = nextDistance;

        currentStrip.Add(new CenterlinePoint(direction, totalAngularDistance));
      }

      CompleteCenterlineStrip(strips, currentStrip);

      return strips;
    }

    private static void CompleteCenterlineStrip(List<List<CenterlinePoint>> strips, List<CenterlinePoint> strip)
    {
      if (strip.Count >= 2)
        strips.Add(strip);
    }
    
    private static RibbonCrossSection CreateCrossSection(CenterlinePoint point, AstronomicalVector3 lateralDirection,
      double halfWidthRadians, double totalAngularDistance, StellarTrajectoryGeometryOptions options)
    {
      StellarTrajectoryProjectionUtil.GetRibbonEdgePositions(point.Direction, lateralDirection, halfWidthRadians,
        options.SphereRadius, out AstronomicalVector3 negativeEdge, out AstronomicalVector3 positiveEdge);

      float longitudinalUV = (float)Math.Clamp(point.AngularDistance / totalAngularDistance, 0d, 1d);

      return new RibbonCrossSection(
        StellarTrajectoryProjectionUtil.ToMeshVertex(negativeEdge),
        StellarTrajectoryProjectionUtil.ToMeshVertex(positiveEdge),
        longitudinalUV);
    }

    private static RibbonCrossSection CreateOrdinaryCrossSection(CenterlinePoint point, AstronomicalVector3 tangent,
      double totalAngularDistance, StellarTrajectoryGeometryOptions options)
    {
      if (!StellarTrajectoryProjectionUtil.TryGetLateralDirection(point.Direction, tangent,
            out AstronomicalVector3 lateral))
      {
        throw new InvalidOperationException("Unable to construct a lateral ribbon direction.");
      }

      return CreateCrossSection(point, lateral, options.HalfRibbonWidthRadians, totalAngularDistance, options);
    }
    
    private static bool TryCreateMiterCrossSection(CenterlinePoint point, AstronomicalVector3 incomingTangent,
      AstronomicalVector3 outgoingTangent, double totalAngularDistance, StellarTrajectoryGeometryOptions options,
      out RibbonCrossSection crossSection)
    {
      crossSection = default;

      if (!StellarTrajectoryProjectionUtil.TryGetTangentBisector(point.Direction, incomingTangent,
            outgoingTangent, out AstronomicalVector3 bisector))
      {
        return false;
      }

      if (!StellarTrajectoryProjectionUtil.TryGetLateralDirection(point.Direction, bisector,
            out AstronomicalVector3 miterDirection))
      {
        return false;
      }

      if (!StellarTrajectoryProjectionUtil.TryGetLateralDirection(point.Direction, incomingTangent,
            out AstronomicalVector3 incomingLateral))
      {
        return false;
      }

      if (!StellarTrajectoryProjectionUtil.TryGetLateralDirection(point.Direction, outgoingTangent,
            out AstronomicalVector3 outgoingLateral))
      {
        return false;
      }

      double incomingAlignment = AstronomicalVector3.Dot(miterDirection, incomingLateral);
      double outgoingAlignment = AstronomicalVector3.Dot(miterDirection, outgoingLateral);
      double alignment = Math.Min(incomingAlignment, outgoingAlignment);
      
      if (!double.IsFinite(alignment) || alignment <= 0d)
      {
        return false;
      }

      alignment = Math.Min(alignment, 1d);

      double ordinaryHalfWidth = options.HalfRibbonWidthRadians;
      double sphericalRatio = Math.Sin(ordinaryHalfWidth) / alignment;

      if (!double.IsFinite(sphericalRatio) || sphericalRatio >= 1d)
      {
        return false;
      }

      double miterHalfWidth = Math.Asin(sphericalRatio);
      double miterScale = miterHalfWidth / ordinaryHalfWidth;

      if (!double.IsFinite(miterScale) || miterScale > options.MaximumMiterScale + 1e-12d)
      {
        return false;
      }

      crossSection = CreateCrossSection(point, miterDirection, miterHalfWidth, totalAngularDistance, options);

      return true;
    }
    
    private static void BuildRibbonStrip(IReadOnlyList<CenterlinePoint> points, double totalAngularDistance,
      StellarTrajectoryGeometryOptions options, List<StellarTrajectoryMeshData> chunks)
    {
      if (points.Count < 2)
        return;

      int segmentCount = points.Count - 1;

      AstronomicalVector3[] outgoingTangents = new AstronomicalVector3[segmentCount];
      AstronomicalVector3[] incomingTangents = new AstronomicalVector3[segmentCount];

      bool[] validSegments = new bool[segmentCount];

      for (int i = 0; i < segmentCount; i++)
      {
        bool hasOutgoing = StellarTrajectoryProjectionUtil
          .TryGetOutgoingTangent(points[i].Direction, points[i + 1].Direction, out outgoingTangents[i]);

        bool hasIncoming = StellarTrajectoryProjectionUtil
          .TryGetIncomingTangent(points[i].Direction, points[i + 1].Direction, out incomingTangents[i]);

        validSegments[i] = hasOutgoing && hasIncoming;
      }

      int segmentIndex = 0;

      while (segmentIndex < segmentCount)
      {
        if (!validSegments[segmentIndex])
        {
          segmentIndex++;
          continue;
        }

        int firstSegment = segmentIndex;

        while (segmentIndex < segmentCount && validSegments[segmentIndex])
        {
          segmentIndex++;
        }

        int lastSegment = segmentIndex - 1;

        BuildContinuousSegmentRange(points, incomingTangents, outgoingTangents, firstSegment, lastSegment,
          totalAngularDistance, options, chunks);
      }
    }
    
    private static void BuildContinuousSegmentRange(IReadOnlyList<CenterlinePoint> points,
      IReadOnlyList<AstronomicalVector3> incomingTangents, IReadOnlyList<AstronomicalVector3> outgoingTangents,
      int firstSegment, int lastSegment, double totalAngularDistance, StellarTrajectoryGeometryOptions options,
      List<StellarTrajectoryMeshData> chunks)
    {
      List<RibbonCrossSection> crossSections = new List<RibbonCrossSection>(lastSegment - firstSegment + 2);

      crossSections.Add(CreateOrdinaryCrossSection(
        points[firstSegment], outgoingTangents[firstSegment], totalAngularDistance, options));

      for (int i = firstSegment + 1; i <= lastSegment; i++)
      {
        CenterlinePoint point = points[i];
        AstronomicalVector3 incoming = incomingTangents[i - 1];
        AstronomicalVector3 outgoing = outgoingTangents[i];

        if (TryCreateMiterCrossSection(point, incoming, outgoing, totalAngularDistance, options,
              out RibbonCrossSection miter))
        {
          crossSections.Add(miter);
          continue;
        }

        // finish the incoming strip using its own orientation
        crossSections.Add(CreateOrdinaryCrossSection(point, incoming, totalAngularDistance, options));

        EmitRibbonChunks(crossSections, options, chunks);

        crossSections.Clear();

        // begin the outgoing strip at the same physical point
        crossSections.Add(CreateOrdinaryCrossSection(point, outgoing, totalAngularDistance, options));
      }

      crossSections.Add(CreateOrdinaryCrossSection(points[lastSegment + 1], incomingTangents[lastSegment], 
        totalAngularDistance, options));

      EmitRibbonChunks(crossSections, options, chunks);
    }
    
    private static AstronomicalVector3 ToAstronomicalVector(Vector3 vector)
    {
      return new AstronomicalVector3(vector.x, vector.y, vector.z);
    }

    private static bool IsValidInwardTriangle(Vector3 first, Vector3 second, Vector3 third)
    {
      AstronomicalVector3 a = ToAstronomicalVector(first);
      AstronomicalVector3 b = ToAstronomicalVector(second);
      AstronomicalVector3 c = ToAstronomicalVector(third);

      AstronomicalVector3 normal = AstronomicalVector3.Cross(b - a, c - a);

      if (!normal.IsFinite || normal.SqrMagnitude <= 0d)
      {
        return false;
      }

      AstronomicalVector3 radialReference = a + b + c;

      double orientation = AstronomicalVector3.Dot(normal, radialReference);

      return double.IsFinite(orientation) && orientation < 0d;
    }

    private static bool IsValidRibbonSegment(RibbonCrossSection first, RibbonCrossSection second)
    {
      return
        IsValidInwardTriangle(first.NegativeEdge, first.PositiveEdge, second.NegativeEdge) &&
        IsValidInwardTriangle(second.NegativeEdge, first.PositiveEdge, second.PositiveEdge);
    }
    
    private static void EmitRibbonChunks(IReadOnlyList<RibbonCrossSection> crossSections,
      StellarTrajectoryGeometryOptions options, List<StellarTrajectoryMeshData> chunks)
    {
      if (crossSections.Count < 2)
        return;

      int segmentCount = crossSections.Count - 1;
      int segmentIndex = 0;

      while (segmentIndex < segmentCount)
      {
        if (!IsValidRibbonSegment(crossSections[segmentIndex], crossSections[segmentIndex + 1]))
        {
          segmentIndex++;
          continue;
        }

        int firstSegment = segmentIndex;

        segmentIndex++;

        while (segmentIndex < segmentCount &&
               IsValidRibbonSegment(crossSections[segmentIndex], crossSections[segmentIndex + 1]))
        {
          segmentIndex++;
        }

        int lastSegment = segmentIndex - 1;

        EmitContinuousChunkRange(crossSections, firstSegment, lastSegment + 1, options, chunks);
      }
    }
    
    private static void EmitContinuousChunkRange(IReadOnlyList<RibbonCrossSection> crossSections, int firstSection,
      int lastSection, StellarTrajectoryGeometryOptions options, List<StellarTrajectoryMeshData> chunks)
    {
      int maxSectionsPerChunk = options.MaxVertexPairsPerChunk;
      int chunkStart = firstSection;

      while (chunkStart < lastSection)
      {
        int remainingSections = lastSection - chunkStart + 1;

        int sectionCount = Math.Min(remainingSections, maxSectionsPerChunk);

        chunks.Add(CreateMeshChunk(crossSections, chunkStart, sectionCount));

        // reuse the final cross-section as the first cross-section of the next chunk
        chunkStart += sectionCount - 1;
      }
    }
    
    private static StellarTrajectoryMeshData CreateMeshChunk(IReadOnlyList<RibbonCrossSection> crossSections,
      int startIndex, int sectionCount)
    {
      int vertexCount = sectionCount * 2;
      int segmentCount = sectionCount - 1;
      int indexCount = segmentCount * 6;

      Vector3[] vertices = new Vector3[vertexCount];
      Vector2[] uvs = new Vector2[vertexCount];

      int[] triangles = new int[indexCount];

      for (int i = 0; i < sectionCount; i++)
      {
        RibbonCrossSection section = crossSections[startIndex + i];

        int vertexIndex = i * 2;

        vertices[vertexIndex] = section.NegativeEdge;
        vertices[vertexIndex + 1] = section.PositiveEdge;

        uvs[vertexIndex] = new Vector2(section.LongitudinalUV, 0f);
        uvs[vertexIndex + 1] = new Vector2(section.LongitudinalUV, 1f);
      }

      for (int i = 0; i < segmentCount; i++)
      {
        int vertexIndex = i * 2;

        int triangleIndex = i * 6;

        int a = vertexIndex;
        int b = vertexIndex + 1;
        int c = vertexIndex + 2;
        int d = vertexIndex + 3;

        triangles[triangleIndex] = a;
        triangles[triangleIndex + 1] = b;
        triangles[triangleIndex + 2] = c;

        triangles[triangleIndex + 3] = c;
        triangles[triangleIndex + 4] = b;
        triangles[triangleIndex + 5] = d;
      }

      return new StellarTrajectoryMeshData(vertices, uvs, triangles);
    }
  }
}