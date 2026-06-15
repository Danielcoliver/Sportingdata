using System.Collections.ObjectModel;

namespace SportingData.Application.Common;

public static partial class WorldCupThirdPlaceMatrix
{
    private const int AssignmentLength = 8;

    private static readonly Lazy<IReadOnlyDictionary<string, string>> Assignments =
        new(BuildAssignments);

    public static IReadOnlyDictionary<string, string> GetAll()
        => Assignments.Value;

    public static string Resolve(IEnumerable<string> qualifyingGroups)
    {
        var key = string.Concat(
            qualifyingGroups
                .Select(group => group.Trim().ToUpperInvariant())
                .OrderBy(group => group, StringComparer.Ordinal));

        if (key.Length != AssignmentLength ||
            !Assignments.Value.TryGetValue(key, out var assignment))
        {
            throw new ArgumentException(
                "Exactly eight distinct World Cup groups from A to L are required.",
                nameof(qualifyingGroups));
        }

        return assignment;
    }

    private static IReadOnlyDictionary<string, string> BuildAssignments()
    {
        var assignments = new Dictionary<string, string>(StringComparer.Ordinal);

        for (var offset = 0; offset < EncodedAssignments.Length; offset += AssignmentLength)
        {
            var assignment = EncodedAssignments.Substring(offset, AssignmentLength);
            var key = string.Concat(assignment.OrderBy(group => group));
            assignments.Add(key, assignment);
        }

        return new ReadOnlyDictionary<string, string>(assignments);
    }
}
