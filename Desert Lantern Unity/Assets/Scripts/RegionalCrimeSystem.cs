using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DesertLantern
{
    internal enum RegionalCrimeKind : byte { Shoplifting, GuestSupplyTheft, InventoryTheft, Vandalism }
    // Preserve the original first three values for existing campaign saves.
    internal enum RegionalCrimeStatus : byte
    {
        Open = 0, PoliceEnRoute = 1, Closed = 2, Resolved = 3, ResponseInProgress = 4
    }

    [Serializable]
    internal sealed class RegionalCrimeCase
    {
        public int id, kind, status, openedMinute, responseMinute;
        public int item, quantity, loss, propertySlot;
        public string title, itemName, outcome;
        public PropertyId property;
        public Vector3 position;
        public bool evidenceAvailable, footageReviewed, playerComplicit, officerArrived, suspectDeparted, officerNavigationFailed, tutorialCase;
        public int playerDecision = -1;
        public bool decisionApplied;
    }

    internal enum CrimeResponse : byte { Confront, Report, Ignore, ReviewFootage, CoverUp }

    internal sealed partial class CountyPortfolio
    {
        private static readonly string[] CrimeInventory =
        {
            "cleaning supplies", "towels", "bed linens", "trash bags", "vacuums",
            "detergent", "pillows", "toiletries", "snacks", "drinks"
        };

        public int CommunityReputation => save.communityReputation;
        public int LawEnforcementTrust => save.lawEnforcementTrust;
        public int CriminalRecord => save.criminalRecord;
        public int Arrests => save.arrests;
        public RegionalCrimeCase ActiveCrime => save.crimeCases.LastOrDefault(item => item != null &&
            item.status != (int)RegionalCrimeStatus.Closed && item.status != (int)RegionalCrimeStatus.Resolved);
        public IReadOnlyList<RegionalCrimeCase> CrimeHistory => save.crimeCases;

        public int SecurityTier(PropertyId property)
        {
            int slot = MapSlot(property);
            return slot < 0 ? 0 : Business(property).securityTier;
        }

        public bool HasSecurityGuard(PropertyId property)
        {
            int slot = MapSlot(property);
            return slot >= 0 && HasEmployee(slot, (int)StaffRole.Security);
        }

        public bool Insured(PropertyId property)
        {
            int slot = MapSlot(property);
            if (slot < 0) return false;
            return slot == MotelSlot ? Motel.Insured : Business(property).insured;
        }

        public bool UpgradeSecurity(PropertyId property)
        {
            if (TutorialInProgress) return false;
            int slot = MapSlot(property);
            if (slot < 0 || !Owned(slot)) return false;
            Hotel hotel = Business(property);
            if (hotel.securityTier >= 3) return false;
            int cost = 150 + hotel.securityTier * 110;
            if (slot == MotelSlot)
            {
                MotelService motel = Motel;
                if (!motel.PurchaseSecurity(cost)) return false;
                Business(property).Detailed = motel;
            }
            else if (!Spend(hotel, Account.Maintenance, cost, "Security upgrade"))
                return false;
            hotel.securityTier++;
            Save();
            return true;
        }

        public bool ToggleBusinessInsurance(PropertyId property)
        {
            if (TutorialInProgress) return false;
            int slot = MapSlot(property);
            if (slot < 0 || !Owned(slot)) return false;
            if (slot == MotelSlot)
            {
                Motel.ManageFinances(1);
            }
            else
            {
                Hotel hotel = Business(property);
                hotel.insured = !hotel.insured;
                if (hotel.insured && hotel.cash < 6 + Offers[slot].Rooms / 18)
                {
                    hotel.insured = false;
                    return false;
                }
            }
            Save();
            return true;
        }

        public bool RespondToCrime(int id, CrimeResponse response)
        {
            RegionalCrimeCase crime = save.crimeCases.FirstOrDefault(item => item != null && item.id == id);
            if (crime == null || crime.status != (int)RegionalCrimeStatus.Open || crime.decisionApplied)
                return false;
            if (response == CrimeResponse.ReviewFootage)
            {
                if (TutorialInProgress || SecurityTier(crime.property) <= 0) return false;
                crime.footageReviewed = crime.evidenceAvailable = true;
                crime.outcome = "Security footage identifies the suspect and records the stolen stock.";
                Save();
                return true;
            }
            if (TutorialInProgress)
            {
                if (!crime.tutorialCase || response == CrimeResponse.ReviewFootage || response == CrimeResponse.CoverUp)
                    return false;
                crime.decisionApplied = true;
                crime.playerDecision = (int)response;
                if (response == CrimeResponse.Report)
                {
                    crime.status = (int)RegionalCrimeStatus.PoliceEnRoute;
                    crime.responseMinute = ClockMinute + PoliceEtaMinutes(crime.position);
                    crime.outcome = $"Practice incident documented. County patrol is responding; estimated arrival in {crime.responseMinute - ClockMinute} game minutes.";
                    MotelService motel = Motel;
                    motel.TutorialCrimeReported(crime.responseMinute);
                    Business(PropertyId.RoadsideMotel).Detailed = motel;
                }
                else
                {
                    crime.status = (int)RegionalCrimeStatus.Resolved;
                    crime.outcome = response == CrimeResponse.Confront
                        ? "The suspect returned the practice item. No inventory or reputation changes were made."
                        : "The practice incident was recorded and dismissed. No inventory or reputation changes were made.";
                    MotelService motel = Motel;
                    motel.FirstDayCrimeAddressed();
                    Business(PropertyId.RoadsideMotel).Detailed = motel;
                }
                TrimCrimeHistory();
                Save();
                return true;
            }
            crime.decisionApplied = true;
            crime.playerDecision = (int)response;
            int cameras = SecurityTier(crime.property) > 0 ? 1 : 0;
            bool guard = HasSecurityGuard(crime.property);
            switch (response)
            {
                case CrimeResponse.Report:
                    crime.status = (int)RegionalCrimeStatus.PoliceEnRoute;
                    crime.responseMinute = ClockMinute + PoliceEtaMinutes(crime.position);
                    crime.evidenceAvailable |= cameras > 0 || guard;
                    crime.outcome = $"Incident documented. County patrol is responding; estimated arrival in {crime.responseMinute - ClockMinute} game minutes.";
                    save.lawEnforcementTrust = Mathf.Clamp(save.lawEnforcementTrust + 2, 0, 100);
                    break;
                case CrimeResponse.Ignore:
                    crime.status = (int)RegionalCrimeStatus.Resolved;
                    crime.outcome = "The theft is recorded as an inventory loss; the suspect left the property.";
                    save.communityReputation = Mathf.Clamp(save.communityReputation - 1, 0, 100);
                    break;
                case CrimeResponse.Confront:
                    int cooperation = 35 + cameras * 12 + (guard ? 24 : 0) + save.communityReputation / 10;
                    int roll = Mathf.Abs((crime.id * 47 + ClockMinute * 7 + save.lawEnforcementTrust) % 100);
                    if (roll < cooperation)
                    {
                        RecoverCrimeInventory(crime);
                        crime.status = (int)RegionalCrimeStatus.Resolved;
                        crime.loss = 0;
                        crime.outcome = "The suspect cooperated and returned the merchandise.";
                        save.communityReputation = Mathf.Clamp(save.communityReputation + 2, 0, 100);
                    }
                    else
                    {
                        crime.status = (int)RegionalCrimeStatus.Resolved;
                        crime.outcome = "The suspect refused and fled. The inventory discrepancy remains recorded.";
                        crime.evidenceAvailable |= cameras > 0 || guard;
                    }
                    break;
                case CrimeResponse.CoverUp:
                    crime.playerComplicit = true;
                    save.criminalRecord++;
                    save.communityReputation = Mathf.Clamp(save.communityReputation - 7, 0, 100);
                    save.lawEnforcementTrust = Mathf.Clamp(save.lawEnforcementTrust - 8, 0, 100);
                    PostCompany(Math.Max(5, crime.loss), "Illicit resale of stolen inventory");
                    if (crime.evidenceAvailable || cameras > 0 || guard)
                    {
                        crime.status = (int)RegionalCrimeStatus.PoliceEnRoute;
                        crime.responseMinute = ClockMinute + 25;
                        crime.outcome = "You kept the proceeds and concealed the report. Existing evidence may expose the cover-up.";
                    }
                    else
                    {
                        crime.status = (int)RegionalCrimeStatus.Resolved;
                        crime.outcome = "You kept the proceeds and concealed the report. A criminal record entry was added.";
                    }
                    break;
            }
            TrimCrimeHistory();
            Save();
            return true;
        }

        private void AdvanceRegionalCrime(int minute, PropertyId foreground)
        {
            RegionalCrimeCase active = ActiveCrime;
            if (TutorialInProgress)
            {
                if (active != null)
                {
                    if (active.tutorialCase && active.status == (int)RegionalCrimeStatus.PoliceEnRoute && active.officerArrived)
                        ResolvePoliceResponse(active);
                    return;
                }
                int dayStart = minute / MotelService.MinutesPerDay * MotelService.MinutesPerDay;
                if (Motel.FirstDayStep == FirstDay.SecurityIncident && minute >= dayStart + 15 * 60)
                {
                    var practice = new RegionalCrimeCase
                    {
                        id = save.nextCrimeId++,
                        kind = (int)RegionalCrimeKind.Shoplifting,
                        status = (int)RegionalCrimeStatus.Open,
                        openedMinute = minute,
                        item = 1,
                        quantity = 1,
                        loss = 0,
                        property = PropertyId.RoadsideMotel,
                        propertySlot = MotelSlot,
                        title = "Shoplifting · practice incident",
                        itemName = "towel",
                        position = CrimeScenePosition(PropertyId.RoadsideMotel),
                        tutorialCase = true
                    };
                    save.crimeCases.Add(practice);
                    Save();
                }
                return;
            }
            if (active != null)
            {
                if (!active.tutorialCase && active.status == (int)RegionalCrimeStatus.PoliceEnRoute &&
                    !active.evidenceAvailable && active.responseMinute > 0 && minute > active.responseMinute + 10 &&
                    !active.suspectDeparted)
                {
                    active.suspectDeparted = true;
                    active.outcome = "The suspect left before the responding officer arrived; the report remains active.";
                    Save();
                }
                if (active.status == (int)RegionalCrimeStatus.PoliceEnRoute && active.officerArrived)
                    ResolvePoliceResponse(active);
                return;
            }
            if (minute < save.nextCrimeMinute || minute % MotelService.MinutesPerDay < 8 * 60 ||
                minute % MotelService.MinutesPerDay >= 22 * 60)
                return;

            save.nextCrimeMinute = minute + 180 + Mathf.Abs((minute / 30 * 23 + save.nextCrimeId * 11) % 180);
            int slot = ChooseCrimeProperty(foreground);
            if (slot < 0) return;
            PropertyOffer offer = Offers[slot];
            Hotel hotel = Business(slot);
            int tier = hotel.securityTier;
            bool guard = HasEmployee(slot, (int)StaffRole.Security);
            int localRisk = offer.Id switch
            {
                PropertyId.BudgetHotel => 7,
                PropertyId.BusinessHotel => 11,
                PropertyId.LuxuryHotel => 5,
                _ => 3
            };
            int eveningRisk = minute % MotelService.MinutesPerDay >= 18 * 60 ? 12 : 0;
            int chance = Mathf.Clamp(39 + localRisk + eveningRisk - tier * 13 - (guard ? 18 : 0), 5, 82);
            int roll = Mathf.Abs((minute / 30 * 73 + (int)offer.Id * 19 + save.criminalRecord * 31) % 100);
            if (roll >= chance) return;

            bool shoplifting = false;
            int item = 1;
            int quantity = 1;
            if (slot == MotelSlot)
            {
                if (Motel.HasExpansion(Expansion.Vending) && Motel.Snacks > 0)
                {
                    item = 8;
                    shoplifting = Motel.RemoveInventory(item, quantity);
                }
                if (!shoplifting)
                {
                    item = Motel.Stock(6) > 0 ? 6 : Motel.Stock(7) > 0 ? 7 : Motel.Stock(1) > 0 ? 1 : -1;
                    shoplifting = false;
                    if (item < 0 || !Motel.RemoveInventory(item, quantity)) return;
                }
            }
            else
            {
                if (hotel.vendingStock > 0)
                {
                    item = 8;
                    hotel.vendingStock--;
                    shoplifting = true;
                }
                else if (hotel.stock > 0)
                {
                    item = 1;
                    hotel.stock--;
                }
                else return;
            }

            int loss = item >= 0 ? item switch { 8 => 8, 9 => 10, 6 => 20, 7 => 10, 1 => 18, _ => 14 } : 14;
            int insuredLoss = Insured(offer.Id) ? Mathf.CeilToInt(loss * .45f) : loss;
            if (slot == MotelSlot)
            {
                MotelService motel = Motel;
                motel.RecordCrimeLoss(insuredLoss);
                Business(offer.Id).Detailed = motel;
            }
            else
                PostHotel(hotel, Account.Adjustments, -insuredLoss, shoplifting ? "Shoplifting inventory loss" : "Guest supply theft");

            var crime = new RegionalCrimeCase
            {
                id = save.nextCrimeId++,
                kind = (int)(shoplifting ? RegionalCrimeKind.Shoplifting : RegionalCrimeKind.GuestSupplyTheft),
                status = (int)RegionalCrimeStatus.Open,
                openedMinute = minute,
                item = item,
                quantity = quantity,
                loss = insuredLoss,
                property = offer.Id,
                propertySlot = slot,
                title = shoplifting ? "Shoplifting" : "Guest supply theft",
                itemName = item >= 0 ? CrimeInventory[item] : "hotel inventory",
                position = CrimeScenePosition(offer.Id),
                evidenceAvailable = tier > 0 || guard
            };
            save.crimeCases.Add(crime);
            AddNote(slot, $"{crime.title} reported: {crime.quantity} {crime.itemName} missing. Review Security for response options.");
            Save();
        }

        private int ChooseCrimeProperty(PropertyId foreground)
        {
            int preferred = MapSlot(foreground);
            if (preferred >= 0 && CrimePropertyCanGenerate(preferred)) return preferred;
            for (int slot = 0; slot < Offers.Length; slot++)
                if (CrimePropertyCanGenerate(slot)) return slot;
            return -1;
        }

        private bool CrimePropertyCanGenerate(int slot)
        {
            if (!Owned(slot)) return false;
            if (slot == MotelSlot)
                return Motel.OpenForBusiness && (Motel.Stock(6) > 0 || Motel.Stock(7) > 0 || Motel.Stock(1) > 0 ||
                    Motel.HasExpansion(Expansion.Vending) && Motel.Snacks > 0);
            Hotel hotel = Business(slot);
            return hotel.occupied > 0 && (hotel.vendingStock > 0 || hotel.stock > 0);
        }

        private void RecoverCrimeInventory(RegionalCrimeCase crime)
        {
            if (crime.item < 0) return;
            int credit = crime.loss;
            if (crime.propertySlot == MotelSlot)
            {
                MotelService motel = Motel;
                motel.RecoverInventory(crime.item, crime.quantity);
                motel.RecoverCrimeLoss(credit);
                Business(crime.property).Detailed = motel;
            }
            else
            {
                Hotel hotel = Business(crime.property);
                if (crime.item == 8 || crime.item == 9) hotel.vendingStock += crime.quantity;
                else hotel.stock += crime.quantity;
                PostHotel(hotel, Account.Adjustments, credit, "Recovered stolen inventory");
            }
        }

        private void ResolvePoliceResponse(RegionalCrimeCase crime)
        {
            crime.status = (int)RegionalCrimeStatus.Resolved;
            if (crime.tutorialCase)
            {
                crime.outcome = crime.officerNavigationFailed
                    ? "County officers arrived and filed the practice report. The suspect could not be reached; no losses, fines, or records were applied."
                    : "County officers arrived and completed the practice report. No losses, fines, or criminal records were applied.";
                MotelService motel = Motel;
                motel.FirstDayCrimeAddressed();
                Business(PropertyId.RoadsideMotel).Detailed = motel;
                Save();
                return;
            }
            if (crime.officerNavigationFailed && !crime.evidenceAvailable)
                crime.outcome = "County officers arrived but could not reach the suspect. The report is on file; the stock loss remains.";
            else if (crime.playerComplicit)
            {
                int fine = Math.Max(60, crime.loss * 2);
                PostCompany(-Math.Min(save.funds, fine), "Police fine · evidence tampering");
                save.arrests++;
                save.criminalRecord++;
                save.communityReputation = Mathf.Clamp(save.communityReputation - 8, 0, 100);
                save.lawEnforcementTrust = Mathf.Clamp(save.lawEnforcementTrust - 15, 0, 100);
                crime.outcome = $"Police found evidence of the cover-up. You were cited and fined ${fine:N0}; your criminal record worsened.";
            }
            else if (crime.evidenceAvailable || !crime.suspectDeparted)
            {
                RecoverCrimeInventory(crime);
                crime.loss = 0;
                crime.outcome = crime.evidenceAvailable
                    ? "Officers used the footage and staff report to detain the suspect and return the stock."
                    : "Officers found the suspect on scene, recovered the stock, and closed the report.";
                save.communityReputation = Mathf.Clamp(save.communityReputation + 2, 0, 100);
                save.lawEnforcementTrust = Mathf.Clamp(save.lawEnforcementTrust + 2, 0, 100);
            }
            else
                crime.outcome = "Officers arrived after the suspect had left. The report is on file; the stock loss remains.";
            Save();
        }

        internal static Vector3 PoliceStation
        {
            get
            {
                if (!CityBusinessLayout.TryGet("regional-police", out CityBusinessSite site))
                    return new Vector3(700, 0, 291.3f);
                return site.Position + Vector3.back * (site.Footprint.y * .5f + 2.2f);
            }
        }

        private static int PoliceEtaMinutes(Vector3 incident) =>
            Mathf.Clamp(15 + Mathf.CeilToInt(Vector3.Distance(PoliceStation, incident) / 10f), 15, 240);

        public void MarkPoliceOnScene(int crimeId)
        {
            RegionalCrimeCase crime = save.crimeCases.FirstOrDefault(item => item != null && item.id == crimeId);
            if (crime == null || crime.status != (int)RegionalCrimeStatus.PoliceEnRoute)
                return;
            // A pre-update campaign stores dispatch status but predates the decision fields.
            if (!crime.decisionApplied)
            {
                crime.decisionApplied = true;
                crime.playerDecision = (int)CrimeResponse.Report;
            }
            crime.status = (int)RegionalCrimeStatus.ResponseInProgress;
            Save();
        }

        public void MarkPoliceArrived(int crimeId)
        {
            RegionalCrimeCase crime = save.crimeCases.FirstOrDefault(item => item != null && item.id == crimeId);
            if (crime == null || crime.status != (int)RegionalCrimeStatus.ResponseInProgress || !crime.decisionApplied || crime.officerArrived)
                return;
            crime.officerArrived = true;
            ResolvePoliceResponse(crime);
        }

        public void MarkPoliceNavigationFailed(int crimeId)
        {
            RegionalCrimeCase crime = save.crimeCases.FirstOrDefault(item => item != null && item.id == crimeId);
            if (crime == null || crime.status != (int)RegionalCrimeStatus.ResponseInProgress ||
                !crime.decisionApplied || crime.officerArrived)
                return;
            crime.officerNavigationFailed = true;
            crime.officerArrived = true;
            ResolvePoliceResponse(crime);
        }

        public static Vector3 PoliceArrivalPosition(PropertyId property) =>
            RegionalWorldLocations.TryGetProperty(property, out RegionalLocation location)
                ? location.AccessPoint : new Vector3(8.4f, 0, -13.5f);

        private static Vector3 CrimeScenePosition(PropertyId property) => property switch
        {
            PropertyId.BudgetHotel => ForestRegion.Hotel + RiversideHotelLayout.Vending,
            PropertyId.BusinessHotel => EvergreenLayout.Origin + EvergreenLayout.Stations[6],
            PropertyId.LuxuryHotel => UpscaleHotelLayout.Origin + new Vector3(20, 0, -22),
            _ => MotelWorld.Spawn + new Vector3(2.2f, 0, -2.8f)
        };

        private void TrimCrimeHistory()
        {
            while (save.crimeCases.Count > 40)
            {
                int closed = save.crimeCases.FindIndex(item => item == null ||
                    item.status == (int)RegionalCrimeStatus.Closed || item.status == (int)RegionalCrimeStatus.Resolved);
                if (closed < 0) break;
                save.crimeCases.RemoveAt(closed);
            }
        }
    }
}
