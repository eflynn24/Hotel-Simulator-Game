using System;
using System.Collections.Generic;

namespace DesertLantern
{
    [Serializable]
    internal sealed class CityBusinessOwnership
    {
        public string id;
        public int acquisitionCost;
    }

    internal sealed partial class CountyPortfolio
    {
        public bool CityOwned(string id)
        {
            if (string.IsNullOrEmpty(id) || save.cityBusinesses == null)
                return false;
            foreach (CityBusinessOwnership business in save.cityBusinesses)
                if (business != null && business.id == id)
                    return true;
            return false;
        }

        public bool CanAcquireCityBusiness(string id) =>
            !TutorialInProgress && CityBusinessLayout.TryGet(id, out CityBusinessSite site) && !site.PublicFacility && !CityOwned(id) && Funds >= site.Price;

        public bool AcquireCityBusiness(string id)
        {
            if (TutorialInProgress || !CityBusinessLayout.TryGet(id, out CityBusinessSite site) || site.PublicFacility || CityOwned(id) || Funds < site.Price)
                return false;
            save.cityBusinesses ??= new List<CityBusinessOwnership>();
            PostCompany(-site.Price, site.Name + " acquisition");
            save.cityBusinesses.Add(new CityBusinessOwnership { id = site.Id, acquisitionCost = site.Price });
            Save();
            return true;
        }

        public IReadOnlyList<CityBusinessOwnership> CityBusinesses =>
            (IReadOnlyList<CityBusinessOwnership>)(save.cityBusinesses ??= new List<CityBusinessOwnership>());
    }
}
