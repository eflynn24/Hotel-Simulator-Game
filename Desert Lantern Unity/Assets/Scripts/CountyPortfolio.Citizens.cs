using System;
using System.Collections.Generic;

namespace DesertLantern
{
    [Serializable]
    internal sealed class CitizenProfileRecord
    {
        public string id, name, favoriteCategory, favoriteBusinessId, companionId, lastBusinessId;
        public byte personality, occupation, appearance, skill;
        public int dailyBudget, patience, mood = 58, trust = 50;
        public int routineMinute;
        public int budgetDay = -1, lastVisitDay = -1, visits, purchases, lastSatisfiedDay = -1;
    }

    internal sealed partial class CountyPortfolio
    {
        private static readonly string[] CitizenNames =
        {
            "Mara Ortiz", "Eli Brooks", "June Park", "Vic Ramos", "Nora Reed", "Sam Bell",
            "Lena Ruiz", "Tess Lane", "Rae King", "Luis Webb", "Jo Chen", "Max Vega",
            "Avery Cole", "Morgan Reed", "Riley Park", "Casey Webb", "Jamie Chen", "Taylor Ortiz"
        };

        public static string CitizenName(int index) => CitizenNames[Positive(index) % CitizenNames.Length];
        internal static uint SeedFor(string value) => StableHash(value ?? string.Empty);

        public CitizenProfileRecord CitizenProfile(string id, string displayName, string preferredCategory = null)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("A stable citizen identifier is required.", nameof(id));
            save.citizens ??= new List<CitizenProfileRecord>();
            for (int i = 0; i < save.citizens.Count; i++)
            {
                CitizenProfileRecord existing = save.citizens[i];
                if (existing == null || existing.id != id) continue;
                RefillCitizenBudget(existing);
                return existing;
            }

            uint seed = StableHash(id);
            string category = string.IsNullOrWhiteSpace(preferredCategory)
                ? ((seed % 5) switch { 0 => "Retail", 1 => "Restaurant", 2 => "Hotel", 3 => "Leisure", _ => "Retail" })
                : preferredCategory;
            byte occupation = (byte)((seed >> 8) % 7);
            int routineStart = occupation switch
            {
                0 => 11 * 60,
                1 => 15 * 60,
                2 => 16 * 60,
                3 => 9 * 60,
                4 => 10 * 60,
                5 => 13 * 60,
                _ => 10 * 60
            };
            var profile = new CitizenProfileRecord
            {
                id = id,
                name = string.IsNullOrWhiteSpace(displayName) ? CitizenName((int)seed) : displayName,
                favoriteCategory = category,
                personality = (byte)((seed >> 3) % 5),
                occupation = occupation,
                appearance = (byte)((seed >> 14) % 12),
                skill = (byte)(35 + (seed >> 19) % 66),
                dailyBudget = 28 + (int)((seed >> 23) % 241),
                routineMinute = routineStart + (int)((seed >> 11) % 76),
                patience = 35 + (int)((seed >> 10) % 126),
                mood = 48 + (int)((seed >> 5) % 31),
                trust = 45 + (int)((seed >> 16) % 26),
                favoriteBusinessId = FavoriteBusiness(category, seed),
                companionId = seed % 5 == 0 ? id + ":companion" : string.Empty
            };
            save.citizens.Add(profile);
            return profile;
        }

        public CitizenProfileRecord CitizenById(string id)
        {
            if (string.IsNullOrEmpty(id) || save.citizens == null) return null;
            for (int i = 0; i < save.citizens.Count; i++)
                if (save.citizens[i] != null && save.citizens[i].id == id)
                    return save.citizens[i];
            return null;
        }

        public void RecordCitizenVisit(string citizenId, string businessId, int spend, int satisfaction)
        {
            CitizenProfileRecord profile = CitizenById(citizenId);
            if (profile == null) return;
            int day = Day;
            RefillCitizenBudget(profile);
            spend = Math.Clamp(spend, 0, profile.dailyBudget);
            satisfaction = Math.Clamp(satisfaction, 0, 100);
            profile.dailyBudget -= spend;
            profile.lastBusinessId = businessId;
            profile.lastVisitDay = day;
            profile.visits++;
            if (spend > 0) profile.purchases++;
            profile.mood = Math.Clamp(profile.mood + (satisfaction >= 65 ? 5 : satisfaction < 35 ? -8 : -1), 0, 100);
            profile.trust = Math.Clamp(profile.trust + (satisfaction >= 70 ? 2 : satisfaction < 30 ? -4 : 0), 0, 100);
            if (satisfaction >= 70) profile.lastSatisfiedDay = day;
            Save();
        }

        private void RefillCitizenBudget(CitizenProfileRecord profile)
        {
            if (profile.budgetDay == Day) return;
            uint seed = StableHash(profile.id + ":budget:" + Day);
            profile.dailyBudget = 28 + (int)((seed >> 9) % 241);
            profile.budgetDay = Day;
        }

        private static string FavoriteBusiness(string category, uint seed)
        {
            if (category == "Hotel")
            {
                PropertyId[] hotels = { PropertyId.RoadsideMotel, PropertyId.BudgetHotel,
                    PropertyId.BusinessHotel, PropertyId.LuxuryHotel };
                return RegionalWorldLocations.PropertyIdKey(hotels[(int)(seed % (uint)hotels.Length)]);
            }
            var matches = new List<string>();
            foreach (CityBusinessSite site in CityBusinessLayout.Sites)
            {
                if (site.PublicFacility) continue;
                bool match = category switch
                {
                    "Retail" => site.Classification.IndexOf("retail", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        site.Classification.IndexOf("fuel", StringComparison.OrdinalIgnoreCase) >= 0,
                    "Restaurant" => site.Classification.IndexOf("restaurant", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        site.Classification.IndexOf("bar", StringComparison.OrdinalIgnoreCase) >= 0,
                    "Hotel" => site.Classification.IndexOf("hotel", StringComparison.OrdinalIgnoreCase) >= 0,
                    _ => site.Classification.IndexOf("leisure", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        site.Classification.IndexOf("spa", StringComparison.OrdinalIgnoreCase) >= 0
                };
                if (match) matches.Add(site.Id);
            }
            return matches.Count == 0 ? string.Empty : matches[(int)(seed % (uint)matches.Count)];
        }

        private static uint StableHash(string value)
        {
            unchecked
            {
                uint hash = 2166136261;
                for (int i = 0; i < value.Length; i++)
                    hash = (hash ^ value[i]) * 16777619;
                return hash;
            }
        }

        private static int Positive(int value) => value == int.MinValue ? 0 : Math.Abs(value);
    }
}
