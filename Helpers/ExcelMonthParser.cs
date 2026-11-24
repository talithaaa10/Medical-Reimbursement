using NPOI.SS.UserModel;

namespace MedicalReimbursement.Helpers
{
    public static class ExcelMonthParser
    {
        public static List<DateTime> ParseMonthColumnsFromHeader(Dictionary<string, int> colMap)
        {
            var months = new List<DateTime>();

            foreach (var headerKey in colMap.Keys)
            {
                // Skip kolom wajib (bukan bulan)
                if (IsRequiredOrSpecialColumn(headerKey)) continue;

                // Coba parse sebagai bulan
                if (TryParseMonthHeader(headerKey, out DateTime parsedMonth))
                {
                    months.Add(parsedMonth);
                }
            }

            return months.OrderBy(d => d).ToList();
        }

        private static bool IsRequiredOrSpecialColumn(string header)
        {
            var special = new[] {
        "modelname", "model", "salesname", "sales", "sfx", "suffix",
        "item", "pic", "other", "hmsi", "lotsize", "howtoinput"
    };
            return special.Contains(header.ToLower().Replace(" ", ""));
        }

        public static bool TryParseMonthHeader(string value, out DateTime result)
        {
            result = DateTime.MinValue;
            if (string.IsNullOrWhiteSpace(value)) return false;

            var normalized = value.Trim().Replace(" ", "");

            // Format 1: "May-2024" (MMM-yyyy dengan dash)
            if (DateTime.TryParseExact(normalized, "MMM-yyyy",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out result))
            {
                return true;
            }

            // Format 2: "May.2024" (MMM.YYYY dengan titik) 
            var dotFormat = normalized.Replace('.', '-');  // "May.2024" → "May-2024"
            if (DateTime.TryParseExact(dotFormat, "MMM-yyyy",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out result))
            {
                return true;
            }

            // Format 3: "2024.05" atau "2024.5" (YYYY.MM)
            var parts = normalized.Split(new[] { '.', '-' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 2 &&
                int.TryParse(parts[0], out int year) &&
                int.TryParse(parts[1], out int month) &&
                year >= 2020 && year <= 2040 &&
                month >= 1 && month <= 12)
            {
                result = new DateTime(year, month, 1);
                return true;
            }

            return false;
        }
    }
}