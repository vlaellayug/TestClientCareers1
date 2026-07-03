namespace Ph.BasePackage.Helpers
{
    /// <summary>
    /// Helper for getting random shit (mostly names etc.)
    /// </summary>
    public static class RandomDataHelper
    {
        private static readonly List<string> FirstNames;
        private static readonly List<string> LastNames;
        private static readonly List<string> Initials;
        private static readonly List<string> Cities;
        private static readonly Random rnd = new Random();

        static RandomDataHelper()
        {
            FirstNames =
            [
                "Charles",
                "Harold",
                "Donald",
                "Jon",
                "Arthur",
                "Mary",
                "Sarah",
                "Karen",
                "Aisha",
                "Alison",
                "Paula",
                "Barry",
                "Tobias",
                "Helen",
                "James",
                "Heather",
                "Michelle",
                "Brandon",
                "Kurt",
                "Jenni",
                "Bryan",
                "Ada",
                "Heather",
                "Mike",
                "Youssef",
                "Juan",
                "Olivia",
                "Hiroto",
                "Andrei",
                "Natalia",
                "Fatima"
            ];

            LastNames =
            [
                "Jones",
                "Pinter",
                "ODonald",
                "Smith",
                "Connor",
                "Pashwari",
                "Lippert",
                "Skeet",
                "Adams",
                "Carmack",
                "Fischer",
                "Newton",
                "Banana",
                "Compton",
                "McBrains",
                "Cheeseburger",
                "Fishfinger",
                "Lovelace",
                "Babbage"
            ];

            Initials =
            [
                "A.",
                "B.",
                "C.",
                "D.",
                "E.",
                "F.",
                "G.",
                "H.",
                "I.",
                "J.",
                "K.",
                "L.",
                "M.K.",
                "R.D."
            ];

            Cities =
            [
                "London",
                "Liverpool",
                "Manchester",
                "Birmingham",
                "Oxford",
                "Newcastle",
                "Leeds",
                "Edinburgh",
                "Belfast",
                "Cork",
                "Glasgow",
                "Devon"
            ];
        }

        /// <summary>
        /// Gets a random item from this list
        /// </summary>
        /// <typeparam name="T">The type of the list</typeparam>
        /// <param name="list">The list</param>
        /// <returns>A random item from this list</returns>
        public static T GetRandom<T>(this IList<T> list)
        {
            return list[rnd.Next(list.Count)];
        }

        /// <summary>
        /// Gets a random first name
        /// </summary>
        /// <returns></returns>
        public static string GetRandomFirstName()
        {
            return FirstNames.GetRandom();
        }

        /// <summary>
        /// Get a random surname
        /// </summary>
        public static string GetRandomLastName()
        {
            return LastNames.GetRandom();
        }

        /// <summary>
        /// Get a random intial
        /// </summary>
        public static string GetRandomInitial()
        {
            return Initials.GetRandom();
        }

        /// <summary>
        /// Get a random full name (first name, initial, last name)
        /// </summary>
        /// <returns></returns>
        public static string GetRandomFullName()
        {
            return string.Format("{0} {1} {2}", GetRandomFirstName(), GetRandomInitial(), GetRandomLastName());
        }

        /// <summary>
        /// Get a random (fake) email address
        /// </summary>
        public static string GetRandomEmailAddress()
        {
            return string.Format("{0}.{1}{2}@example.com", GetRandomFirstName(), GetRandomInitial(), GetRandomLastName());
        }

        /// <summary>
        /// Get a random email address for the given name
        /// </summary>
        /// <param name="name">The name</param>
        /// <returns></returns>
        public static string GetRandomEmailAddressFrom(string name)
        {
            return name.Replace(" ", "." + "@example.com");
        }

        /// <summary>
        /// Get a random telephone number
        /// </summary>
        public static string GetRandomTelephone()
        {
            string r = "";
            int i;
            for (i = 1; i < 11; i++)
            {
                r += rnd.Next(0, 9).ToString();
            }
            return r;
        }

        /// <summary>
        /// Gets a boolean that is true 50% of time
        /// </summary>
        public static bool GetRandomBoolean()
        {
            return rnd.Next(0, 1) == 0;
        }

        /// <summary>
        /// Gets a random city name
        /// </summary>
        public static string GetRandomCity => Cities.GetRandom();

        /// <summary>
        /// Gets a random date in the range
        /// </summary>
        /// <param name="from">The start date</param>
        /// <param name="to">The to date</param>
        public static DateTime GetRandomDate(DateTime from, DateTime to)
        {
            var range = to - from;
            var randTimeSpan = new TimeSpan((long)(rnd.NextDouble() * range.Ticks));
            return from + randTimeSpan;
        }
    }
}