using System;
using Astralum.Astronomy.Physics.Orbits;
using Astralum.Debugging;

namespace Astralum.Astronomy.Physics.Persistence
{
  public static class KeplerianOrbitalElementsPersistenceValidationUtil
  {
    public static void DebugValidateOrbitalElementPersistence()
    {
      int passed = 0;
      int failed = 0;

      void Report(bool success, string name)
      {
        if (success)
        {
          passed++;
          AstraLog.Message($"PASS: {name}");
        }
        else
        {
          failed++;
          AstraLog.Error($"FAIL: {name}");
        }
      }

      void CheckExact(string name, double actual, double expected)
      {
        bool success = BitConverter.DoubleToInt64Bits(actual) == BitConverter.DoubleToInt64Bits(expected);

        Report(success, $"{name} | Actual: {actual:G17}, Expected: {expected:G17}");
      }

      void CheckRejected<TException>(string name, Action action) where TException : Exception
      {
        try
        {
          action();
          Report(false, $"{name} | No exception thrown");
        }
        catch (TException)
        {
          Report(true, name);
        }
        catch (Exception exception)
        {
          Report(false, $"{name} | Unexpected exception: " + exception.GetType().Name);
        }
      }

      KeplerianOrbitalElements CreateReferenceOrbit()
      {
        return new KeplerianOrbitalElements(
          1.2345678901234567d,
          0.1234567890123456d,
          0.3456789012345678d,
          1.4567890123456789d,
          2.5678901234567891d,
          3.6789012345678912d
        );
      }

      SavedKeplerianOrbitalElements CreateSavedOrbit()
      {
        return SavedKeplerianOrbitalElements.Capture(CreateReferenceOrbit());
      }

      void CheckEquivalent(string name, KeplerianOrbitalElements actual, KeplerianOrbitalElements expected)
      {
        CheckExact($"{name}: semimajor axis", actual.SemiMajorAxisAU, expected.SemiMajorAxisAU);
        CheckExact($"{name}: eccentricity", actual.Eccentricity, expected.Eccentricity);
        CheckExact($"{name}: inclination", actual.InclinationRadians, expected.InclinationRadians);
        CheckExact($"{name}: ascending node", actual.LongitudeOfAscendingNodeRadians, expected.LongitudeOfAscendingNodeRadians);
        CheckExact($"{name}: argument of periapsis", actual.ArgumentOfPeriapsisRadians, expected.ArgumentOfPeriapsisRadians);
        CheckExact($"{name}: mean anomaly", actual.MeanAnomalyAtEpochRadians, expected.MeanAnomalyAtEpochRadians);
      }

      AstraLog.Message("BEGIN ORBITAL ELEMENT PERSISTENCE VALIDATION");

      // 1. default persistence state (6 tests)
      SavedKeplerianOrbitalElements empty = new();

      Report(double.IsNaN(empty.semiMajorAxisAU), "Default semimajor axis is missing");
      Report(double.IsNaN(empty.eccentricity), "Default eccentricity is missing");
      Report(double.IsNaN(empty.inclinationRadians), "Default inclination is missing");
      Report(double.IsNaN(empty.longitudeOfAscendingNodeRadians), "Default ascending node is missing");
      Report(double.IsNaN(empty.argumentOfPeriapsisRadians), "Default argument of periapsis is missing");
      Report(double.IsNaN(empty.meanAnomalyAtEpochRadians), "Default mean anomaly is missing");

      // 2. runtime capture (6 tests)
      KeplerianOrbitalElements original = CreateReferenceOrbit();
      SavedKeplerianOrbitalElements saved = SavedKeplerianOrbitalElements.Capture(original);

      CheckExact("Captured semimajor axis", saved.semiMajorAxisAU, original.SemiMajorAxisAU);
      CheckExact("Captured eccentricity", saved.eccentricity, original.Eccentricity);
      CheckExact("Captured inclination", saved.inclinationRadians, original.InclinationRadians);
      CheckExact("Captured ascending node", saved.longitudeOfAscendingNodeRadians, original.LongitudeOfAscendingNodeRadians);
      CheckExact("Captured argument of periapsis", saved.argumentOfPeriapsisRadians, original.ArgumentOfPeriapsisRadians);
      CheckExact("Captured mean anomaly", saved.meanAnomalyAtEpochRadians, original.MeanAnomalyAtEpochRadians);

      // 3. runtime reconstruction (7 tests)
      KeplerianOrbitalElements restored = saved.Restore();

      CheckEquivalent("Restored orbit", restored, original);

      Report(!ReferenceEquals(original, restored), "Restoration creates a distinct runtime object");

      // 4. derived orbital geometry (5 tests)
      CheckExact("Restored semiminor axis", restored.SemiMinorAxisAU, original.SemiMinorAxisAU);
      CheckExact("Restored periapsis distance", restored.PeriapsisDistanceAU, original.PeriapsisDistanceAU);
      CheckExact("Restored apoapsis distance", restored.ApoapsisDistanceAU, original.ApoapsisDistanceAU);
      CheckExact("Restored semilatus rectum", restored.SemiLatusRectumAU, original.SemiLatusRectumAU);

      Report(restored.IsCircular == original.IsCircular, "Restored circular-orbit classification");

      // 5. valid zero-valued elements (7 tests)
      KeplerianOrbitalElements circular = new(1d, 0d, 0d,
        0d, 0d, 0d);
      KeplerianOrbitalElements restoredCircular = SavedKeplerianOrbitalElements.Capture(circular).Restore();

      CheckEquivalent("Circular orbit round trip", restoredCircular, circular);

      Report(restoredCircular.IsCircular, "Zero eccentricity remains a valid circular orbit");

      // 6. canonical angle preservation (6 tests)
      KeplerianOrbitalElements normalizedOrbit = new(2d, 0.2d, Math.PI,
        -Math.PI / 2d, AstronomicalConstants.TwoPi + 0.25d,
        -AstronomicalConstants.TwoPi);

      KeplerianOrbitalElements restoredNormalized = SavedKeplerianOrbitalElements.Capture(normalizedOrbit).Restore();

      CheckEquivalent("Normalized orbit round trip", restoredNormalized, normalizedOrbit);

      // 7. independent object ownership (5 tests)
      SavedKeplerianOrbitalElements firstCapture = SavedKeplerianOrbitalElements.Capture(original);
      SavedKeplerianOrbitalElements secondCapture = SavedKeplerianOrbitalElements.Capture(original);

      Report(!ReferenceEquals(firstCapture, secondCapture), "Separate captures produce distinct saved objects");

      firstCapture.semiMajorAxisAU = 10d;

      CheckExact("Changing saved data does not modify original runtime orbit", original.SemiMajorAxisAU, 1.2345678901234567d);
      CheckExact("Changing one capture does not modify another capture", secondCapture.semiMajorAxisAU, original.SemiMajorAxisAU);

      KeplerianOrbitalElements modifiedRestore = firstCapture.Restore();

      CheckExact("Restoration reflects current saved values", modifiedRestore.SemiMajorAxisAU, 10d);

      firstCapture.semiMajorAxisAU = 20d;

      CheckExact("Changing saved data does not modify restored runtime orbit", 
        modifiedRestore.SemiMajorAxisAU, 10d);

      // 8. missing orbital elements (7 tests)
      CheckRejected<ArgumentOutOfRangeException>("Completely empty orbit rejected", () => empty.Restore());

      void CheckMissing(string name, Action<SavedKeplerianOrbitalElements> removeField)
      {
        SavedKeplerianOrbitalElements candidate = CreateSavedOrbit();
        removeField(candidate);

        CheckRejected<ArgumentOutOfRangeException>(name, () => candidate.Restore());
      }

      CheckMissing("Missing semimajor axis rejected", orbit => orbit.semiMajorAxisAU = double.NaN);
      CheckMissing("Missing eccentricity rejected", orbit => orbit.eccentricity = double.NaN);
      CheckMissing("Missing inclination rejected", orbit => orbit.inclinationRadians = double.NaN);
      CheckMissing("Missing ascending node rejected", orbit => orbit.longitudeOfAscendingNodeRadians = double.NaN);
      CheckMissing("Missing argument of periapsis rejected", orbit => orbit.argumentOfPeriapsisRadians = double.NaN);
      CheckMissing("Missing mean anomaly rejected", orbit => orbit.meanAnomalyAtEpochRadians = double.NaN);

      // 9. invalid physical orbital parameters (10 tests)
      void CheckInvalid(string name, Action<SavedKeplerianOrbitalElements> modify)
      {
        SavedKeplerianOrbitalElements candidate = CreateSavedOrbit();
        modify(candidate);

        CheckRejected<ArgumentOutOfRangeException>(name, () => candidate.Restore());
      }

      CheckInvalid("Zero semimajor axis rejected", orbit => orbit.semiMajorAxisAU = 0d);
      CheckInvalid("Negative semimajor axis rejected", orbit => orbit.semiMajorAxisAU = -1d);
      CheckInvalid("Infinite semimajor axis rejected", orbit => orbit.semiMajorAxisAU = double.PositiveInfinity);
      CheckInvalid("Negative eccentricity rejected", orbit => orbit.eccentricity = -0.1d);
      CheckInvalid("Parabolic eccentricity rejected", orbit => orbit.eccentricity = 1d);
      CheckInvalid("Hyperbolic eccentricity rejected", orbit => orbit.eccentricity = 1.5d);
      CheckInvalid("Infinite eccentricity rejected", orbit => orbit.eccentricity = double.PositiveInfinity);
      CheckInvalid("Negative inclination rejected", orbit => orbit.inclinationRadians = -0.1d);
      CheckInvalid("Inclination above pi rejected", orbit => orbit.inclinationRadians = Math.PI + 0.1d);
      CheckInvalid("Infinite inclination rejected", orbit => orbit.inclinationRadians = double.PositiveInfinity);

      // 10. invalid canonical angles (12 tests)
      CheckInvalid("Negative ascending node rejected", orbit => orbit.longitudeOfAscendingNodeRadians = -0.1d);
      CheckInvalid("Ascending node equal to two pi rejected", orbit => orbit.longitudeOfAscendingNodeRadians = AstronomicalConstants.TwoPi);
      CheckInvalid("Ascending node above two pi rejected", orbit => orbit.longitudeOfAscendingNodeRadians = AstronomicalConstants.TwoPi + 0.1d);
      CheckInvalid("Infinite ascending node rejected", orbit => orbit.longitudeOfAscendingNodeRadians = double.PositiveInfinity);
      CheckInvalid("Negative argument of periapsis rejected", orbit => orbit.argumentOfPeriapsisRadians = -0.1d);
      CheckInvalid("Argument of periapsis equal to two pi rejected", orbit => orbit.argumentOfPeriapsisRadians = AstronomicalConstants.TwoPi);
      CheckInvalid("Argument of periapsis above two pi rejected", orbit => orbit.argumentOfPeriapsisRadians = AstronomicalConstants.TwoPi + 0.1d);
      CheckInvalid("Infinite argument of periapsis rejected", orbit => orbit.argumentOfPeriapsisRadians = double.NegativeInfinity);
      CheckInvalid("Negative mean anomaly rejected", orbit => orbit.meanAnomalyAtEpochRadians = -0.1d);
      CheckInvalid("Mean anomaly equal to two pi rejected", orbit => orbit.meanAnomalyAtEpochRadians = AstronomicalConstants.TwoPi);
      CheckInvalid("Mean anomaly above two pi rejected", orbit => orbit.meanAnomalyAtEpochRadians = AstronomicalConstants.TwoPi + 0.1d);
      CheckInvalid("Infinite mean anomaly rejected", orbit => orbit.meanAnomalyAtEpochRadians = double.PositiveInfinity);

      // 11. valid boundary values (6 tests)
      double maximumEccentricity = BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(1d) - 1);
      double maximumCanonicalAngle = BitConverter.Int64BitsToDouble(BitConverter.DoubleToInt64Bits(AstronomicalConstants.TwoPi) - 1);

      KeplerianOrbitalElements boundaryOrbit = new(1d, maximumEccentricity, Math.PI,
        maximumCanonicalAngle, maximumCanonicalAngle, 
        maximumCanonicalAngle);

      CheckEquivalent("Valid boundary orbit round trip", 
        SavedKeplerianOrbitalElements.Capture(boundaryOrbit).Restore(), boundaryOrbit);

      // 12. deterministic repeated reconstruction (7 tests)
      SavedKeplerianOrbitalElements deterministicSaved = CreateSavedOrbit();
      KeplerianOrbitalElements firstRestore = deterministicSaved.Restore();
      KeplerianOrbitalElements secondRestore = deterministicSaved.Restore();

      CheckEquivalent("Repeated restoration", secondRestore, firstRestore);
      
      Report(!ReferenceEquals(firstRestore, secondRestore), "Repeated restoration creates independent runtime objects");

      // 13. invalid capture (1 test)
      CheckRejected<ArgumentNullException>("Null runtime orbit capture rejected", () => SavedKeplerianOrbitalElements.Capture(null));

      string summary =
        "ORBITAL ELEMENT PERSISTENCE VALIDATION\n" +
        $"Tests: {passed + failed}\n" +
        $"Passed: {passed}\n" +
        $"Failed: {failed}";

      if (failed == 0)
        AstraLog.Message(summary);
      else
        AstraLog.Error(summary);
    }
  }
}