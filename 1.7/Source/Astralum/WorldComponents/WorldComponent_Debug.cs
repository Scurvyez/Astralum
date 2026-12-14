using Astralum.API;
using Astralum.Astronomy.Physics;
using Astralum.Astronomy.Physics.Orbits;
using Astralum.Astronomy.Physics.Persistence;
using Astralum.Astronomy.Physics.Systems;
using Astralum.Astronomy.Physics.Systems.Reference;
using Astralum.Astronomy.Physics.Time;
using Astralum.Astronomy.SkyGrid;
using RimWorld.Planet;

namespace Astralum.WorldComponents
{
  public class WorldComponent_Debug : WorldComponent
  {
    public WorldComponent_Debug(World world) : base(world)
    {
      //SkyCoordUtil.DebugValidateCoordinates();
      //CelestialTransformUtil.DebugValidateGalacticPlane();
      //SkyGridLabelUtil.DebugValidateLabels();
      //AstronomicalValidationUtil.DebugValidateUnitsAndVectors();
      //AstronomicalClockValidationUtil.DebugValidateClock();
      //KeplerianOrbitValidationUtil.DebugValidateOrbitalElements();
      //StellarHierarchyValidationUtil.DebugValidateHierarchy();
      //PlanetaryOrbitValidationUtil.DebugValidatePlanetaryOrbits();
      
      //AstronomicalEpoch epoch = new(100_000L);
      //PhysicalStellarSystemValidationUtil.DebugValidatePhysicalSystems(epoch);
      //StellarSystemStructuralValidationUtil.DebugValidateStructure();
      
      //ReferenceStellarSystemValidationUtil.DebugValidateReferenceSystems();
      //ReferenceStellarSystemValidationUtil.DebugInspectReferenceSystems();
      
      //KeplerianOrbitalElementsPersistenceValidationUtil.DebugValidateOrbitalElementPersistence();
      //StellarNodePersistenceValidationUtil.DebugValidateStellarNodePersistence();
      //PlanetaryOrbitPersistenceValidationUtil.DebugValidatePlanetaryOrbitPersistence();
      //PhysicalStellarSystemPersistenceValidationUtil.DebugValidatePhysicalSystemPersistence();
      //PhysicalStellarSystemPersistenceValidationUtil.DebugValidateLocalStarSystemIntegration();
      //PhysicalStellarSystemPersistenceValidationUtil.DebugValidatePhysicalSystemLifecycle(world);
      
      //KeplerianOrbitValidationUtil.DebugValidateOrbitalPhase();
      //KeplerianOrbitValidationUtil.DebugValidateOrbitalElements();
      //KeplerianOrbitValidationUtil.DebugValidateKeplerSolver();
      //KeplerianOrbitValidationUtil.DebugValidateOrbitalPlane();
      //KeplerianOrbitValidationUtil.DebugValidateOrbitalOrientation();
      
      //BinaryOrbitValidationUtil.DebugValidateBinaryOrbits();
      //StellarHierarchySolverValidationUtil.DebugValidateHierarchySolver();
      //PlanetaryOrbitSolverValidationUtil.DebugValidatePlanetaryOrbitSolver();
      //PhysicalStellarSystemSolverValidationUtil.DebugValidatePhysicalSystemSolver();
      //PhysicalSystemNumericalValidationUtil.DebugValidateNumericalBehavior();
    }
  }
}