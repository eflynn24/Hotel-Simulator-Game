using System;
using UnityEngine;

namespace DesertLantern
{
    public enum CityDistrict : byte { RuralOutskirts, Suburban, RealEstate, MainStreet, CommercialPark, CityCenter, Shopping, Lakeside }

    [Serializable]
    public readonly struct CityBusinessSite
    {
        public readonly string Id, Name, Classification, Description;
        public readonly CityDistrict District;
        public readonly Vector3 Position;
        public readonly Vector2 Footprint;
        public readonly int Price;
        public readonly Color SignColor;
        public readonly bool PublicFacility;

        public CityBusinessSite(string id, string name, string classification, CityDistrict district,
            Vector3 position, Vector2 footprint, int price, Color signColor, string description, bool publicFacility = false)
        {
            Id = id; Name = name; Classification = classification; District = district;
            Position = position; Footprint = footprint; Price = price; SignColor = signColor; Description = description;
            PublicFacility = publicFacility;
        }
    }

    public static class CityBusinessLayout
    {
        private static readonly Color Restaurant = new Color32(176, 111, 72, 255);
        private static readonly Color Bar = new Color32(136, 101, 115, 255);
        private static readonly Color Retail = new Color32(102, 132, 158, 255);
        private static readonly Color Fuel = new Color32(170, 148, 92, 255);
        private static readonly Color Service = new Color32(110, 120, 117, 255);
        private static readonly Color Property = new Color32(80, 111, 92, 255);
        public static readonly CityBusinessSite[] Sites =
        {
            Site("rural-diner", "Roadside Diner", "Restaurant", CityDistrict.RuralOutskirts, 262, 18, 14, 12, 940, Restaurant),
            Site("rural-fuel", "Pine Ridge Fuel", "Fuel station", CityDistrict.RuralOutskirts, 330, 17, 15, 13, 1260, Fuel),
            Site("corner-store", "Corner Store", "Retail", CityDistrict.RuralOutskirts, 263, 53, 13, 12, 720, Retail),
            Site("local-tavern", "Local Tavern", "Bar", CityDistrict.RuralOutskirts, 334, 52, 13, 12, 980, Bar),

            Site("family-diner", "Family Diner", "Restaurant", CityDistrict.Suburban, 576, 60, 16, 14, 1680, Restaurant),
            Site("suburban-market", "Gas & Mini Mart", "Fuel and convenience", CityDistrict.Suburban, 680, 60, 18, 14, 2180, Fuel),
            Site("grocery-store", "Grocery Store", "Retail", CityDistrict.Suburban, 576, 104, 18, 14, 2360, Retail),
            Site("neighborhood-bar", "Neighborhood Bar", "Bar", CityDistrict.Suburban, 681, 104, 15, 13, 1870, Bar),

            Site("real-estate-office", "Evergreen Realty", "Real estate office", CityDistrict.RealEstate, 1085, -11, 18, 14, 3450, Property),
            Site("commercial-brokerage", "Commercial Property Group", "Commercial brokerage office", CityDistrict.RealEstate, 1130, -11, 20, 14, 4720, Property),
            Site("property-management-office", "Evergreen Property Management", "Property management office", CityDistrict.RealEstate, 1175, -11, 21, 14, 3980, Property),
            Site("investment-office", "Northwood Investment Partners", "Investment office", CityDistrict.RealEstate, 1220, -11, 19, 14, 5190, Property),

            Site("evergreen-bistro", "Bistro & Café", "Restaurant", CityDistrict.MainStreet, 925, 34, 15, 12, 2250, Restaurant),
            Site("main-retail", "Main Street Shops", "Retail", CityDistrict.MainStreet, 1006, 35, 18, 12, 2860, Retail),
            Site("sports-bar", "Sports Bar", "Bar", CityDistrict.MainStreet, 925, 72, 16, 12, 2490, Bar),
            Site("evergreen-bakery", "Evergreen Bakery", "Restaurant", CityDistrict.MainStreet, 1008, 73, 14, 12, 2110, Restaurant),

            Site("fine-dining", "Fine Dining", "Restaurant", CityDistrict.CityCenter, 1460, 43, 17, 14, 6850, Restaurant),
            Site("cocktail-lounge", "Cocktail Lounge", "Bar", CityDistrict.CityCenter, 1550, 44, 17, 14, 6380, Bar),
            Site("department-store", "Department Store", "Retail", CityDistrict.CityCenter, 1460, 94, 23, 16, 9200, Retail),
            Site("office-complex", "Office Complex", "Commercial services", CityDistrict.CityCenter, 1553, 96, 23, 16, 8450, Service),

            Site("travel-center", "Highway Travel Center", "Fuel and convenience", CityDistrict.CommercialPark, 1645, -22, 22, 16, 7800, Fuel),
            Site("warehouse", "Distribution Warehouse", "Commercial services", CityDistrict.CommercialPark, 1705, -22, 25, 18, 8800, Service),
            Site("supermarket", "Evergreen Supermarket", "Retail", CityDistrict.CommercialPark, 1645, 28, 25, 18, 11400, Retail),
            Site("auto-service", "Auto Service & Wash", "Automotive", CityDistrict.CommercialPark, 1705, 28, 22, 17, 10200, Service),

            Site("clothing-store", "Evergreen Outfitters", "Retail", CityDistrict.Shopping, 1628, 73, 23, 17, 5800, Retail),
            Site("evergreen-mall", "Evergreen Galleria", "Shopping mall", CityDistrict.Shopping, 1710, 85, 84, 50, 38400, Property),
            Site("electronics-store", "Northwood Electronics", "Retail", CityDistrict.Shopping, 1628, 114, 23, 17, 7450, Retail),
            Site("home-goods-store", "Evergreen Home & Living", "Retail", CityDistrict.Shopping, 1812, 73, 24, 18, 6950, Retail),
            Site("food-court-grill", "Galleria Food Court", "Restaurant", CityDistrict.Shopping, 1812, 114, 24, 18, 4320, Restaurant),

            Site("regional-police", "Evergreen County Police Station", "Public safety", CityDistrict.CityCenter, 1512, 112, 23, 19, 0, Service, true),
            Site("security-operations", "County Security Operations Center", "Security operations", CityDistrict.Shopping, 1812, 134, 25, 16, 0, Property, true),
            Site("county-courthouse", "County Courthouse & Municipal Offices", "Civic offices", CityDistrict.CityCenter, 1462, -18, 22, 17, 0, Service, true),
            Site("county-insurance", "Pine & County Insurance", "Insurance agency", CityDistrict.RealEstate, 1152, -11, 20, 16, 0, Property, true),

            Site("premium-dining", "Premium Dining", "Restaurant", CityDistrict.Lakeside, 1940, 37, 19, 15, 11600, Restaurant),
            Site("lakeside-boutique", "Lakeside Boutique", "Retail", CityDistrict.Lakeside, 2015, 43, 17, 14, 10800, Retail),
            Site("resort-spa", "Resort & Spa", "Wellness and leisure", CityDistrict.Lakeside, 1950, 96, 24, 18, 16800, Service)
        };

        private static CityBusinessSite Site(string id, string name, string type, CityDistrict district,
            float x, float z, float width, float depth, int price, Color sign, bool publicFacility = false) => new(id, name, type, district,
                new Vector3(x, 0, z), new Vector2(width, depth), price, sign,
                publicFacility ? $"Public {type.ToLowerInvariant()} facility. Open for reporting incidents and accessing regional services." :
                    $"{type} property in the {DistrictName(district)}. Visit the building before deciding whether to acquire it.", publicFacility);

        public static string DistrictName(CityDistrict district) => district switch
        {
            CityDistrict.RuralOutskirts => "Rural Outskirts", CityDistrict.Suburban => "Suburban District",
            CityDistrict.RealEstate => "Real Estate District", CityDistrict.MainStreet => "Main Street",
            CityDistrict.CommercialPark => "Commercial Park", CityDistrict.CityCenter => "City Center",
            CityDistrict.Shopping => "Shopping District", _ => "Lakeside District"
        };

        public static bool TryGet(string id, out CityBusinessSite site)
        {
            foreach (var candidate in Sites)
                if (candidate.Id == id) { site = candidate; return true; }
            site = default;
            return false;
        }

        public static float SiteEdge(float x, float z)
        {
            float edge = float.MaxValue;
            foreach (var site in Sites)
                edge = Mathf.Min(edge, Mathf.Max(Mathf.Abs(x - site.Position.x) - site.Footprint.x * .5f - 13,
                    Mathf.Abs(z - site.Position.z) - site.Footprint.y * .5f - 13));
            return Mathf.Min(edge, ShoppingLotEdge(x, z));
        }

        public static float ShoppingLotEdge(float x, float z) =>
            Mathf.Max(Mathf.Abs(x - 1720f) - 140f, Mathf.Abs(z - 91f) - 42f);
    }
}
