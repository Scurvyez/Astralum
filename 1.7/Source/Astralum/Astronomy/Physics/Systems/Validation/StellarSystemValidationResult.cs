using System;
using System.Collections.Generic;
using System.Linq;

namespace Astralum.Astronomy.Physics.Systems.Validation
{
  public sealed class StellarSystemValidationResult
  {
    public IReadOnlyList<StellarSystemValidationIssue> Issues { get; }
    public bool IsValid => Issues.Count == 0;
    public int IssueCount => Issues.Count;

    internal StellarSystemValidationResult(IEnumerable<StellarSystemValidationIssue> issues)
    {
      if (issues == null)
        throw new ArgumentNullException(nameof(issues));

      Issues = new List<StellarSystemValidationIssue>(issues).AsReadOnly();
    }

    public bool HasIssue(StellarSystemValidationCode code)
    {
      return Issues.Any(issue => issue.Code == code);
    }

    public override string ToString()
    {
      if (IsValid)
        return "Stellar system structure is valid.";

      return
        $"Stellar system contains {IssueCount} " +
        $"validation issue(s):\n" +
        string.Join("\n", Issues);
    }
  }
}