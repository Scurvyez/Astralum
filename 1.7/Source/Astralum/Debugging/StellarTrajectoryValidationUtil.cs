using System;
using System.Collections.Generic;
using System.Diagnostics;
using Astralum.Astronomy.Physics;
using Astralum.Astronomy.Physics.Observation;
using Astralum.Astronomy.Physics.Systems;
using Astralum.Astronomy.StellarTrajectories;

namespace Astralum.Debugging
{
  public static class StellarTrajectoryValidationUtil
  {
    private const double DirectionTolerance = 1e-12;
    private const double UnitDirectionTolerance = 1e-10;
    private const double RelativeDistanceTolerance = 1e-12;
    private const double ClosureTolerance = 1e-9;

    private sealed class ValidationRun
    {
      public int Passed { get; private set; }
      public int Failed { get; private set; }

      public bool Success => Failed == 0;

      public void Test(string name, Action test)
      {
        try
        {
          test();

          Passed++;

          AstraLog.Message($"[PASS] {name}");
        }
        catch (Exception exception)
        {
          Failed++;

          AstraLog.Error($"[FAIL] {name}\n{exception}");
        }
      }

      public void PrintSummary(string name)
      {
        string message = $"{name} complete. Passed: {Passed} | Failed: {Failed}";

        if (Success)
          AstraLog.Message(message);
        else
          AstraLog.Error(message);
      }
    }

    private static void Require(bool condition, string message)
    {
      if (!condition)
        throw new InvalidOperationException(message);
    }

    private static void RequireThrows<TException>(Action action) where TException : Exception
    {
      try
      {
        action();
      }
      catch (TException)
      {
        return;
      }

      throw new InvalidOperationException($"Expected exception: {typeof(TException).Name}.");
    }

    public static bool ValidateDataStructures()
    {
      ValidationRun run = new ValidationRun();

      RunDataStructureTests(run);

      run.PrintSummary("Stellar trajectory data validation");

      return run.Success;
    }

    public static bool ValidateSystem(PhysicalStellarSystem system)
    {
      if (system == null)
        throw new ArgumentNullException(nameof(system));

      ValidationRun run = new ValidationRun();

      RunPhysicalSystemTests(run, system);

      run.PrintSummary($"Stellar trajectory validation: {system.SystemId}");

      return run.Success;
    }

    public static bool ValidateAll(IEnumerable<PhysicalStellarSystem> systems)
    {
      if (systems == null)
        throw new ArgumentNullException(nameof(systems));

      List<PhysicalStellarSystem> fixtures = new List<PhysicalStellarSystem>(systems);

      if (fixtures.Count == 0)
        throw new ArgumentException("At least one physical system is required.", nameof(systems));

      foreach (PhysicalStellarSystem system in fixtures)
      {
        if (system == null)
          throw new ArgumentException("Physical system fixtures must not be null.", nameof(systems));
      }

      ValidationRun run = new ValidationRun();

      RunDataStructureTests(run);

      foreach (PhysicalStellarSystem system in fixtures)
        RunPhysicalSystemTests(run, system);

      run.PrintSummary("Complete stellar trajectory validation");

      return run.Success;
    }

    private static StellarTrajectorySample MakeSample(double time, double distance = 1d)
    {
      return new StellarTrajectorySample(time, new AstronomicalVector3(1d, 0d, 0d), distance);
    }

    private static StellarTrajectory MakeTrajectory(string starId, params double[] times)
    {
      StellarTrajectorySample[] samples = new StellarTrajectorySample[times.Length];

      for (int i = 0; i < times.Length; i++)
        samples[i] = MakeSample(times[i]);

      return new StellarTrajectory(starId, samples);
    }

    private static void RunSampleTests(ValidationRun run)
    {
      run.Test("Sample: valid construction", () =>
      {
        StellarTrajectorySample sample = MakeSample(2d, 5d);

        Require(
          sample.ElapsedPhysicalYears == 2d,
          "Incorrect sample time.");

        Require(
          sample.DistanceAU == 5d,
          "Incorrect sample distance.");

        Require(
          sample.InertialDirection.Magnitude == 1d,
          "Incorrect sample direction.");
      });

      run.Test("Sample: negative physical time", () =>
      {
        StellarTrajectorySample sample = MakeSample(-2d);

        Require(
          sample.ElapsedPhysicalYears == -2d,
          "Negative physical time was not preserved.");
      });

      run.Test("Sample: non-finite time rejected", () =>
      {
        RequireThrows<ArgumentException>(() => MakeSample(double.NaN));

        RequireThrows<ArgumentException>(() => MakeSample(double.PositiveInfinity));

        RequireThrows<ArgumentException>(() => MakeSample(double.NegativeInfinity));
      });

      run.Test("Sample: invalid distance rejected", () =>
      {
        foreach (double distance in new[]
                 {
                   0d,
                   -1d,
                   double.NaN,
                   double.PositiveInfinity
                 })
        {
          RequireThrows<ArgumentException>(() => MakeSample(0d, distance));
        }
      });

      run.Test("Sample: zero direction rejected", () =>
      {
        RequireThrows<ArgumentException>(() =>
          new StellarTrajectorySample(
            0d,
            new AstronomicalVector3(0d, 0d, 0d),
            1d));
      });

      run.Test("Sample: non-unit direction rejected", () =>
      {
        RequireThrows<ArgumentException>(() =>
          new StellarTrajectorySample(
            0d,
            new AstronomicalVector3(2d, 0d, 0d),
            1d));
      });

      run.Test("Sample: non-finite direction rejected", () =>
      {
        RequireThrows<ArgumentException>(() =>
          new StellarTrajectorySample(
            0d,
            new AstronomicalVector3(double.NaN, 0d, 0d),
            1d));
      });
    }

    private static void RunTrajectoryTests(ValidationRun run)
    {
      run.Test("Trajectory: valid chronological samples", () =>
      {
        StellarTrajectory trajectory =
          MakeTrajectory("A", -1d, 0d, 1d);

        Require(trajectory.StarId == "A", "Incorrect ID.");
        Require(trajectory.SampleCount == 3, "Incorrect count.");

        Require(
          trajectory.StartPhysicalYears == -1d,
          "Incorrect starting time.");

        Require(
          trajectory.EndPhysicalYears == 1d,
          "Incorrect ending time.");

        Require(
          trajectory.DurationPhysicalYears == 2d,
          "Incorrect duration.");
      });

      run.Test("Trajectory: nonuniform sampling", () =>
      {
        StellarTrajectory trajectory =
          MakeTrajectory("A", -1d, -0.9d, 0d, 0.1d, 1d);

        Require(
          trajectory.SampleCount == 5,
          "Nonuniform samples were not preserved.");
      });

      run.Test("Trajectory: invalid identity rejected", () =>
      {
        foreach (string id in new[] { null, "", " " })
        {
          RequireThrows<ArgumentException>(() => MakeTrajectory(id, 0d, 1d));
        }
      });

      run.Test("Trajectory: null collection rejected", () =>
      {
        RequireThrows<ArgumentNullException>(() =>
          new StellarTrajectory("A", null));
      });

      run.Test("Trajectory: insufficient samples rejected", () =>
      {
        RequireThrows<ArgumentException>(() => MakeTrajectory("A"));

        RequireThrows<ArgumentException>(() => MakeTrajectory("A", 0d));
      });

      run.Test("Trajectory: duplicate times rejected",
        () => { RequireThrows<ArgumentException>(() => MakeTrajectory("A", 0d, 0d, 1d)); });

      run.Test("Trajectory: descending times rejected",
        () => { RequireThrows<ArgumentException>(() => MakeTrajectory("A", 0d, 2d, 1d)); });

      run.Test("Trajectory: default sample rejected", () =>
      {
        RequireThrows<ArgumentException>(() =>
          new StellarTrajectory(
            "A",
            new[]
            {
              default(StellarTrajectorySample),
              MakeSample(1d)
            }));
      });

      run.Test("Trajectory: overflowing duration rejected", () =>
      {
        RequireThrows<ArgumentException>(() =>
          MakeTrajectory(
            "A",
            -double.MaxValue,
            double.MaxValue));
      });

      run.Test("Trajectory: defensive collection copy", () =>
      {
        StellarTrajectorySample[] samples =
        {
          MakeSample(0d),
          MakeSample(1d)
        };

        StellarTrajectory trajectory =
          new StellarTrajectory("A", samples);

        samples[0] = MakeSample(-10d, 20d);

        Require(
          trajectory.FirstSample.ElapsedPhysicalYears == 0d,
          "Original collection modified trajectory time.");

        Require(
          trajectory.FirstSample.DistanceAU == 1d,
          "Original collection modified trajectory distance.");
      });

      run.Test("Trajectory: read-only collection", () =>
      {
        StellarTrajectory trajectory =
          MakeTrajectory("A", 0d, 1d);

        IList<StellarTrajectorySample> samples =
          trajectory.Samples as IList<StellarTrajectorySample>;

        if (samples != null)
        {
          RequireThrows<NotSupportedException>(() =>
            samples[0] = MakeSample(-1d));
        }
      });

      run.Test("Trajectory: inclusive temporal coverage", () =>
      {
        StellarTrajectory trajectory =
          MakeTrajectory("A", -1d, 0d, 1d);

        Require(
          trajectory.ContainsPhysicalTime(-1d),
          "Start boundary excluded.");

        Require(
          trajectory.ContainsPhysicalTime(0d),
          "Interior time excluded.");

        Require(
          trajectory.ContainsPhysicalTime(1d),
          "End boundary excluded.");

        Require(
          !trajectory.ContainsPhysicalTime(-1.01d),
          "Time before window accepted.");

        Require(
          !trajectory.ContainsPhysicalTime(1.01d),
          "Time after window accepted.");

        Require(
          !trajectory.ContainsPhysicalTime(double.NaN),
          "Non-finite time accepted.");
      });

      run.Test("Trajectory: open endpoints preserved", () =>
      {
        StellarTrajectory trajectory =
          new StellarTrajectory(
            "A",
            new[]
            {
              MakeSample(0d),

              new StellarTrajectorySample(
                1d,
                new AstronomicalVector3(0d, 1d, 0d),
                1d)
            });

        Require(
          trajectory.SampleCount == 2,
          "Unexpected additional samples.");

        Require(
          AstronomicalVector3.Distance(
            trajectory.FirstSample.InertialDirection,
            trajectory.LastSample.InertialDirection) > 1d,
          "Open endpoints were modified.");
      });

      run.Test("Trajectory: coincident endpoints accepted", () =>
      {
        StellarTrajectory trajectory =
          MakeTrajectory("A", 0d, 1d);

        Require(
          trajectory.SampleCount == 2,
          "Coincident endpoints were removed.");
      });
    }

    private static void RunTrajectorySetTests(ValidationRun run)
    {
      run.Test("Trajectory set: supported stellar counts", () =>
      {
        for (int count = 1; count <= 3; count++)
        {
          StellarTrajectory[] trajectories =
            new StellarTrajectory[count];

          for (int i = 0; i < count; i++)
          {
            trajectories[i] =
              MakeTrajectory($"Star-{i}", -1d, 0d, 1d);
          }

          StellarTrajectorySet set =
            new StellarTrajectorySet(trajectories);

          Require(set.StarCount == count, "Incorrect star count.");

          Require(
            set.SamplesPerStar == 3,
            "Incorrect samples per star.");

          Require(
            set.TotalSampleCount == count * 3,
            "Incorrect total sample count.");
        }
      });

      run.Test("Trajectory set: invalid stellar counts", () =>
      {
        RequireThrows<ArgumentException>(() =>
          new StellarTrajectorySet(
            Array.Empty<StellarTrajectory>()));

        RequireThrows<ArgumentException>(() =>
          new StellarTrajectorySet(new[]
          {
            MakeTrajectory("A", 0d, 1d),
            MakeTrajectory("B", 0d, 1d),
            MakeTrajectory("C", 0d, 1d),
            MakeTrajectory("D", 0d, 1d)
          }));
      });

      run.Test("Trajectory set: null collection rejected", () =>
      {
        RequireThrows<ArgumentNullException>(() =>
          new StellarTrajectorySet(null));
      });

      run.Test("Trajectory set: null entry rejected", () =>
      {
        RequireThrows<ArgumentException>(() =>
          new StellarTrajectorySet(new[]
          {
            MakeTrajectory("A", 0d, 1d),
            null
          }));
      });

      run.Test("Trajectory set: duplicate IDs rejected", () =>
      {
        RequireThrows<ArgumentException>(() =>
          new StellarTrajectorySet(new[]
          {
            MakeTrajectory("A", 0d, 1d),
            MakeTrajectory("A", 0d, 1d)
          }));
      });

      run.Test("Trajectory set: ordinal ID comparison", () =>
      {
        StellarTrajectorySet set =
          new StellarTrajectorySet(new[]
          {
            MakeTrajectory("A", 0d, 1d),
            MakeTrajectory("a", 0d, 1d)
          });

        Require(
          set.StarCount == 2,
          "Case-sensitive IDs were merged.");
      });

      run.Test("Trajectory set: mismatched sample counts", () =>
      {
        RequireThrows<ArgumentException>(() =>
          new StellarTrajectorySet(new[]
          {
            MakeTrajectory("A", 0d, 1d),
            MakeTrajectory("B", 0d, 0.5d, 1d)
          }));
      });

      run.Test("Trajectory set: mismatched starting times", () =>
      {
        RequireThrows<ArgumentException>(() =>
          new StellarTrajectorySet(new[]
          {
            MakeTrajectory("A", 0d, 1d),
            MakeTrajectory("B", -1d, 1d)
          }));
      });

      run.Test("Trajectory set: mismatched ending times", () =>
      {
        RequireThrows<ArgumentException>(() =>
          new StellarTrajectorySet(new[]
          {
            MakeTrajectory("A", 0d, 1d),
            MakeTrajectory("B", 0d, 2d)
          }));
      });

      run.Test("Trajectory set: mismatched intermediate times", () =>
      {
        RequireThrows<ArgumentException>(() =>
          new StellarTrajectorySet(new[]
          {
            MakeTrajectory("A", 0d, 0.5d, 1d),
            MakeTrajectory("B", 0d, 0.6d, 1d)
          }));
      });

      run.Test("Trajectory set: exact timestamp comparison", () =>
      {
        RequireThrows<ArgumentException>(() =>
          new StellarTrajectorySet(new[]
          {
            MakeTrajectory("A", 0d, 0.5d, 1d),
            MakeTrajectory(
              "B",
              0d,
              Math.BitIncrement(0.5d),
              1d)
          }));
      });

      run.Test("Trajectory set: synchronized nonuniform times", () =>
      {
        StellarTrajectorySet set =
          new StellarTrajectorySet(new[]
          {
            MakeTrajectory("A", -1d, -0.8d, 0d, 1d),
            MakeTrajectory("B", -1d, -0.8d, 0d, 1d)
          });

        Require(
          set.GetSamplePhysicalYears(1) == -0.8d,
          "Incorrect shared sample time.");
      });

      run.Test("Trajectory set: stellar lookup", () =>
      {
        StellarTrajectory a =
          MakeTrajectory("A", 0d, 1d);

        StellarTrajectorySet set =
          new StellarTrajectorySet(new[] { a });

        Require(set.ContainsStar("A"), "Known star missing.");
        Require(!set.ContainsStar("B"), "Unknown star accepted.");

        Require(
          ReferenceEquals(set.GetTrajectory("A"), a),
          "Incorrect trajectory returned.");

        Require(
          set.TryGetTrajectory("A", out StellarTrajectory result) &&
          ReferenceEquals(result, a),
          "TryGetTrajectory returned an incorrect result.");

        Require(
          !set.TryGetTrajectory("B", out _),
          "Unknown trajectory lookup succeeded.");

        RequireThrows<KeyNotFoundException>(() => set.GetTrajectory("B"));
      });

      run.Test("Trajectory set: invalid sample index", () =>
      {
        StellarTrajectorySet set =
          new StellarTrajectorySet(new[]
          {
            MakeTrajectory("A", 0d, 1d)
          });

        RequireThrows<ArgumentOutOfRangeException>(() => set.GetSamplePhysicalYears(-1));

        RequireThrows<ArgumentOutOfRangeException>(() => set.GetSamplePhysicalYears(2));
      });

      run.Test("Trajectory set: defensive collection copy", () =>
      {
        StellarTrajectory[] trajectories =
        {
          MakeTrajectory("A", 0d, 1d)
        };

        StellarTrajectorySet set =
          new StellarTrajectorySet(trajectories);

        trajectories[0] = MakeTrajectory("B", 0d, 1d);

        Require(
          set.ContainsStar("A") &&
          !set.ContainsStar("B") &&
          set.Trajectories[0].StarId == "A",
          "Original collection modified the trajectory set.");
      });

      run.Test("Trajectory set: supplied order preserved", () =>
      {
        StellarTrajectorySet set =
          new StellarTrajectorySet(new[]
          {
            MakeTrajectory("C", 0d, 1d),
            MakeTrajectory("A", 0d, 1d),
            MakeTrajectory("B", 0d, 1d)
          });

        Require(
          set.Trajectories[0].StarId == "C" &&
          set.Trajectories[1].StarId == "A" &&
          set.Trajectories[2].StarId == "B",
          "Stellar ordering was modified.");
      });
    }

    private static void RunWindowTests(ValidationRun run)
    {
      run.Test("Window: one planetary period", () =>
      {
        StellarTrajectoryWindow window =
          StellarTrajectoryWindow.ForPlanetaryPeriod(
            2.5d,
            1.25d);

        Require(window.StartPhysicalYears == 1.875d, "Start.");
        Require(window.CenterPhysicalYears == 2.5d, "Center.");
        Require(window.EndPhysicalYears == 3.125d, "End.");
        Require(window.DurationPhysicalYears == 1.25d, "Duration.");
      });

      run.Test("Window: astronomical epoch", () =>
      {
        StellarTrajectoryWindow window =
          new StellarTrajectoryWindow(0d, 2d);

        Require(
          window.StartPhysicalYears == -1d &&
          window.EndPhysicalYears == 1d,
          "Epoch-centered window is incorrect.");
      });

      run.Test("Window: negative center", () =>
      {
        StellarTrajectoryWindow window =
          new StellarTrajectoryWindow(-5d, 2d);

        Require(
          window.StartPhysicalYears == -6d &&
          window.CenterPhysicalYears == -5d &&
          window.EndPhysicalYears == -4d,
          "Negative window center is incorrect.");
      });

      run.Test("Window: invalid duration rejected", () =>
      {
        foreach (double duration in new[]
                 {
                   0d,
                   -1d,
                   double.NaN,
                   double.PositiveInfinity
                 })
        {
          RequireThrows<ArgumentException>(() =>
            new StellarTrajectoryWindow(0d, duration));
        }
      });

      run.Test("Window: invalid center rejected", () =>
      {
        RequireThrows<ArgumentException>(() =>
          new StellarTrajectoryWindow(double.NaN, 1d));

        RequireThrows<ArgumentException>(() =>
          new StellarTrajectoryWindow(
            double.PositiveInfinity,
            1d));
      });

      run.Test("Window: unrepresentable boundaries", () =>
      {
        RequireThrows<ArgumentException>(() =>
          new StellarTrajectoryWindow(1e20, 1d));
      });

      run.Test("Window: overflowing boundary rejected", () =>
      {
        RequireThrows<ArgumentException>(() =>
          new StellarTrajectoryWindow(
            double.MaxValue,
            double.MaxValue));
      });

      run.Test("Window: exact temporal anchors", () =>
      {
        StellarTrajectoryWindow window =
          new StellarTrajectoryWindow(1.23456789d, 0.987654321d);

        foreach (int count in new[] { 3, 129, 257, 1025 })
        {
          Require(
            window.GetUniformSamplePhysicalYears(0, count) ==
            window.StartPhysicalYears,
            "Start sample differs from start boundary.");

          Require(
            window.GetUniformSamplePhysicalYears(
              (count - 1) / 2,
              count) == window.CenterPhysicalYears,
            "Center sample differs from observation time.");

          Require(
            window.GetUniformSamplePhysicalYears(
              count - 1,
              count) == window.EndPhysicalYears,
            "End sample differs from end boundary.");
        }
      });

      run.Test("Window: strictly increasing timeline", () =>
      {
        StellarTrajectoryWindow window =
          new StellarTrajectoryWindow(-0.123456789d, 2.3456789d);

        double previous = double.NegativeInfinity;

        for (int i = 0; i < 1025; i++)
        {
          double time =
            window.GetUniformSamplePhysicalYears(i, 1025);

          Require(
            time > previous,
            $"Non-increasing time at sample {i}.");

          Require(
            window.ContainsPhysicalTime(time),
            $"Sample {i} lies outside its window.");

          previous = time;
        }
      });

      run.Test("Window: invalid sample configuration", () =>
      {
        StellarTrajectoryWindow window =
          new StellarTrajectoryWindow(0d, 1d);

        RequireThrows<ArgumentOutOfRangeException>(() =>
          window.GetUniformSamplePhysicalYears(0, 2));

        RequireThrows<ArgumentOutOfRangeException>(() =>
          window.GetUniformSamplePhysicalYears(0, 4));

        RequireThrows<ArgumentOutOfRangeException>(() =>
          window.GetUniformSamplePhysicalYears(-1, 3));

        RequireThrows<ArgumentOutOfRangeException>(() =>
          window.GetUniformSamplePhysicalYears(3, 3));
      });

      run.Test("Window: inclusive temporal coverage", () =>
      {
        StellarTrajectoryWindow window =
          new StellarTrajectoryWindow(0d, 2d);

        Require(window.ContainsPhysicalTime(-1d), "Start excluded.");
        Require(window.ContainsPhysicalTime(0d), "Center excluded.");
        Require(window.ContainsPhysicalTime(1d), "End excluded.");

        Require(
          !window.ContainsPhysicalTime(-1.1d) &&
          !window.ContainsPhysicalTime(1.1d) &&
          !window.ContainsPhysicalTime(double.NaN),
          "Invalid time accepted.");
      });
    }

    private static void RunSamplingOptionsTests(ValidationRun run)
    {
      run.Test("Sampling options: default configuration", () =>
      {
        StellarTrajectorySamplingOptions options =
          StellarTrajectorySamplingOptions.Default;

        Require(options.InitialSampleCount == 1025, "Sample count.");
        Require(options.InitialIntervalCount == 1024, "Intervals.");
        Require(options.InitialCenterSampleIndex == 512, "Center.");
        Require(options.MaxSolverEvaluations == 8193, "Budget.");
        Require(options.RemainingRefinementBudget == 7168, "Remaining.");
      });

      run.Test("Sampling options: minimum configuration", () =>
      {
        StellarTrajectorySamplingOptions options =
          new StellarTrajectorySamplingOptions(3, 3);

        Require(options.InitialIntervalCount == 2, "Intervals.");
        Require(options.InitialCenterSampleIndex == 1, "Center.");
        Require(options.RemainingRefinementBudget == 0, "Budget.");
      });

      run.Test("Sampling options: arbitrary odd resolution", () =>
      {
        StellarTrajectorySamplingOptions options =
          new StellarTrajectorySamplingOptions(15, 20);

        Require(options.InitialSampleCount == 15, "Sample count.");
        Require(options.InitialCenterSampleIndex == 7, "Center.");
        Require(options.RemainingRefinementBudget == 5, "Budget.");
      });

      run.Test("Sampling options: invalid resolution rejected", () =>
      {
        foreach (int count in new[] { -1, 0, 1, 2, 4, 1024 })
        {
          RequireThrows<ArgumentOutOfRangeException>(() =>
            new StellarTrajectorySamplingOptions(count));
        }
      });

      run.Test("Sampling options: insufficient budget rejected", () =>
      {
        RequireThrows<ArgumentOutOfRangeException>(() =>
          new StellarTrajectorySamplingOptions(257, 256));
      });

      run.Test("Sampling options: absolute budget enforced", () =>
      {
        int maximum =
          StellarTrajectorySamplingOptions.AbsoluteMaxSolverEvaluations;

        RequireThrows<ArgumentOutOfRangeException>(() =>
          new StellarTrajectorySamplingOptions(3, maximum + 1));

        RequireThrows<ArgumentOutOfRangeException>(() =>
          new StellarTrajectorySamplingOptions(
            maximum + 2,
            maximum + 2));
      });

      run.Test("Sampling options: maximum configuration accepted", () =>
      {
        int maximum =
          StellarTrajectorySamplingOptions.AbsoluteMaxSolverEvaluations;

        StellarTrajectorySamplingOptions options =
          new StellarTrajectorySamplingOptions(maximum, maximum);

        Require(
          options.InitialSampleCount == maximum &&
          options.RemainingRefinementBudget == 0,
          "Maximum configuration was not preserved.");
      });
    }

    private static void RunDataStructureTests(ValidationRun run)
    {
      AstraLog.Message(
        "Beginning stellar trajectory data validation.");

      RunSampleTests(run);
      RunTrajectoryTests(run);
      RunTrajectorySetTests(run);
      RunWindowTests(run);
      RunSamplingOptionsTests(run);
    }

    private static double DirectionError(
      AstronomicalVector3 a,
      AstronomicalVector3 b)
    {
      return AstronomicalVector3.Distance(a, b);
    }

    private static double RelativeDistanceError(
      double actual,
      double expected)
    {
      return Math.Abs(actual - expected) / expected;
    }

    private static double AngularSeparationRadians(
      AstronomicalVector3 a,
      AstronomicalVector3 b)
    {
      double crossMagnitude =
        AstronomicalVector3.Cross(a, b).Magnitude;

      double dot = AstronomicalVector3.Dot(a, b);

      return Math.Atan2(crossMagnitude, dot);
    }

    private static double RadiansToDegrees(double radians)
    {
      return radians * (180d / Math.PI);
    }

    private static void RequireSameSample(
      StellarTrajectorySample actual,
      StellarTrajectorySample expected)
    {
      Require(
        actual.ElapsedPhysicalYears ==
        expected.ElapsedPhysicalYears,
        "Sample times differ.");

      Require(
        actual.InertialDirection.X ==
        expected.InertialDirection.X &&
        actual.InertialDirection.Y ==
        expected.InertialDirection.Y &&
        actual.InertialDirection.Z ==
        expected.InertialDirection.Z,
        "Sample directions differ.");

      Require(
        actual.DistanceAU == expected.DistanceAU,
        "Sample distances differ.");
    }

    private static void RequireSameTrajectorySet(
      StellarTrajectorySet actual,
      StellarTrajectorySet expected)
    {
      Require(
        actual.StarCount == expected.StarCount,
        "Stellar counts differ.");

      Require(
        actual.SamplesPerStar == expected.SamplesPerStar,
        "Sample counts differ.");

      for (int starIndex = 0;
           starIndex < actual.StarCount;
           starIndex++)
      {
        StellarTrajectory a =
          actual.Trajectories[starIndex];

        StellarTrajectory b =
          expected.Trajectories[starIndex];

        Require(
          a.StarId == b.StarId,
          "Stellar identities or ordering differ.");

        for (int sampleIndex = 0;
             sampleIndex < a.SampleCount;
             sampleIndex++)
        {
          RequireSameSample(
            a.Samples[sampleIndex],
            b.Samples[sampleIndex]);
        }
      }
    }

    private static void ValidatePhysicalSamples(
      PhysicalStellarSystem system,
      StellarTrajectorySet set)
    {
      double maxUnitError = 0d;
      double maxDirectionError = 0d;
      double maxDistanceError = 0d;
      double maxAngularError = 0d;

      for (int sampleIndex = 0;
           sampleIndex < set.SamplesPerStar;
           sampleIndex++)
      {
        double sampleTime =
          set.GetSamplePhysicalYears(sampleIndex);

        PhysicalStellarSystemState physicalState =
          PhysicalStellarSystemSolver.SolveAtPhysicalTime(
            system,
            sampleTime);

        foreach (StellarTrajectory trajectory in set.Trajectories)
        {
          StellarTrajectorySample sample =
            trajectory.Samples[sampleIndex];

          CartesianState relativeState =
            physicalState.GetPlanetRelativeStarState(
              trajectory.StarId);

          double expectedDistance =
            relativeState.PositionAU.Magnitude;

          AstronomicalVector3 expectedDirection =
            relativeState.PositionAU / expectedDistance;

          Require(
            sample.ElapsedPhysicalYears == sampleTime,
            "Sample timestamp is not synchronized.");

          Require(
            sample.InertialDirection.IsFinite,
            "Sample direction is not finite.");

          Require(
            double.IsFinite(sample.DistanceAU) &&
            sample.DistanceAU > 0d,
            "Sample distance is invalid.");

          double unitError =
            Math.Abs(sample.InertialDirection.Magnitude - 1d);

          double directionError =
            DirectionError(
              sample.InertialDirection,
              expectedDirection);

          double distanceError =
            RelativeDistanceError(
              sample.DistanceAU,
              expectedDistance);

          double angularError =
            AngularSeparationRadians(
              sample.InertialDirection,
              expectedDirection);

          maxUnitError = Math.Max(maxUnitError, unitError);

          maxDirectionError =
            Math.Max(maxDirectionError, directionError);

          maxDistanceError =
            Math.Max(maxDistanceError, distanceError);

          maxAngularError =
            Math.Max(maxAngularError, angularError);

          Require(
            unitError <= UnitDirectionTolerance,
            $"Non-unit direction for '{trajectory.StarId}'.");

          Require(
            directionError <= DirectionTolerance,
            $"Incorrect direction for '{trajectory.StarId}' " +
            $"at sample {sampleIndex}.");

          Require(
            distanceError <= RelativeDistanceTolerance,
            $"Incorrect distance for '{trajectory.StarId}' " +
            $"at sample {sampleIndex}.");
        }
      }

      AstraLog.Message(
        "Physical sample diagnostics:\n" +
        $"  Stellar samples: {set.TotalSampleCount}\n" +
        $"  Maximum unit-direction error: {maxUnitError:E6}\n" +
        $"  Maximum direction error: {maxDirectionError:E6}\n" +
        $"  Maximum relative distance error: {maxDistanceError:E6}\n" +
        $"  Maximum angular error: {maxAngularError:E6} rad");
    }

    private static void PrintTrajectoryDiagnostics(
      StellarTrajectorySet set)
    {
      foreach (StellarTrajectory trajectory in set.Trajectories)
      {
        double minimumDistance = double.PositiveInfinity;
        double maximumDistance = 0d;

        double totalAngularLength = 0d;
        double maximumAngularStep = 0d;

        for (int i = 0; i < trajectory.SampleCount; i++)
        {
          StellarTrajectorySample sample =
            trajectory.Samples[i];

          minimumDistance =
            Math.Min(minimumDistance, sample.DistanceAU);

          maximumDistance =
            Math.Max(maximumDistance, sample.DistanceAU);

          if (i == 0)
            continue;

          double angularStep =
            AngularSeparationRadians(
              trajectory.Samples[i - 1].InertialDirection,
              sample.InertialDirection);

          totalAngularLength += angularStep;

          maximumAngularStep =
            Math.Max(maximumAngularStep, angularStep);
        }

        double endpointSeparation =
          AngularSeparationRadians(
            trajectory.FirstSample.InertialDirection,
            trajectory.LastSample.InertialDirection);

        AstraLog.Message(
          $"Trajectory diagnostics: {trajectory.StarId}\n" +
          $"  Samples: {trajectory.SampleCount}\n" +
          $"  Segments: {trajectory.SampleCount - 1}\n" +
          $"  Minimum distance: {minimumDistance:G10} AU\n" +
          $"  Maximum distance: {maximumDistance:G10} AU\n" +
          $"  Angular path length: " +
          $"{RadiansToDegrees(totalAngularLength):F8} deg\n" +
          $"  Maximum angular step: " +
          $"{RadiansToDegrees(maximumAngularStep):F8} deg\n" +
          $"  Endpoint separation: " +
          $"{RadiansToDegrees(endpointSeparation):F8} deg");
      }
    }

    private static void RunPhysicalSystemTests(
      ValidationRun run,
      PhysicalStellarSystem system)
    {
      string prefix = $"System '{system.SystemId}'";

      double period = system.PlanetaryPeriodYears;
      double center = period * 0.37d;

      StellarTrajectorySamplingOptions options =
        new StellarTrajectorySamplingOptions(257, 8193);

      StellarTrajectoryWindow window =
        StellarTrajectoryWindow.ForPlanetaryPeriod(
          center,
          period);

      AstraLog.Message(
        $"Beginning trajectory validation: {system.SystemId}\n" +
        $"  Stars: {system.StarCount}\n" +
        $"  Binaries: {system.BinaryCount}\n" +
        $"  Planetary period: {period:G10} yr\n" +
        $"  Configuration: {system.Configuration}");

      run.Test($"{prefix}: default sampling", () =>
      {
        Stopwatch stopwatch = Stopwatch.StartNew();

        StellarTrajectorySet set =
          StellarTrajectorySampler.Sample(system, center);

        stopwatch.Stop();

        Require(
          set.StarCount == system.StarCount,
          "Incorrect stellar count.");

        Require(
          set.SamplesPerStar == 1025,
          "Incorrect default sample count.");

        Require(
          set.TotalSampleCount == system.StarCount * 1025,
          "Incorrect total sample count.");

        AstraLog.Message(
          $"Default sampling completed in " +
          $"{stopwatch.Elapsed.TotalMilliseconds:F3} ms.");
      });

      run.Test($"{prefix}: exact temporal anchors", () =>
      {
        StellarTrajectorySet set =
          StellarTrajectorySampler.Sample(
            system,
            window,
            options);

        Require(
          set.StartPhysicalYears == window.StartPhysicalYears,
          "Incorrect starting time.");

        Require(
          set.EndPhysicalYears == window.EndPhysicalYears,
          "Incorrect ending time.");

        Require(
          set.GetSamplePhysicalYears(
            options.InitialCenterSampleIndex) == center,
          "Incorrect central observation time.");
      });

      run.Test($"{prefix}: stellar identity and ordering", () =>
      {
        StellarTrajectorySet set =
          StellarTrajectorySampler.Sample(
            system,
            window,
            options);

        for (int i = 0; i < system.StarCount; i++)
        {
          Require(
            set.Trajectories[i].StarId ==
            system.Stars[i].StarId,
            $"Incorrect stellar identity at index {i}.");
        }
      });

      run.Test($"{prefix}: all physical samples", () =>
      {
        StellarTrajectorySet set =
          StellarTrajectorySampler.Sample(
            system,
            window,
            options);

        ValidatePhysicalSamples(system, set);
      });

      run.Test($"{prefix}: central instantaneous agreement", () =>
      {
        StellarTrajectorySet set =
          StellarTrajectorySampler.Sample(
            system,
            window,
            options);

        PhysicalStellarSystemState state =
          PhysicalStellarSystemSolver.SolveAtPhysicalTime(
            system,
            center);

        foreach (StellarTrajectory trajectory in set.Trajectories)
        {
          StellarTrajectorySample sample =
            trajectory.Samples[options.InitialCenterSampleIndex];

          CartesianState relativeState =
            state.GetPlanetRelativeStarState(trajectory.StarId);

          Require(
            sample.ElapsedPhysicalYears == center,
            "Central timestamp differs.");

          Require(
            DirectionError(
              sample.InertialDirection,
              relativeState.PositionAU / relativeState.DistanceAU)
            <= DirectionTolerance,
            "Central direction differs.");

          Require(
            RelativeDistanceError(
              sample.DistanceAU,
              relativeState.DistanceAU)
            <= RelativeDistanceTolerance,
            "Central distance differs.");
        }
      });

      run.Test($"{prefix}: deterministic repeated sampling", () =>
      {
        StellarTrajectorySet first =
          StellarTrajectorySampler.Sample(
            system,
            window,
            options);

        StellarTrajectorySet second =
          StellarTrajectorySampler.Sample(
            system,
            window,
            options);

        RequireSameTrajectorySet(first, second);
      });

      run.Test($"{prefix}: out-of-order sampling", () =>
      {
        StellarTrajectorySet first =
          StellarTrajectorySampler.Sample(
            system,
            center,
            options);

        StellarTrajectorySampler.Sample(
          system,
          center + period * 100d,
          options);

        StellarTrajectorySampler.Sample(
          system,
          center - period * 100d,
          options);

        StellarTrajectorySet repeated =
          StellarTrajectorySampler.Sample(
            system,
            center,
            options);

        RequireSameTrajectorySet(first, repeated);
      });

      run.Test($"{prefix}: equivalent sampling overloads", () =>
      {
        StellarTrajectorySet implicitWindow =
          StellarTrajectorySampler.Sample(
            system,
            center,
            options);

        StellarTrajectorySet explicitWindow =
          StellarTrajectorySampler.Sample(
            system,
            window,
            options);

        RequireSameTrajectorySet(
          implicitWindow,
          explicitWindow);
      });

      run.Test($"{prefix}: epoch-centered sampling", () =>
      {
        StellarTrajectorySet set =
          StellarTrajectorySampler.Sample(
            system,
            0d,
            options);

        Require(
          set.StartPhysicalYears < 0d &&
          set.EndPhysicalYears > 0d,
          "Epoch-centered sampling does not span the epoch.");

        Require(
          set.GetSamplePhysicalYears(
            options.InitialCenterSampleIndex) == 0d,
          "Epoch sample is incorrect.");

        ValidatePhysicalSamples(system, set);
      });

      run.Test($"{prefix}: negative observation time", () =>
      {
        double negativeCenter = -period * 2d;

        StellarTrajectorySet set =
          StellarTrajectorySampler.Sample(
            system,
            negativeCenter,
            options);

        Require(
          set.EndPhysicalYears < 0d,
          "Negative observation window was not preserved.");

        Require(
          set.GetSamplePhysicalYears(
            options.InitialCenterSampleIndex) == negativeCenter,
          "Negative central observation time differs.");

        ValidatePhysicalSamples(system, set);
      });

      run.Test($"{prefix}: custom sampling window", () =>
      {
        StellarTrajectoryWindow customWindow =
          new StellarTrajectoryWindow(
            center,
            period * 0.25d);

        StellarTrajectorySet set =
          StellarTrajectorySampler.Sample(
            system,
            customWindow,
            options);

        Require(
          set.StartPhysicalYears == customWindow.StartPhysicalYears &&
          set.EndPhysicalYears == customWindow.EndPhysicalYears,
          "Custom sampling window was not preserved.");

        ValidatePhysicalSamples(system, set);
      });

      run.Test($"{prefix}: minimum sampling resolution", () =>
      {
        StellarTrajectorySamplingOptions minimumOptions =
          new StellarTrajectorySamplingOptions(3, 3);

        StellarTrajectorySet set =
          StellarTrajectorySampler.Sample(
            system,
            window,
            minimumOptions);

        Require(
          set.SamplesPerStar == 3,
          "Minimum sampling resolution was not preserved.");

        Require(
          set.GetSamplePhysicalYears(1) == center,
          "Minimum-resolution central sample differs.");
      });

      run.Test($"{prefix}: unrepresentable timeline rejected", () =>
      {
        StellarTrajectoryWindow narrowWindow =
          new StellarTrajectoryWindow(1e16, 4d);

        RequireThrows<InvalidOperationException>(() =>
          StellarTrajectorySampler.Sample(
            system,
            narrowWindow,
            options));
      });

      run.Test($"{prefix}: physical endpoints preserved", () =>
      {
        StellarTrajectorySet set =
          StellarTrajectorySampler.Sample(
            system,
            window,
            options);

        PhysicalStellarSystemState startState =
          PhysicalStellarSystemSolver.SolveAtPhysicalTime(
            system,
            window.StartPhysicalYears);

        PhysicalStellarSystemState endState =
          PhysicalStellarSystemSolver.SolveAtPhysicalTime(
            system,
            window.EndPhysicalYears);

        foreach (StellarTrajectory trajectory in set.Trajectories)
        {
          StellarTrajectorySample expectedStart =
            StellarTrajectorySample.FromRelativeState(
              window.StartPhysicalYears,
              startState.GetPlanetRelativeStarState(
                trajectory.StarId));

          StellarTrajectorySample expectedEnd =
            StellarTrajectorySample.FromRelativeState(
              window.EndPhysicalYears,
              endState.GetPlanetRelativeStarState(
                trajectory.StarId));

          RequireSameSample(
            trajectory.FirstSample,
            expectedStart);

          RequireSameSample(
            trajectory.LastSample,
            expectedEnd);
        }
      });

      run.Test($"{prefix}: trajectory geometry diagnostics", () =>
      {
        StellarTrajectorySet set =
          StellarTrajectorySampler.Sample(
            system,
            window,
            options);

        PrintTrajectoryDiagnostics(set);
      });

      if (system.StarCount == 1)
      {
        run.Test($"{prefix}: natural single-star closure", () =>
        {
          StellarTrajectorySet set =
            StellarTrajectorySampler.Sample(
              system,
              window,
              options);

          StellarTrajectory trajectory =
            set.Trajectories[0];

          double closureError =
            DirectionError(
              trajectory.FirstSample.InertialDirection,
              trajectory.LastSample.InertialDirection);

          AstraLog.Message(
            $"Natural closure error: {closureError:E6}");

          Require(
            closureError <= ClosureTolerance,
            "Single-star trajectory did not naturally close.");
        });
      }
    }

    public static bool ValidateAgainstObservation(
      ObservedStellarSystemState observedState)
    {
      if (observedState == null)
        throw new ArgumentNullException(nameof(observedState));

      ValidationRun run = new ValidationRun();

      run.Test("Trajectory: existing observation agreement", () =>
      {
        StellarTrajectorySamplingOptions options =
          new StellarTrajectorySamplingOptions(257, 8193);

        StellarTrajectorySet set =
          StellarTrajectorySampler.Sample(
            observedState.System,
            observedState.ElapsedPhysicalYears,
            options);

        Require(
          set.StarCount == observedState.StarCount,
          "Observed and sampled stellar counts differ.");

        double maxInertialError = 0d;
        double maxObserverError = 0d;
        double maxDistanceError = 0d;

        foreach (StellarTrajectory trajectory in set.Trajectories)
        {
          StellarTrajectorySample sample =
            trajectory.Samples[options.InitialCenterSampleIndex];

          ObservedStellarState observedStar =
            observedState.GetStarState(trajectory.StarId);

          AstronomicalVector3 transformedDirection =
            observedState.PhysicalState.ObserverTransform.ToObserver(
              sample.InertialDirection);

          double inertialError =
            DirectionError(
              sample.InertialDirection,
              observedStar.InertialDirection);

          double observerError =
            DirectionError(
              transformedDirection,
              observedStar.ObserverDirection);

          double distanceError =
            RelativeDistanceError(
              sample.DistanceAU,
              observedStar.DistanceAU);

          maxInertialError =
            Math.Max(maxInertialError, inertialError);

          maxObserverError =
            Math.Max(maxObserverError, observerError);

          maxDistanceError =
            Math.Max(maxDistanceError, distanceError);

          Require(
            sample.ElapsedPhysicalYears ==
            observedState.ElapsedPhysicalYears,
            "Observation time differs.");

          Require(
            inertialError <= DirectionTolerance,
            $"Inertial direction differs for '{trajectory.StarId}'.");

          Require(
            observerError <= DirectionTolerance,
            $"Observer direction differs for '{trajectory.StarId}'.");

          Require(
            distanceError <= RelativeDistanceTolerance,
            $"Observed distance differs for '{trajectory.StarId}'.");
        }

        AstraLog.Message(
          "Existing observation agreement:\n" +
          $"  Stars: {set.StarCount}\n" +
          $"  Maximum inertial error: {maxInertialError:E6}\n" +
          $"  Maximum observer error: {maxObserverError:E6}\n" +
          $"  Maximum relative distance error: {maxDistanceError:E6}");
      });

      run.PrintSummary("Trajectory observation validation");

      return run.Success;
    }

    public static bool ValidateReferenceSystems()
    {
      Stopwatch stopwatch = Stopwatch.StartNew();

      PhysicalStellarSystem[] systems =
        StellarTrajectoryReferenceSystems.CreateAll();

      AstraLog.Message(
        "Beginning complete stellar trajectory " +
        "reference system validation.");

      bool success = ValidateAll(systems);

      int observationPassed = 0;
      int observationFailed = 0;

      foreach (PhysicalStellarSystem system in systems)
      {
        double period = system.PlanetaryPeriodYears;

        double[] observationTimes =
        {
          -period * 0.5d,
          0d,
          period * 0.25d,
          period * 0.37d,
          period * 0.75d,
          period,
          period * 10d
        };

        foreach (double time in observationTimes)
        {
          try
          {
            AstraLog.Message(
              $"Validating observation: {system.SystemId} | " +
              $"Time: {time:G10} yr");

            ObservedStellarSystemState observation =
              StellarTrajectoryReferenceSystems.CreateObservation(
                system,
                time);

            bool passed =
              ValidateAgainstObservation(observation);

            if (passed)
              observationPassed++;
            else
              observationFailed++;
          }
          catch (Exception exception)
          {
            observationFailed++;

            AstraLog.Error(
              $"Reference observation failed: " +
              $"{system.SystemId} | Time: {time:G10} yr\n" +
              exception);
          }
        }
      }

      success &= observationFailed == 0;

      stopwatch.Stop();

      string summary =
        "Complete stellar trajectory reference validation:\n" +
        $"  Reference systems: {systems.Length}\n" +
        $"  Data and physical validation: " +
        $"{(success && observationFailed == 0 ? "PASS" : "SEE LOG")}\n" +
        $"  Observations passed: {observationPassed}\n" +
        $"  Observations failed: {observationFailed}\n" +
        $"  Total execution time: " +
        $"{stopwatch.Elapsed.TotalMilliseconds:F3} ms\n" +
        $"  Overall result: {(success ? "PASS" : "FAIL")}";

      if (success)
        AstraLog.Message(summary);
      else
        AstraLog.Error(summary);

      return success;
    }
  }
}