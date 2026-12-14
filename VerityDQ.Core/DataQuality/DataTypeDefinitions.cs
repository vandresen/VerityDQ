namespace VerityDQ.Core.DataQuality
{
    public static class DataTypeDefinitions
    {
        private static readonly IReadOnlyDictionary<string, IReadOnlyList<string>>
            Definitions =
                new Dictionary<string, IReadOnlyList<string>>(
                    StringComparer.OrdinalIgnoreCase)
                {
                    ["WellBore"] = ["UWI"],

                    ["MarkerPick"] =
                    [
                    "STRAT_NAME_SET_ID",
                    "STRAT_UNIT_ID",
                    "UWI",
                    "INTERP_ID"
                    ]
                };

        public static bool TryGetKeyAttributes(
            string dataType,
            out IReadOnlyList<string> keyAttributes)
        {
            return Definitions.TryGetValue(dataType, out keyAttributes!);
        }
    }
}
