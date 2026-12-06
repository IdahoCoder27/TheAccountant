namespace TheAccountant.Web.Services
{
    public static class TransactionCategorizer
    {
        public static string Categorize(string? description)
        {
            var text = Normalize(description);

            // Fuel
            if (ContainsAny(
                text,
                "FRED M FUEL"))
            {
                return "Fuel";
            }

            // Dining
            if (ContainsAny(
                text,
                "MCDONALD",
                "LA CREME FROZEN",
                "PANDA EXPRESS",
                "DUTCH BROS",
                "CAFE RIO",
                "DAVES HOT CHICKEN",
                "MILONGUITAS"))
            {
                return "Dining";
            }

            // Personal Care
            if (ContainsAny(
                text,
                "COSTCUTTERS"))
            {
                return "Personal Care";
            }

            // Groceries
            if (ContainsAny(
                text,
                "ALBERTSON",
                "BILLA DANKT"))
            {
                return "Groceries";
            }

            // Shopping
            if (ContainsAny(
                text,
                "NORDSTROM RACK",
                "MACY'S",
                "ROSS STORES",
                "DSW",
                "PASST SCHUHE"))
            {
                return "Shopping";
            }

            // Entertainment
            if (ContainsAny(
                text,
                "PRIME VIDEO"))
            {
                return "Entertainment";
            }

            // Healthcare
            if (ContainsAny(
                text,
                "EMPATICA"))
            {
                return "Healthcare";
            }

            if (ContainsAny(
                text,
                "ALBERTSONS",
                "WINCO",
                "COSTCO",
                "FRED-MEYER",
                "FRED MEYER",
                "M & W MARKETS",
                "OLD FASHIONED FRUIT"))
            {
                return "Groceries";
            }

            if (ContainsAny(
                text,
                "DOORDASH",
                "JERSEY MIKES",
                "POPEYES",
                "JAMBA",
                "AUNTIE ANNES",
                "PERCY",
                "REED'S DAIRY"))
            {
                return "Dining";
            }

            if (ContainsAny(
                text,
                "CHEVRON",
                "STINKER",
                "JACKSONS FOOD"))
            {
                return "Fuel";
            }

            if (ContainsAny(
                text,
                "NETFLIX",
                "DISNEY PLUS",
                "PARAMOUNT+",
                "PEACOCK",
                "PLAYSTATION",
                "BLIZZARD",
                "AUDIBLE",
                "UBER *ONE",
                "EPIX"))
            {
                return "Subscriptions";
            }

            if (ContainsAny(
                text,
                "ATT*BILL",
                "ATT*PAYMENT",
                "AT&T",
                "VERIZON",
                "T-MOBILE"))
            {
                return "Phone";
            }

            if (ContainsAny(
                text,
                "SPARKLIGHT",
                "CENTURYLINK",
                "QUANTUM FIBER",
                "TDS"))
            {
                return "Internet";
            }

            if (ContainsAny(text, "MICROSOFT"))
            {
                return "Utilities";
            }

            if (ContainsAny(
                text,
                "FARM BUREAU"))
            {
                return "Insurance";
            }

            if (ContainsAny(
                text,
                "ST LUKES",
                "TRINITY HEALTH",
                "WALGREENS"))
            {
                return "Healthcare";
            }

            if (ContainsAny(
                text,
                "AMAZON",
                "WAL-MART",
                "WALMART",
                "DOLLAR TREE",
                "AUTOZONE"))
            {
                return "Shopping";
            }

            if (ContainsAny(
                text,
                "AGODA",
                "HOTEL",
                "AIRBNB"))
            {
                return "Travel";
            }

            if (ContainsAny(
                text,
                "GREAT CLIPS",
                "BROW 4 U"))
            {
                return "Personal Care";
            }

            return "Uncategorized";
        }

        private static bool ContainsAny(
            string value,
            params string[] terms)
        {
            return terms.Any(value.Contains);
        }

        private static string Normalize(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            return string.Join(
                    " ",
                    value.Split(
                        (char[]?)null,
                        StringSplitOptions.RemoveEmptyEntries))
                .ToUpperInvariant();
        }
    }
}