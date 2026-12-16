using System;
using Astralum.Astronomy.LocalStars;
using Astralum.Astronomy.Physics.Observation;
using Astralum.Astronomy.Physics.Observer;
using Astralum.Astronomy.Physics.Orbits;
using Astralum.Astronomy.Physics.Systems;
using Astralum.Astronomy.Physics.Time;

namespace Astralum.Debugging
{
  /// <summary>
  /// Provides deterministic physical stellar systems
  /// exclusively for stellar trajectory validation.
  ///
  /// These systems are independent of world generation,
  /// persistent stellar data and the active game.
  /// </summary>
  public static class StellarTrajectoryReferenceSystems
  {
    private const double DegToRad = Math.PI / 180d;

    public static PhysicalStellarSystem[] CreateAll()
    {
      return new[]
      {
        CreateSingleStar(),
        CreateBinaryCircumstellar(),
        CreateBinaryCircumbinary(),
        CreateTripleCircumstellar(),
        CreateTripleCircumbinary()
      };
    }

    private static StellarBodyNode CreateStar(
      string id,
      double massSolar)
    {
      return new StellarBodyNode(
        $"Node-{id}",
        id,
        massSolar);
    }

    private static KeplerianOrbitalElements CreateOrbit(
      double semiMajorAxisAU,
      double eccentricity,
      double inclinationDegrees = 0d,
      double ascendingNodeDegrees = 0d,
      double periapsisDegrees = 0d,
      double meanAnomalyDegrees = 0d)
    {
      return new KeplerianOrbitalElements(
        semiMajorAxisAU,
        eccentricity,
        inclinationDegrees * DegToRad,
        ascendingNodeDegrees * DegToRad,
        periapsisDegrees * DegToRad,
        meanAnomalyDegrees * DegToRad);
    }

    private static PhysicalStellarSystem CreateSystem(
      string systemId,
      StellarNode root,
      StellarNode planetaryHost,
      KeplerianOrbitalElements planetaryOrbit)
    {
      PlanetaryOrbitalData planet =
        new PlanetaryOrbitalData(
          planetaryHost,
          planetaryOrbit);

      AstronomicalEpoch epoch =
        new AstronomicalEpoch(0L);

      ObserverFrameData observer =
        new ObserverFrameData(
          23.5d * DegToRad,
          37d * DegToRad,
          73d * DegToRad);

      return new PhysicalStellarSystem(
        systemId,
        root,
        planet,
        epoch,
        observer);
    }

    public static PhysicalStellarSystem CreateSingleStar()
    {
      StellarBodyNode a = CreateStar("A", 1d);

      return CreateSystem(
        "Trajectory-Single",
        a,
        a,
        CreateOrbit(
          1d,
          0.2d,
          15d,
          30d,
          45d,
          60d));
    }

    public static PhysicalStellarSystem
      CreateBinaryCircumstellar()
    {
      StellarBodyNode a = CreateStar("A", 1.1d);
      StellarBodyNode b = CreateStar("B", 0.7d);

      StellarBinaryNode root =
        new StellarBinaryNode(
          "Binary-AB",
          a,
          b,
          CreateOrbit(
            20d,
            0.25d,
            12d,
            25d,
            40d,
            80d));

      return CreateSystem(
        "Trajectory-Binary-S",
        root,
        a,
        CreateOrbit(
          1.2d,
          0.15d,
          7d,
          35d,
          55d,
          20d));
    }

    public static PhysicalStellarSystem
      CreateBinaryCircumbinary()
    {
      StellarBodyNode a = CreateStar("A", 1.2d);
      StellarBodyNode b = CreateStar("B", 0.8d);

      StellarBinaryNode root =
        new StellarBinaryNode(
          "Binary-AB",
          a,
          b,
          CreateOrbit(
            0.2d,
            0.1d,
            8d,
            20d,
            35d,
            70d));

      return CreateSystem(
        "Trajectory-Binary-P",
        root,
        root,
        CreateOrbit(
          1.5d,
          0.12d,
          14d,
          45d,
          65d,
          110d));
    }

    public static PhysicalStellarSystem
      CreateTripleCircumstellar()
    {
      StellarBodyNode a = CreateStar("A", 1.05d);
      StellarBodyNode b = CreateStar("B", 0.75d);
      StellarBodyNode c = CreateStar("C", 0.5d);

      StellarBinaryNode inner =
        new StellarBinaryNode(
          "Binary-AB",
          a,
          b,
          CreateOrbit(
            15d,
            0.2d,
            10d,
            25d,
            40d,
            65d));

      StellarBinaryNode root =
        new StellarBinaryNode(
          "Binary-ABC",
          inner,
          c,
          CreateOrbit(
            150d,
            0.15d,
            25d,
            75d,
            30d,
            120d));

      return CreateSystem(
        "Trajectory-Triple-S",
        root,
        a,
        CreateOrbit(
          0.9d,
          0.18d,
          6d,
          15d,
          50d,
          95d));
    }

    public static PhysicalStellarSystem
      CreateTripleCircumbinary()
    {
      StellarBodyNode a = CreateStar("A", 1.15d);
      StellarBodyNode b = CreateStar("B", 0.85d);
      StellarBodyNode c = CreateStar("C", 0.6d);

      StellarBinaryNode inner =
        new StellarBinaryNode(
          "Binary-AB",
          a,
          b,
          CreateOrbit(
            0.15d,
            0.08d,
            5d,
            30d,
            60d,
            100d));

      StellarBinaryNode root =
        new StellarBinaryNode(
          "Binary-ABC",
          inner,
          c,
          CreateOrbit(
            40d,
            0.2d,
            28d,
            80d,
            45d,
            150d));

      return CreateSystem(
        "Trajectory-Triple-P",
        root,
        inner,
        CreateOrbit(
          1.4d,
          0.1d,
          12d,
          40d,
          70d,
          35d));
    }

    /// <summary>
    /// Creates temporary stellar records matching the
    /// identities of a physical reference system.
    ///
    /// These records are never registered with the game
    /// or added to persistent local stellar data.
    /// </summary>
    public static SavedLocalStar[] CreateStellarRecords(
      PhysicalStellarSystem system)
    {
      if (system == null)
        throw new ArgumentNullException(nameof(system));

      SavedLocalStar[] records =
        new SavedLocalStar[system.StarCount];

      for (int i = 0; i < system.StarCount; i++)
      {
        StellarBodyNode star = system.Stars[i];

        records[i] = new SavedLocalStar
        {
          id = star.StarId,
          generatedName = $"Reference Star {star.StarId}",
          systemName = system.SystemId,
          systemIndex = i,
          mass = (float)star.MassSolar,
          radius = (float)Math.Pow(star.MassSolar, 0.8d)
        };
      }

      return records;
    }

    /// <summary>
    /// Produces an instantaneous observation using the
    /// existing production stellar observation solver.
    /// </summary>
    public static ObservedStellarSystemState CreateObservation(
      PhysicalStellarSystem system,
      double elapsedPhysicalYears)
    {
      if (system == null)
        throw new ArgumentNullException(nameof(system));

      PhysicalStellarSystemState physicalState =
        PhysicalStellarSystemSolver.SolveAtPhysicalTime(
          system,
          elapsedPhysicalYears);

      SavedLocalStar[] records =
        CreateStellarRecords(system);

      return StellarObservationSolver.Solve(
        physicalState,
        records);
    }
  }
}