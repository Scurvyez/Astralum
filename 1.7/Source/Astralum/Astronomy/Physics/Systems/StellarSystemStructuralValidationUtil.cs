using System;
using Astralum.Astronomy.Physics.Orbits;
using Astralum.Debugging;

namespace Astralum.Astronomy.Physics.Systems
{
  public static class StellarSystemStructuralValidationUtil
  {
    public static void DebugValidateStructure()
    {
      int passed = 0;
      int failed = 0;

      void Report(bool success, string message)
      {
        if (success)
          passed++;
        else
          failed++;

        AstraLog.Message($"{(success ? "PASS" : "FAIL")} | " + message);
      }

      void CheckValid(string name, StellarSystemValidationResult result)
      {
        Report(result.IsValid, $"{name} | {result}");
      }

      void CheckIssue(string name, StellarSystemValidationResult result, StellarSystemValidationCode expected)
      {
        Report(!result.IsValid && result.HasIssue(expected), $"{name} | Expected: {expected} | {result}");
      }

      KeplerianOrbitalElements Orbit(double a, double e = 0d)
      {
        return new KeplerianOrbitalElements(a, e, 0d,
          0d, 0d, 0d);
      }

      // reference stellar hierarchy
      StellarBodyNode a = new("node_a", "star_a", 1.2d);
      StellarBodyNode b = new("node_b", "star_b", 0.8d);
      StellarBodyNode c = new("node_c", "star_c", 0.5d);
      StellarBodyNode d = new("node_d", "star_d", 0.5d);
      StellarBinaryNode ab = new("node_ab", a, b, Orbit(0.5d, 0.1d));
      StellarBinaryNode abc = new("node_abc", ab, c, Orbit(12d, 0.2d));
      StellarBinaryNode cd = new("node_cd", c, d, Orbit(0.4d));
      StellarBinaryNode abcd = new("node_abcd", ab, cd, Orbit(30d));

      PlanetaryOrbitalData planetA = new(a, Orbit(0.08d));
      PlanetaryOrbitalData planetB = new(b, Orbit(0.08d));
      PlanetaryOrbitalData planetC = new(c, Orbit(0.6d));
      PlanetaryOrbitalData planetAB = new(ab, Orbit(1.8d));
      PlanetaryOrbitalData planetABC = new(abc, Orbit(50d));
      PlanetaryOrbitalData planetCD = new(cd, Orbit(1.5d));

      // 1. valid standalone hierarchies
      CheckValid("Single-star hierarchy", StellarSystemValidator.ValidateHierarchy(a));
      CheckValid("Binary hierarchy", StellarSystemValidator.ValidateHierarchy(ab));
      CheckValid("Triple hierarchy", StellarSystemValidator.ValidateHierarchy(abc));
      CheckValid("Quadruple hierarchy", StellarSystemValidator.ValidateHierarchy(abcd));

      // 2. valid planetary configurations
      CheckValid("Single circumstellar system", StellarSystemValidator.ValidateSystem(a, planetA));
      CheckValid("Binary primary circumstellar system", StellarSystemValidator.ValidateSystem(ab, planetA));
      CheckValid("Binary secondary circumstellar system", StellarSystemValidator.ValidateSystem(ab, planetB));
      CheckValid("Binary circumbinary system", StellarSystemValidator.ValidateSystem(ab, planetAB));
      CheckValid("Triple primary circumstellar system", StellarSystemValidator.ValidateSystem(abc, planetA));
      CheckValid("Triple secondary circumstellar system", StellarSystemValidator.ValidateSystem(abc, planetB));
      CheckValid("Triple tertiary circumstellar system", StellarSystemValidator.ValidateSystem(abc, planetC));
      CheckValid("Triple circumbinary system", StellarSystemValidator.ValidateSystem(abc, planetAB));
      CheckValid("Triple circumtriple system", StellarSystemValidator.ValidateSystem(abc, planetABC));
      CheckValid("Quadruple circumbinary system", StellarSystemValidator.ValidateSystem(abcd, planetCD));

      // 3. missing required components
      CheckIssue("Missing hierarchy root", StellarSystemValidator.ValidateHierarchy(null), 
        StellarSystemValidationCode.MissingRoot);
      CheckIssue("Missing planetary orbital data", StellarSystemValidator.ValidateSystem(abc, null),
        StellarSystemValidationCode.MissingPlanet);

      StellarSystemValidationResult missingBoth = StellarSystemValidator.ValidateSystem(null, null);

      Report(missingBoth.HasIssue(StellarSystemValidationCode.MissingRoot), 
        "Missing root reported in combined validation");
      Report(missingBoth.HasIssue(StellarSystemValidationCode.MissingPlanet), 
        "Missing planet reported in combined validation");
      Report(missingBoth.IssueCount == 2, "Multiple missing components reported together");

      // 4. duplicate identities
      StellarBodyNode duplicateNode = new("node_a", "star_duplicate", 0.5d);
      StellarBinaryNode duplicateNodeRoot = new("duplicate_node_root", ab, duplicateNode, Orbit(12d));

      CheckIssue("Duplicate nested node identity", StellarSystemValidator.ValidateHierarchy(duplicateNodeRoot), 
        StellarSystemValidationCode.DuplicateNodeIdentity);

      StellarBodyNode duplicateStar = new("node_duplicate", "star_a", 0.5d);
      StellarBinaryNode duplicateStarRoot = new("duplicate_star_root", ab, duplicateStar, Orbit(12d));

      CheckIssue("Duplicate nested stellar identity", StellarSystemValidator.ValidateHierarchy(duplicateStarRoot),
        StellarSystemValidationCode.DuplicateStarIdentity);

      StellarBodyNode duplicateBoth = new("node_a", "star_a", 0.5d);
      StellarBinaryNode duplicateBothRoot = new("duplicate_both_root", ab, duplicateBoth, Orbit(12d));

      StellarSystemValidationResult duplicateResult = StellarSystemValidator.ValidateHierarchy(duplicateBothRoot);

      CheckIssue("Combined duplicate node identity", duplicateResult, 
        StellarSystemValidationCode.DuplicateNodeIdentity);
      CheckIssue("Combined duplicate stellar identity", duplicateResult, 
        StellarSystemValidationCode.DuplicateStarIdentity);

      Report(duplicateResult.IssueCount == 2, "Both duplicate identities reported together");

      // 5. reused hierarchy nodes
      StellarBinaryNode reusedRoot = new("reused_root", ab, a, Orbit(12d));

      CheckIssue("Reused nested stellar instance", StellarSystemValidator.ValidateHierarchy(reusedRoot), 
        StellarSystemValidationCode.ReusedNode);

      StellarBinaryNode reusedSubtree = new("reused_subtree", ab, c, Orbit(12d));
      StellarBinaryNode reusedSubtreeRoot = new("reused_subtree_root", ab, reusedSubtree, Orbit(40d));

      CheckIssue("Reused nested binary instance", StellarSystemValidator.ValidateHierarchy(reusedSubtreeRoot), 
        StellarSystemValidationCode.ReusedNode);

      // 6. invalid planetary host relationships
      StellarBodyNode external = new("node_external", "star_external", 1d);
      PlanetaryOrbitalData externalPlanet = new(external, Orbit(1d));

      CheckIssue("External planetary host", StellarSystemValidator.ValidateSystem(abc, externalPlanet), 
        StellarSystemValidationCode.PlanetaryHostNotFound);

      StellarBodyNode impostor = new("node_a", "star_a", 5d);
      PlanetaryOrbitalData impostorPlanet = new(impostor, Orbit(1d));
      StellarSystemValidationResult impostorResult = StellarSystemValidator.ValidateSystem(abc, impostorPlanet);

      CheckIssue("Planetary host reference mismatch", impostorResult,
        StellarSystemValidationCode.PlanetaryHostReferenceMismatch);
      CheckIssue("Planetary host mass mismatch", impostorResult, 
        StellarSystemValidationCode.PlanetaryHostMassMismatch);

      Report(impostorResult.IssueCount == 2, "Both planetary host inconsistencies reported");

      StellarBodyNode identicalCopy = new("node_a", "star_a", 1.2d);
      PlanetaryOrbitalData copiedHostPlanet = new(identicalCopy, Orbit(1d));
      StellarSystemValidationResult copiedHostResult = StellarSystemValidator.ValidateSystem(abc, copiedHostPlanet);

      CheckIssue("Identical host data but different instance", copiedHostResult, 
        StellarSystemValidationCode.PlanetaryHostReferenceMismatch);

      Report(!copiedHostResult.HasIssue(StellarSystemValidationCode.PlanetaryHostMassMismatch), 
        "Identical host mass does not report mass mismatch");

      // 7. supported generation configurations
      CheckValid("Generation: single circumstellar", StellarSystemValidator.ValidateGenerationConfiguration(a, planetA));
      CheckValid("Generation: binary circumstellar", StellarSystemValidator.ValidateGenerationConfiguration(ab, planetA));
      CheckValid("Generation: binary circumbinary", StellarSystemValidator.ValidateGenerationConfiguration(ab, planetAB));
      CheckValid("Generation: triple circumstellar", StellarSystemValidator.ValidateGenerationConfiguration(abc, planetC));
      CheckValid("Generation: triple circumbinary", StellarSystemValidator.ValidateGenerationConfiguration(abc, planetAB));
      CheckIssue("Generation: circumtriple deferred", StellarSystemValidator.ValidateGenerationConfiguration(abc, planetABC), 
        StellarSystemValidationCode.UnsupportedConfiguration);
      CheckIssue("Generation: quadruple deferred", StellarSystemValidator.ValidateGenerationConfiguration(abcd, planetCD), 
        StellarSystemValidationCode.UnsupportedConfiguration);

      StellarSystemValidationResult invalidGeneration = StellarSystemValidator.ValidateGenerationConfiguration(abc, externalPlanet);

      Report(!invalidGeneration.HasIssue(StellarSystemValidationCode.UnsupportedConfiguration),
        "Generation policy skipped for invalid structures");

      // 8. structural validity is not orbital stability
      PlanetaryOrbitalData unstableCandidate = new(ab, Orbit(0.1d));

      CheckValid("Structurally valid but potentially unstable orbit", 
        StellarSystemValidator.ValidateSystem(ab, unstableCandidate));

      // 9. validation result behavior
      StellarSystemValidationResult validResult = StellarSystemValidator.ValidateSystem(abc, planetAB);

      Report(validResult.IssueCount == 0, "Valid result has no issues");
      Report(validResult.Issues.Count == 0, "Valid result exposes an empty issue collection");
      Report(!validResult.HasIssue(StellarSystemValidationCode.InvalidMass), 
        "Valid result has no matching error code");
      Report(!string.IsNullOrWhiteSpace(validResult.ToString()),
        "Valid result provides a diagnostic message");
      Report(duplicateResult.ToString().Contains(nameof(StellarSystemValidationCode.DuplicateNodeIdentity)), 
        "Invalid result includes diagnostic codes");

      bool mutationRejected = false;

      try
      {
        ((System.Collections.Generic.IList<StellarSystemValidationIssue>)duplicateResult.Issues).Clear();
      }
      catch (NotSupportedException)
      {
        mutationRejected = true;
      }

      Report(mutationRejected, "Diagnostic collection rejects mutation");

      // 10. repeatability and isolation
      StellarSystemValidationResult repeated = StellarSystemValidator.ValidateHierarchy(duplicateBothRoot);

      Report(repeated.ToString() == duplicateResult.ToString(), 
        "Repeated validation produces identical diagnostics");
      
      CheckValid("Valid hierarchy after invalid validation", StellarSystemValidator.ValidateHierarchy(abc));
      
      Report(!ReferenceEquals(repeated, duplicateResult), "Validation results are independent instances");

      AstraLog.Message(
        $"[Astralum] STELLAR SYSTEM STRUCTURAL VALIDATION\n" +
        $"Tests: {passed + failed}\n" +
        $"Passed: {passed}\n" +
        $"Failed: {failed}"
      );
    }
  }
}