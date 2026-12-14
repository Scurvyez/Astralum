using System;
using System.Collections.Generic;
using Astralum.Astronomy.Physics.Observer;
using Astralum.Astronomy.Physics.Orbits;
using Astralum.Astronomy.Physics.Time;

namespace Astralum.Astronomy.Physics.Systems.Reference
{
  /// <summary>
  /// Deterministic physical stellar systems used for astronomical validation and development.
  /// These systems are reference fixtures, not procedurally generated gameplay systems.
  /// </summary>
  public static class ReferenceStellarSystems
  {
    public const double StarAMassSolar = 1d;
    public const double StarBMassSolar = 0.6d;
    public const double StarCMassSolar = 0.4d;
    public const long DefaultEpochTicks = 100_000L;

    public static AstronomicalEpoch DefaultEpoch => new(DefaultEpochTicks);

    public static IReadOnlyList<StellarSystemConfiguration> SupportedConfigurations { get; } = Array.AsReadOnly([
      StellarSystemConfiguration.SingleCircumstellar,
      StellarSystemConfiguration.BinaryCircumstellar,
      StellarSystemConfiguration.BinaryCircumbinary,
      StellarSystemConfiguration.TripleCircumstellar,
      StellarSystemConfiguration.TripleCircumbinary
    ]);

    public static PhysicalStellarSystem Create(StellarSystemConfiguration configuration)
    {
      return Create(configuration, DefaultEpoch);
    }

    public static PhysicalStellarSystem Create(StellarSystemConfiguration configuration, AstronomicalEpoch epoch)
    {
      return configuration switch
      {
        StellarSystemConfiguration.SingleCircumstellar => CreateSingleCircumstellar(epoch),
        StellarSystemConfiguration.BinaryCircumstellar => CreateBinaryCircumstellar(epoch),
        StellarSystemConfiguration.BinaryCircumbinary => CreateBinaryCircumbinary(epoch),
        StellarSystemConfiguration.TripleCircumstellar => CreateTripleCircumstellar(epoch),
        StellarSystemConfiguration.TripleCircumbinary => CreateTripleCircumbinary(epoch),
        _ => throw new ArgumentOutOfRangeException(nameof(configuration), configuration,
          "No reference system exists for this configuration.")
      };
    }

    public static IReadOnlyList<PhysicalStellarSystem> CreateAll()
    {
      return CreateAll(DefaultEpoch);
    }

    public static IReadOnlyList<PhysicalStellarSystem> CreateAll(AstronomicalEpoch epoch)
    {
      List<PhysicalStellarSystem> systems = [];

      foreach (StellarSystemConfiguration configuration in SupportedConfigurations)
      {
        systems.Add(Create(configuration, epoch));
      }

      return systems.AsReadOnly();
    }

    // shared stellar reference bodies
    private static StellarBodyNode CreateStarA()
    {
      return new StellarBodyNode("node_a", "star_a", StarAMassSolar);
    }

    private static StellarBodyNode CreateStarB()
    {
      return new StellarBodyNode("node_b", "star_b", StarBMassSolar);
    }

    private static StellarBodyNode CreateStarC()
    {
      return new StellarBodyNode("node_c", "star_c", StarCMassSolar);
    }

    // shared orbital construction
    private static KeplerianOrbitalElements CreateOrbit(double semiMajorAxisAU, double eccentricity,
      double meanAnomalyRadians)
    {
      return new KeplerianOrbitalElements(
        semiMajorAxisAU,
        eccentricity,
        0d, // inclination
        0d, // longitude of ascending node
        0d, // argument of periapsis
        meanAnomalyRadians
      );
    }

    private static StellarBinaryNode CreateInnerBinary(double semiMajorAxisAU)
    {
      return new StellarBinaryNode(
        "node_ab",
        CreateStarA(),
        CreateStarB(),
        CreateOrbit(semiMajorAxisAU, 0.1d, Math.PI / 2d)
      );
    }

    private static StellarBinaryNode CreateOuterBinary(StellarBinaryNode inner, double semiMajorAxisAU)
    {
      return new StellarBinaryNode(
        "node_abc",
        inner,
        CreateStarC(),
        CreateOrbit(semiMajorAxisAU, 0.15d, Math.PI)
      );
    }

    private static PlanetaryOrbitalData CreatePlanet(StellarNode host, double semiMajorAxisAU)
    {
      return new PlanetaryOrbitalData(
        host,
        CreateOrbit(semiMajorAxisAU, 0.05d, 0d)
      );
    }
    
    private static ObserverFrameData CreateObserver()
    {
      return new ObserverFrameData(
        23.44d * AstronomicalConstants.DegreesToRadians,
        Math.PI / 4d,
        Math.PI / 2d);
    }

    // 1. single circumstellar
    public static PhysicalStellarSystem CreateSingleCircumstellar(AstronomicalEpoch epoch)
    {
      StellarBodyNode a = CreateStarA();

      return new PhysicalStellarSystem("reference_single_circumstellar", 
        a, 
        CreatePlanet(a, 1d), epoch, CreateObserver());
    }

    // 2. binary circumstellar
    public static PhysicalStellarSystem CreateBinaryCircumstellar(AstronomicalEpoch epoch)
    {
      StellarBinaryNode ab = CreateInnerBinary(20d);

      return new PhysicalStellarSystem("reference_binary_circumstellar", 
        ab, 
        CreatePlanet(ab.Primary, 1d), epoch, CreateObserver());
    }

    // 3. binary circumbinary
    public static PhysicalStellarSystem CreateBinaryCircumbinary(AstronomicalEpoch epoch)
    {
      StellarBinaryNode ab = CreateInnerBinary(0.2d);

      return new PhysicalStellarSystem("reference_binary_circumbinary", 
        ab, 
        CreatePlanet(ab, 1.2d), epoch, CreateObserver());
    }

    // 4. triple circumstellar
    public static PhysicalStellarSystem CreateTripleCircumstellar(AstronomicalEpoch epoch)
    {
      StellarBinaryNode ab = CreateInnerBinary(20d);
      StellarBinaryNode abc = CreateOuterBinary(ab, 200d);

      return new PhysicalStellarSystem("reference_triple_circumstellar",
        abc,
        CreatePlanet(ab.Primary, 1d), epoch, CreateObserver());
    }

    // 5. triple circumbinary
    public static PhysicalStellarSystem CreateTripleCircumbinary(AstronomicalEpoch epoch)
    {
      StellarBinaryNode ab = CreateInnerBinary(0.2d);
      StellarBinaryNode abc = CreateOuterBinary(ab, 30d);

      return new PhysicalStellarSystem("reference_triple_circumbinary",
        abc, 
        CreatePlanet(ab, 1.2d), epoch, CreateObserver());
    }
  }
}