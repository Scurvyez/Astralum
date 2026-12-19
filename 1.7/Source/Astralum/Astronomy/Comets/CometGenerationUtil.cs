using System;
using System.Collections.Generic;
using Astralum.Astronomy.CelestialObjects;
using Astralum.Astronomy.LocalStars.Data;
using Astralum.Astronomy.Physics;
using Astralum.Astronomy.Physics.Orbits;
using Astralum.Astronomy.Physics.Persistence;
using Astralum.Astronomy.Physics.Systems;
using Astralum.Astronomy.Physics.Systems.Hierarchy;
using Astralum.Astronomy.Physics.Time;
using Astralum.WorldComponents;
using Verse;

namespace Astralum.Astronomy.Comets
{
  public static class CometGenerationUtil
  {
    private const int GenerationSeedSalt = 0x43A7E219;

    private const int MinimumPopulation = 0;
    private const int MaximumPopulation = 8;
    private const int MaximumGenerationAttempts = 32;

    private const double MinimumEccentricity = 0.65d;
    private const double MaximumEccentricity = 0.98d;

    private const double StellarClearanceFactor = 5d;
    private const double MinimumHierarchyRatio = 10d;
    private const double MaximumTidalPerturbation = 0.001d;
    private const double MaximumOrbitalSpeedFraction = 0.01d;

    public static void EnsureGenerated()
    {
      WorldComponent_CelestialObjectDataCache data = CometDataUtil.Data;

      if (data == null || data.CometsGenerated || data.PhysicalSystem == null)
        return;

      Rand.PushState();

      try
      {
        Rand.Seed = Find.World.info.Seed ^ GenerationSeedSalt;

        data.Comets = GeneratePopulation(data);
        data.CometsGenerated = true;
      }
      finally
      {
        Rand.PopState();
      }
    }

    private static List<SavedComet> GeneratePopulation(WorldComponent_CelestialObjectDataCache data)
    {
      int targetCount = Rand.RangeInclusive(MinimumPopulation, MaximumPopulation);

      List<SavedComet> comets = new(targetCount);

      if (targetCount == 0)
        return comets;

      PhysicalStellarSystem system = data.PhysicalSystem;
      StellarNode host = system.Planet.Host;

      double minimumPeriapsisAU = GetMinimumPeriapsisAU(host, data.LocalStars);
      double maximumApoapsisAU = GetMaximumApoapsisAU(system, host, data.LocalStars);

      if (minimumPeriapsisAU >= maximumApoapsisAU)
        return comets;

      for (int i = 0; i < targetCount; i++)
      {
        KeplerianOrbitalElements orbit = TryGenerateOrbit(system, minimumPeriapsisAU, maximumApoapsisAU);

        if (orbit == null)
          continue;

        int index = comets.Count;

        SavedComet comet = new()
        {
          id = $"comet_{Find.World.info.seedString}_{index}",
          generatedName = $"{data.LocalStarSystem.systemName}-C{index + 1}",
          hostNodeId = host.NodeId,

          orbitalElements = SavedKeplerianOrbitalElements.Capture(orbit),

          nucleusRadiusKm = (float)SampleLogUniform(0.5d, 15d),
          activityCoefficient = Rand.Range(0.5f, 1.5f),
          visualSeed = Rand.Range(0, int.MaxValue)
        };

        comets.Add(comet);
      }

      if (comets.Count > 0)
        EstablishEarlyPeriapsis(system, comets);

      return comets;
    }
    
    private static double GetMinimumPeriapsisAU(StellarNode host, List<SavedLocalStar> stars)
    {
      double minimum = GetNodeExtentAU(host, stars) * StellarClearanceFactor;

      if (host is StellarBinaryNode binary)
      {
        minimum = Math.Max(minimum, binary.RelativeOrbit.ApoapsisDistanceAU * MinimumHierarchyRatio);
      }

      return minimum;
    }
    
    private static double GetMaximumApoapsisAU(PhysicalStellarSystem system, StellarNode host, List<SavedLocalStar> stars)
    {
      double maximum = double.PositiveInfinity;

      StellarNode current = host;
      double hostOffsetAU = 0d;

      while (!ReferenceEquals(current, system.Root))
      {
        StellarBinaryNode parent = null;
        StellarNode companion = null;

        foreach (StellarBinaryNode binary in system.Binaries)
        {
          if (ReferenceEquals(binary.Primary, current))
          {
            parent = binary;
            companion = binary.Secondary;
            break;
          }

          if (ReferenceEquals(binary.Secondary, current))
          {
            parent = binary;
            companion = binary.Primary;
            break;
          }
        }

        if (parent == null)
          throw new InvalidOperationException($"Unable to resolve parent of stellar node '{current.NodeId}'.");

        double minimumSeparation =
          parent.RelativeOrbit.PeriapsisDistanceAU - hostOffsetAU - GetNodeExtentAU(companion, stars);

        if (minimumSeparation <= 0d)
          return 0d;

        double massRatio = companion.TotalMassSolar / host.TotalMassSolar;
        double tidalFactor = Math.Pow(massRatio / MaximumTidalPerturbation, 1d / 3d);
        double permittedApoapsis = minimumSeparation / Math.Max(MinimumHierarchyRatio, tidalFactor);

        maximum = Math.Min(maximum, permittedApoapsis);

        hostOffsetAU += parent.RelativeOrbit.ApoapsisDistanceAU * (companion.TotalMassSolar / parent.TotalMassSolar);

        current = parent;
      }

      return maximum;
    }
    
    private static double GetNodeExtentAU(StellarNode node, List<SavedLocalStar> stars)
    {
      if (node is StellarBodyNode body)
      {
        SavedLocalStar star = stars.GetById(body.StarId);

        if (star == null) throw new InvalidOperationException($"Missing stellar data for '{body.StarId}'.");

        return AstronomicalUnits.SolarRadiiToAU(star.radius);
      }

      if (node is StellarBinaryNode binary)
      {
        double separation = binary.RelativeOrbit.ApoapsisDistanceAU;
        double primaryExtent = separation * binary.SecondaryMassFraction + GetNodeExtentAU(binary.Primary, stars);
        double secondaryExtent = separation * binary.PrimaryMassFraction + GetNodeExtentAU(binary.Secondary, stars);

        return Math.Max(primaryExtent, secondaryExtent);
      }

      throw new NotSupportedException($"Unsupported stellar node type: {node.GetType().Name}");
    }
    
    private static KeplerianOrbitalElements TryGenerateOrbit(PhysicalStellarSystem system, double minimumPeriapsisAU, 
      double maximumApoapsisAU)
    {
      double planetAxis = system.Planet.SemiMajorAxisAU;
      double hostMass = system.Planet.HostMassSolar;
      double maximumSpeed = AstronomicalConstants.SpeedOfLight * MaximumOrbitalSpeedFraction;
      double mu = AstronomicalConstants.SolarGravitationalParameter * hostMass;

      for (int attempt = 0; attempt < MaximumGenerationAttempts; attempt++)
      {
        double eccentricity = SampleUniform(MinimumEccentricity, MaximumEccentricity);

        double speedLimitedPeriapsisAU =
          mu * (1d + eccentricity) / (maximumSpeed * maximumSpeed) / AstronomicalConstants.MetersPerAstronomicalUnit;

        double minimumPeriapsis = Math.Max(minimumPeriapsisAU, speedLimitedPeriapsisAU);

        GetPeriodRange(out double minimumPeriod, out double maximumPeriod);

        double minimumAxis = Math.Max(minimumPeriapsis / (1d - eccentricity), planetAxis * Math.Pow(minimumPeriod, 2d / 3d));
        double maximumAxis = Math.Min(maximumApoapsisAU / (1d + eccentricity), planetAxis * Math.Pow(maximumPeriod, 2d / 3d));

        if (minimumAxis > maximumAxis)
          continue;

        double semiMajorAxis = SampleLogUniform(minimumAxis, maximumAxis);

        GetOrbitalOrientation(system, out double inclination, out double ascendingNode);

        return new KeplerianOrbitalElements(semiMajorAxis, eccentricity, inclination, ascendingNode,
          SampleAngleRadians(), SampleAngleRadians());
      }

      return null;
    }
    
    /// <summary>
    /// These values represent orbital periods relative to the planet's orbital period — effectively RimWorld calendar years.
    /// </summary>
    private static void GetPeriodRange(out double minimumPeriod, out double maximumPeriod)
    {
      float roll = Rand.Value;

      switch (roll)
      {
        case < 0.70f:
          minimumPeriod = 1d;
          maximumPeriod = 4d;
          break;
        case < 0.95f:
          minimumPeriod = 4d;
          maximumPeriod = 12d;
          break;
        default:
          minimumPeriod = 12d;
          maximumPeriod = 60d;
          break;
      }
    }
    
    private static void GetOrbitalOrientation(PhysicalStellarSystem system, out double inclination,
      out double ascendingNode)
    {
      if (system.StarCount == 1)
      {
        inclination = Math.Acos(SampleUniform(-1d, 1d));
        ascendingNode = SampleAngleRadians();
        return;
      }

      KeplerianOrbitalElements reference = system.Planet.Orbit;

      double i = reference.InclinationRadians;
      double omega = reference.LongitudeOfAscendingNodeRadians;

      double maxTilt = system.Planet.IsCircumbinary
        ? 10d * AstronomicalConstants.DegreesToRadians
        : 20d * AstronomicalConstants.DegreesToRadians;

      double tilt = Math.Acos(SampleUniform(Math.Cos(maxTilt), 1d));

      double azimuth = SampleAngleRadians();

      double sinI = Math.Sin(i);
      double cosI = Math.Cos(i);
      double sinOmega = Math.Sin(omega);
      double cosOmega = Math.Cos(omega);

      double cosTilt = Math.Cos(tilt);
      double sinTilt = Math.Sin(tilt);

      double u = Math.Cos(azimuth) * sinTilt;
      double v = Math.Sin(azimuth) * sinTilt;

      // orbital pole in conventional inclination/node coordinates
      double x = sinI * sinOmega * cosTilt + cosI * sinOmega * u + cosOmega * v;
      double y = -sinI * cosOmega * cosTilt - cosI * cosOmega * u + sinOmega * v;
      double z = cosI * cosTilt - sinI * u;

      inclination = Math.Acos(Math.Max(-1d, Math.Min(1d, z)));
      ascendingNode = KeplerianOrbitUtil.NormalizeAngleRadians(Math.Atan2(x, -y));
    }
    
    /// <summary>
    /// Schedules the first comet's next periapsis through its initial orbital phase.
    /// Accounts for existing saves by measuring the intended delay from the currently available astronomical time, rather than always assuming a new world's epoch.
    /// </summary>
    private static void EstablishEarlyPeriapsis(PhysicalStellarSystem system, List<SavedComet> comets)
    {
      SavedComet comet = comets[0];
      KeplerianOrbitalElements orbit = comet.orbitalElements.Restore();

      double meanMotion = KeplerianOrbitUtil.MeanMotionRadiansPerYear(orbit, system.Planet.HostMassSolar);
      double periodYears = AstronomicalConstants.TwoPi / meanMotion;
      double maximumDelayYears = Math.Min(periodYears, system.PlanetaryPeriodYears * 2d);
      double delayYears = SampleUniform(maximumDelayYears * 0.1d, maximumDelayYears * 0.9d);
      double currentYears = AstronomicalTimeUtil.CurrentPhysicalYears(system.Clock);

      double meanAnomalyAtEpoch = KeplerianOrbitUtil.NormalizeAngleRadians(-meanMotion * (currentYears + delayYears));

      comet.orbitalElements.meanAnomalyAtEpochRadians = meanAnomalyAtEpoch;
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
  }
}