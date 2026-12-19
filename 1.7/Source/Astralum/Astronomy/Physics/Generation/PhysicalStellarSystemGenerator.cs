using System;
using System.Collections.Generic;
using Astralum.Astronomy.LocalStars.Data;
using Astralum.Astronomy.Physics.Observer;
using Astralum.Astronomy.Physics.Orbits;
using Astralum.Astronomy.Physics.Systems;
using Astralum.Astronomy.Physics.Systems.Hierarchy;
using Astralum.Astronomy.Physics.Systems.Planetary;
using Astralum.Astronomy.Physics.Time;
using Verse;

namespace Astralum.Astronomy.Physics.Generation
{
  /// <summary>
  /// Generates deterministic physical stellar systems from existing stellar data.
  /// </summary>
  public static class PhysicalStellarSystemGenerator
  {
    private const int PhysicalGenerationSeedSalt = 0x4B45504C;
    private const int OrbitalOrientationSeedSalt = 0x4F524254;

    private const double BinaryCircumbinaryProbability = 0.30d;
    private const double TripleCircumbinaryProbability = 0.30d;

    private const double StellarClearanceFactor = 5d;
    private const double ObserverClearanceFactor = 5d;

    private const double MinimumHierarchyRatio = 10d;
    private const double MaximumTidalPerturbation = 0.001d;

    private const double MaximumStellarEccentricity = 0.30d;
    private const double MaximumObserverEccentricity = 0.15d;

    private const double MaximumSeparationFactor = 3d;
    private const double MaximumOrbitalSpeedFraction = 0.01d;

    private const double MaximumObserverObliquityRadians = 35d * AstronomicalConstants.DegreesToRadians;

    private const double DegreesToRadians = Math.PI / 180d;

    // stellar orbital plane settings
    // based on Andrei Tokovinin's 2026 examination 278 hierarchical triple systems
    private const double StellarInclinationSigma = 20d * DegreesToRadians;
    private const double MaximumStellarMutualInclination = 35d * DegreesToRadians;
    private const double CircumstellarInclinationSigma = 10d * DegreesToRadians;
    private const double MaximumCircumstellarMutualInclination = 30d * DegreesToRadians;
    private const double CircumbinaryInclinationSigma = 2d * DegreesToRadians;
    private const double MaximumCircumbinaryMutualInclination = 8d * DegreesToRadians;
    private const double MaximumPairwiseMutualInclination = MaximumStellarMutualInclination;
    
    private const int MaximumOrientationAttempts = 16;

    private static T WithGenerationSeed<T>(int seed, Func<T> generate)
    {
      Rand.PushState();

      try
      {
        Rand.Seed = seed ^ PhysicalGenerationSeedSalt;

        return generate();
      }
      finally
      {
        Rand.PopState();
      }
    }

    private static double SampleUniform(double minimum, double maximum)
    {
      return minimum + (maximum - minimum) * Rand.Value;
    }

    private static double SampleLogUniform(double minimum, double maximum)
    {
      return Math.Exp(SampleUniform(Math.Log(minimum), Math.Log(maximum)));
    }

    private static double SampleAngleRadians()
    {
      return KeplerianOrbitUtil.NormalizeAngleRadians(SampleUniform(0d, AstronomicalConstants.TwoPi));
    }

    private static double SampleIsotropicInclination()
    {
      return Math.Acos(SampleUniform(-1d, 1d));
    }

    private static KeplerianOrbitalElements CreateOrbit(double semiMajorAxisAU, double eccentricity,
      double inclinationRadians, double longitudeOfAscendingNodeRadians)
    {
      return new KeplerianOrbitalElements(
        semiMajorAxisAU,
        eccentricity,
        inclinationRadians,
        longitudeOfAscendingNodeRadians,
        SampleAngleRadians(),
        SampleAngleRadians());
    }

    private static StellarBodyNode[] CreateStellarBodies(IReadOnlyList<SavedLocalStar> stars)
    {
      if (stars == null)
        throw new ArgumentNullException(nameof(stars));

      if (stars.Count is < 1 or > 3)
        throw new ArgumentException("Physical generation requires one to three stars.", nameof(stars));

      StellarBodyNode[] bodies = new StellarBodyNode[stars.Count];

      foreach (SavedLocalStar star in stars)
      {
        int index = star.systemIndex;

        if (index < 0 || index >= bodies.Length || bodies[index] != null)
        {
          throw new ArgumentException("Invalid or duplicate stellar system index.", nameof(stars));
        }

        string nodeId = $"node_{(char)('a' + index)}";

        bodies[index] = new StellarBodyNode(nodeId, star.Id, star.mass);
      }

      return bodies;
    }

    private static StellarNode CreateStellarHierarchy(IReadOnlyList<StellarBodyNode> bodies,
      KeplerianOrbitalElements innerOrbit = null, KeplerianOrbitalElements outerOrbit = null)
    {
      if (bodies.Count == 1)
        return bodies[0];

      StellarBinaryNode inner = new("node_ab", bodies[0], bodies[1], innerOrbit);

      if (bodies.Count == 2)
        return inner;

      return new StellarBinaryNode("node_abc", inner, bodies[2], outerOrbit);
    }

    private static StellarSystemConfiguration SelectConfiguration(int starCount)
    {
      return starCount switch
      {
        1 => StellarSystemConfiguration.SingleCircumstellar,
        2 => Rand.Value < BinaryCircumbinaryProbability
          ? StellarSystemConfiguration.BinaryCircumbinary
          : StellarSystemConfiguration.BinaryCircumstellar,
        3 => Rand.Value < TripleCircumbinaryProbability
          ? StellarSystemConfiguration.TripleCircumbinary
          : StellarSystemConfiguration.TripleCircumstellar,
        _ => throw new ArgumentOutOfRangeException(
          nameof(starCount))
      };
    }

    private static string SelectHostNodeId(StellarSystemConfiguration configuration)
    {
      return configuration switch
      {
        StellarSystemConfiguration.SingleCircumstellar => "node_a",
        StellarSystemConfiguration.BinaryCircumstellar => Rand.Range(0, 2) == 0 ? "node_a" : "node_b",
        StellarSystemConfiguration.BinaryCircumbinary => "node_ab",
        StellarSystemConfiguration.TripleCircumstellar => $"node_{(char)('a' + Rand.Range(0, 3))}",
        StellarSystemConfiguration.TripleCircumbinary => "node_ab",
        _ => throw new ArgumentOutOfRangeException(nameof(configuration))
      };
    }

    private static double[] GetStellarRadiiAU(IReadOnlyList<SavedLocalStar> stars)
    {
      double[] radii = new double[stars.Count];

      foreach (SavedLocalStar star in stars)
      {
        double radiusAU = AstronomicalUnits.SolarRadiiToAU(star.radius);

        if (double.IsNaN(radiusAU) || double.IsInfinity(radiusAU) || radiusAU <= 0d)
        {
          throw new ArgumentException("Stellar radii must be finite and positive.", nameof(stars));
        }

        radii[star.systemIndex] = radiusAU;
      }

      return radii;
    }

    private static double MinimumHierarchySeparationAU(double innerExtentAU, double hostMassSolar,
      double companionMassSolar)
    {
      double massRatio = companionMassSolar / hostMassSolar;
      double tidalFactor = Math.Pow(massRatio / MaximumTidalPerturbation, 1d / 3d);

      return innerExtentAU * Math.Max(MinimumHierarchyRatio, tidalFactor);
    }

    private static KeplerianOrbitalElements GenerateOrbit(double nominalSemiMajorAxisAU, double minimumPeriapsisAU,
      double totalMassSolar, double maximumEccentricity, double inclinationRadians, double ascendingNodeRadians)
    {
      double eccentricity = SampleUniform(0d, maximumEccentricity);
      double mu = AstronomicalConstants.SolarGravitationalParameter * totalMassSolar;
      double maximumSpeed = AstronomicalConstants.SpeedOfLight * MaximumOrbitalSpeedFraction;

      double minimumSpeedLimitedPeriapsisAU =
        mu * (1d + eccentricity) / (maximumSpeed * maximumSpeed) / AstronomicalConstants.MetersPerAstronomicalUnit;

      minimumPeriapsisAU = Math.Max(minimumPeriapsisAU, minimumSpeedLimitedPeriapsisAU);

      double minimumSemiMajorAxisAU = minimumPeriapsisAU / (1d - eccentricity);
      double semiMajorAxisAU = Math.Max(nominalSemiMajorAxisAU, minimumSemiMajorAxisAU);

      semiMajorAxisAU *= SampleLogUniform(1d, MaximumSeparationFactor);

      return CreateOrbit(semiMajorAxisAU, eccentricity, inclinationRadians, ascendingNodeRadians);
    }

    private static KeplerianOrbitalElements GenerateCircumstellarObserverOrbit(double hostMassSolar,
      double hostRadiusAU,
      double inclinationRadians, double ascendingNodeRadians)
    {
      return GenerateOrbit(SampleLogUniform(0.5d, 2d),
        hostRadiusAU * ObserverClearanceFactor, hostMassSolar, MaximumObserverEccentricity,
        inclinationRadians, ascendingNodeRadians);
    }

    private static KeplerianOrbitalElements GenerateInnerOrbit(StellarBodyNode[] bodies, double[] radiiAU,
      string hostNodeId, KeplerianOrbitalElements observerOrbit, double inclinationRadians, double ascendingNodeRadians)
    {
      double massA = bodies[0].MassSolar;
      double massB = bodies[1].MassSolar;

      double minimumPeriapsisAU = StellarClearanceFactor * (radiiAU[0] + radiiAU[1]);

      if (hostNodeId is "node_a" or "node_b")
      {
        int hostIndex = hostNodeId == "node_a" ? 0 : 1;
        int companionIndex = 1 - hostIndex;

        double observerExtentAU = observerOrbit.ApoapsisDistanceAU;

        double hierarchySeparationAU =
          MinimumHierarchySeparationAU(observerExtentAU, bodies[hostIndex].MassSolar, bodies[companionIndex].MassSolar);

        minimumPeriapsisAU = Math.Max(minimumPeriapsisAU, hierarchySeparationAU + radiiAU[companionIndex]);
      }

      return GenerateOrbit(SampleLogUniform(0.1d, 1d),
        minimumPeriapsisAU, massA + massB, MaximumStellarEccentricity,
        inclinationRadians, ascendingNodeRadians);
    }

    private static double InnerBinaryExtentAU(StellarBodyNode[] bodies, double[] radiiAU,
      KeplerianOrbitalElements innerOrbit)
    {
      double massA = bodies[0].MassSolar;
      double massB = bodies[1].MassSolar;
      double totalMass = massA + massB;

      double apoapsisAU = innerOrbit.ApoapsisDistanceAU;

      double extentA = apoapsisAU * massB / totalMass + radiiAU[0];
      double extentB = apoapsisAU * massA / totalMass + radiiAU[1];

      return Math.Max(extentA, extentB);
    }

    private static KeplerianOrbitalElements GenerateCircumbinaryObserverOrbit(StellarBodyNode[] bodies,
      double[] radiiAU,
      KeplerianOrbitalElements innerOrbit, double inclinationRadians, double ascendingNodeRadians)
    {
      double totalMass = bodies[0].MassSolar + bodies[1].MassSolar;

      double binaryExtentAU = InnerBinaryExtentAU(bodies, radiiAU, innerOrbit);

      double minimumPeriapsisAU =
        Math.Max(binaryExtentAU * ObserverClearanceFactor, innerOrbit.ApoapsisDistanceAU * MinimumHierarchyRatio);

      return GenerateOrbit(SampleLogUniform(0.5d, 2d),
        minimumPeriapsisAU, totalMass, MaximumObserverEccentricity,
        inclinationRadians, ascendingNodeRadians);
    }

    private static KeplerianOrbitalElements GenerateOuterOrbit(StellarBodyNode[] bodies, double[] radiiAU,
      string hostNodeId, KeplerianOrbitalElements innerOrbit, KeplerianOrbitalElements observerOrbit,
      double inclinationRadians, double ascendingNodeRadians)
    {
      double massA = bodies[0].MassSolar;
      double massB = bodies[1].MassSolar;
      double massC = bodies[2].MassSolar;
      double massAB = massA + massB;

      double innerApoapsisAU = innerOrbit.ApoapsisDistanceAU;
      double observerApoapsisAU = observerOrbit.ApoapsisDistanceAU;

      double extentAB = InnerBinaryExtentAU(bodies, radiiAU, innerOrbit);
      double extentC = radiiAU[2];

      if (hostNodeId is "node_a" or "node_b")
      {
        double companionMass = hostNodeId == "node_a"
          ? massB
          : massA;

        double hostDisplacementAU = innerApoapsisAU * companionMass / massAB;

        extentAB = Math.Max(extentAB, hostDisplacementAU + observerApoapsisAU);
      }
      else if (hostNodeId == "node_ab")
      {
        extentAB = Math.Max(extentAB, observerApoapsisAU);
      }
      else if (hostNodeId == "node_c")
      {
        extentC = Math.Max(extentC, observerApoapsisAU);
      }

      double minimumPeriapsisAU = StellarClearanceFactor * (extentAB + extentC);

      minimumPeriapsisAU = Math.Max(minimumPeriapsisAU,
        MinimumHierarchySeparationAU(Math.Max(extentAB, innerApoapsisAU), massAB, massC) + extentC);

      minimumPeriapsisAU = Math.Max(minimumPeriapsisAU,
        MinimumHierarchySeparationAU(extentC, massC, massAB) + extentAB);

      // protect an observer orbit around an individual member of AB from the distant outer companion
      if (hostNodeId is "node_a" or "node_b")
      {
        double hostMass = hostNodeId == "node_a"
          ? massA
          : massB;

        minimumPeriapsisAU = Math.Max(minimumPeriapsisAU,
          MinimumHierarchySeparationAU(observerApoapsisAU, hostMass, massC) + extentAB + extentC);
      }

      return GenerateOrbit(0d,
        minimumPeriapsisAU, massAB + massC, MaximumStellarEccentricity,
        inclinationRadians, ascendingNodeRadians);
    }

    private static (StellarNode Root, PlanetaryOrbitalData Planet) GenerateOrbitalSystem(StellarBodyNode[] bodies,
      double[] radiiAU, string hostNodeId, int seed)
    {
      double inclination = SampleIsotropicInclination();
      double ascendingNode = SampleAngleRadians();

      var orientations = GenerateOrbitalOrientations(bodies.Length, hostNodeId,
        inclination, ascendingNode, seed);

      KeplerianOrbitalElements observerOrbit = null;
      KeplerianOrbitalElements innerOrbit = null;
      KeplerianOrbitalElements outerOrbit = null;

      // circumstellar observer orbits must exist before generating any enclosing stellar orbits
      if (hostNodeId != "node_ab")
      {
        int hostIndex = hostNodeId[^1] - 'a';

        observerOrbit = GenerateCircumstellarObserverOrbit(bodies[hostIndex].MassSolar, radiiAU[hostIndex], 
          orientations.Observer.InclinationRadians, orientations.Observer.AscendingNodeRadians);
      }

      if (bodies.Length >= 2)
      {
        innerOrbit = GenerateInnerOrbit(bodies, radiiAU, hostNodeId, observerOrbit,
          orientations.Inner.InclinationRadians, orientations.Inner.AscendingNodeRadians);
      }

      // a circumbinary observer orbit depends on the already generated inner stellar binary
      if (hostNodeId == "node_ab")
      {
        observerOrbit = GenerateCircumbinaryObserverOrbit(bodies, radiiAU, innerOrbit,
          orientations.Observer.InclinationRadians, orientations.Observer.AscendingNodeRadians);
      }

      if (bodies.Length == 3)
      {
        outerOrbit = GenerateOuterOrbit(bodies, radiiAU, hostNodeId, innerOrbit, observerOrbit,
          orientations.Outer.InclinationRadians, orientations.Outer.AscendingNodeRadians);
      }

      StellarNode root = CreateStellarHierarchy(bodies, innerOrbit, outerOrbit);
      PlanetaryOrbitalData planet = PlanetaryOrbitalData.FromHierarchy(root, hostNodeId, observerOrbit);

      return (root, planet);
    }

    private static ObserverFrameData GenerateObserver()
    {
      return new ObserverFrameData(SampleUniform(0d, MaximumObserverObliquityRadians),
        SampleAngleRadians(), SampleAngleRadians());
    }

    public static PhysicalStellarSystem Generate(string systemId, IReadOnlyList<SavedLocalStar> stars, int seed,
      AstronomicalEpoch epoch)
    {
      return WithGenerationSeed(seed, () =>
      {
        StellarBodyNode[] bodies = CreateStellarBodies(stars);
        double[] radiiAU = GetStellarRadiiAU(stars);
        StellarSystemConfiguration configuration = SelectConfiguration(bodies.Length);
        string hostNodeId = SelectHostNodeId(configuration);

        var (root, planet) = GenerateOrbitalSystem(bodies, radiiAU, hostNodeId, seed);

        ObserverFrameData observer = GenerateObserver();

        return new PhysicalStellarSystem(systemId, root, planet, epoch, observer);
      });
    }

    public static PhysicalStellarSystem AlignObserver(PhysicalStellarSystem system, long absoluteTicks,
      AstronomicalVector3 desiredObserverDirection)
    {
      PhysicalStellarSystemState snapshot = PhysicalStellarSystemSolver.SolveAtAbsoluteTicks(system, absoluteTicks);
      AstronomicalVector3 hostDirection = -snapshot.PlanetaryState.RelativeState.PositionAU;

      ObserverFrameData observer = ObserverFrameAlignmentUtil.AlignAtAbsoluteTicks(system.Observer, system.Planet.Orbit,
        system.Epoch, absoluteTicks, hostDirection, desiredObserverDirection);

      return new PhysicalStellarSystem(system.SystemId, system.Root, system.Planet, system.Epoch, observer);
    }

    private static double SampleMutualInclination(double sigmaRadians, double maximumRadians)
    {
      double ratio = maximumRadians / sigmaRadians;

      double maximumProbability = 1d - Math.Exp(-0.5d * ratio * ratio);
      double probability = SampleUniform(0d, 1d) * maximumProbability;
      double inclination = sigmaRadians * Math.Sqrt(-2d * Math.Log(1d - probability));

      return Math.Min(inclination, maximumRadians);
    }

    private static AstronomicalVector3 GetOrbitalNormal(double inclinationRadians, double ascendingNodeRadians)
    {
      double sinI = Math.Sin(inclinationRadians);
      double cosI = Math.Cos(inclinationRadians);

      double sinO = Math.Sin(ascendingNodeRadians);
      double cosO = Math.Cos(ascendingNodeRadians);

      return new AstronomicalVector3(-sinI * sinO, -cosI, sinI * cosO);
    }

    private static (double InclinationRadians, double AscendingNodeRadians) OffsetOrbitalPlane(
      double referenceInclinationRadians, double referenceAscendingNodeRadians, double mutualInclinationRadians,
      double azimuthRadians)
    {
      if (mutualInclinationRadians == 0d)
      {
        return (referenceInclinationRadians, referenceAscendingNodeRadians);
      }

      AstronomicalVector3 normal = GetOrbitalNormal(referenceInclinationRadians, referenceAscendingNodeRadians);

      double sinI = Math.Sin(referenceInclinationRadians);
      double cosI = Math.Cos(referenceInclinationRadians);

      double sinO = Math.Sin(referenceAscendingNodeRadians);
      double cosO = Math.Cos(referenceAscendingNodeRadians);

      AstronomicalVector3 u = new(-cosI * sinO, sinI, cosI * cosO);
      AstronomicalVector3 v = AstronomicalVector3.Cross(normal, u);

      AstronomicalVector3 tiltDirection = u * Math.Cos(azimuthRadians) + v * Math.Sin(azimuthRadians);
      AstronomicalVector3 tiltedNormal = normal * Math.Cos(mutualInclinationRadians) +
                                         tiltDirection * Math.Sin(mutualInclinationRadians);

      double horizontalMagnitude = Math.Sqrt(tiltedNormal.X * tiltedNormal.X + tiltedNormal.Z * tiltedNormal.Z);

      double inclination = Math.Atan2(horizontalMagnitude, -tiltedNormal.Y);

      double ascendingNode = horizontalMagnitude > 1e-12d
        ? Math.Atan2(-tiltedNormal.X, tiltedNormal.Z)
        : referenceAscendingNodeRadians;

      if (ascendingNode < 0d)
        ascendingNode += 2d * Math.PI;

      if (ascendingNode >= 2d * Math.PI)
        ascendingNode -= 2d * Math.PI;

      return (inclination, ascendingNode);
    }

    private static (double InclinationRadians, double AscendingNodeRadians) GenerateRelativeOrbitalOrientation(
      double referenceInclinationRadians, double referenceAscendingNodeRadians, double sigmaRadians,
      double maximumRadians)
    {
      double mutualInclination = SampleMutualInclination(sigmaRadians, maximumRadians);

      return OffsetOrbitalPlane(referenceInclinationRadians, referenceAscendingNodeRadians, mutualInclination,
        SampleAngleRadians());
    }

    private static ((double InclinationRadians, double AscendingNodeRadians) Observer,
      (double InclinationRadians, double AscendingNodeRadians) Inner,
      (double InclinationRadians, double AscendingNodeRadians) Outer)
      GenerateOrbitalOrientations(int starCount, string hostNodeId, double inclinationRadians,
        double ascendingNodeRadians,
        int seed)
    {
      var reference =
        (InclinationRadians: inclinationRadians, AscendingNodeRadians: ascendingNodeRadians);

      if (starCount == 1)
        return (reference, reference, reference);

      return WithGenerationSeed(
        seed ^ OrbitalOrientationSeedSalt,
        () =>
        {
          var inner = reference;
          var outer = reference;

          if (starCount == 3)
          {
            outer = GenerateRelativeOrbitalOrientation(inner.InclinationRadians, inner.AscendingNodeRadians,
              StellarInclinationSigma, MaximumStellarMutualInclination);
          }

          var observerReference = hostNodeId == "node_c"
            ? outer
            : inner;

          var (sigma, maximum) = hostNodeId == "node_ab"
            ? (CircumbinaryInclinationSigma, MaximumCircumbinaryMutualInclination)
            : (CircumstellarInclinationSigma, MaximumCircumstellarMutualInclination);

          var observer = observerReference;

          var secondaryReference = hostNodeId == "node_c" ? inner : outer;

          for (int attempt = 0; attempt < MaximumOrientationAttempts; attempt++)
          {
            var candidate = GenerateRelativeOrbitalOrientation(
              observerReference.InclinationRadians, observerReference.AscendingNodeRadians, sigma, maximum);

            if (starCount == 3 && 
                GetMutualInclination(candidate, secondaryReference) > MaximumPairwiseMutualInclination)
            {
              continue;
            }

            observer = candidate;
            break;
          }

          return (observer, inner, outer);
        });
    }
    
    private static double GetMutualInclination((double InclinationRadians, double AscendingNodeRadians) first,
      (double InclinationRadians, double AscendingNodeRadians) second)
    {
      AstronomicalVector3 firstNormal = GetOrbitalNormal(first.InclinationRadians, first.AscendingNodeRadians);
      AstronomicalVector3 secondNormal = GetOrbitalNormal(second.InclinationRadians, second.AscendingNodeRadians);

      return Math.Atan2(
        AstronomicalVector3.Cross(firstNormal, secondNormal).Magnitude,
        AstronomicalVector3.Dot(firstNormal, secondNormal));
    }
  }
}