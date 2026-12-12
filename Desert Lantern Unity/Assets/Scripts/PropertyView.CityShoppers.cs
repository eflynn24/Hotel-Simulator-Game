using System.Collections.Generic;
using UnityEngine;

namespace DesertLantern
{
    public sealed partial class PropertyView
    {
        private sealed class CityShopper
        {
            public CitizenProfileRecord Customer, Cashier;
            public CityBusinessSite Site;
            public CityBusinessEntrance Entrance;
            public MotelWalker Walker, Clerk;
            public readonly Queue<Vector3> Route = new();
            public int Phase;
            public int ItemPrice;
            public bool PlansToBuy;
            public bool VisitRecorded;
            public float PauseUntil;
            public float ActionStarted;
            public Vector3 BrowsePoint, RegisterPoint;
            public string Activity = "Arriving";
        }

        private const int MaxNearCityShoppers = 2;
        private static readonly string[] ShopperNames =
        {
            "Avery Cole", "Morgan Reed", "Riley Park", "Casey Webb", "Jamie Chen", "Taylor Ortiz",
            "Devon Price", "Skylar Bell", "Robin Vega", "Quinn Lane", "Alex Brooks", "Drew Kim",
            "Parker Ruiz", "Reese King", "Cameron Webb", "Rowan Ortiz", "Finley Reed", "Emery Park"
        };
        private readonly List<CityShopper> cityShoppers = new();
        private float nextCityShopperCheck;
        private GUIStyle cityShopperLabelStyle;

        private void UpdateCityShoppers(float delta)
        {
            if (lan != null || caretaker == null || Modal || AtBudgetHotel || AtEvergreen || AtUpscaleHotel ||
                cityEntrances.Count == 0)
                return;

            for (int i = cityShoppers.Count - 1; i >= 0; i--)
            {
                CityShopper shopper = cityShoppers[i];
                if (shopper.Walker == null || MotelWalker.Distance(caretaker.Position, shopper.Walker.Position) > 145f)
                {
                    if (shopper.Walker != null)
                        CompleteCityVisit(shopper, 56);
                    DisposeCityShopper(shopper);
                    cityShoppers.RemoveAt(i);
                    continue;
                }
                TickCityShopper(shopper, delta);
            }

            if (cityShoppers.Count >= MaxNearCityShoppers || Time.unscaledTime < nextCityShopperCheck)
                return;
            nextCityShopperCheck = Time.unscaledTime + 4.5f;
            TryStartCityShopper();
        }

        private void TryStartCityShopper()
        {
            int minute = Campaign.ClockMinute % MotelService.MinutesPerDay;
            if (minute < 8 * 60 || minute > 21 * 60) return;

            CityBusinessSite selectedSite = default;
            CityBusinessEntrance selectedEntrance = null;
            CitizenProfileRecord selectedCustomer = null;
            float nearestSite = 95f;
            foreach (CityBusinessEntrance entrance in cityEntrances)
            {
                if (entrance == null || !CityBusinessLayout.TryGet(entrance.BusinessId, out CityBusinessSite site) ||
                    site.PublicFacility || !ShopCompatible(site.Classification) ||
                    cityShoppers.Exists(shopper => shopper.Site.Id == site.Id))
                    continue;
                float distance = MotelWalker.Distance(caretaker.Position, entrance.PromptPosition);
                if (distance > nearestSite) continue;

                for (int resident = 0; resident < ShopperNames.Length; resident++)
                {
                    string id = $"resident:{resident:00}";
                    CitizenProfileRecord customer = Campaign.CitizenProfile(id, ShopperNames[resident], "Retail");
                    if (customer.lastVisitDay == Campaign.Day || minute < customer.routineMinute ||
                        minute > customer.routineMinute + 180)
                        continue;
                    if (customer.favoriteBusinessId.Length > 0 && customer.favoriteBusinessId != site.Id &&
                        (customer.personality + resident) % 4 == 0)
                        continue;
                    selectedSite = site;
                    selectedEntrance = entrance;
                    selectedCustomer = customer;
                    nearestSite = distance;
                    break;
                }
            }
            if (selectedEntrance == null || selectedCustomer == null) return;

            var shopper = new CityShopper { Customer = selectedCustomer, Site = selectedSite, Entrance = selectedEntrance };
            Vector3 door = selectedEntrance.PromptPosition;
            float side = (selectedCustomer.appearance & 1) == 0 ? -1 : 1;
            Vector3 start = door + Vector3.back * 7.3f + Vector3.right * side * 5.4f;
            shopper.Walker = new MotelWalker(transform, Guests[selectedCustomer.appearance % Guests.Length], start,
                null, selectedCustomer.id);
            shopper.Walker.LookAt(door + Vector3.up * 1.55f);
            IgnoreActorCollision(shopper.Walker, caretaker);
            shopper.Route.Enqueue(door + Vector3.back * .7f);

            string staffId = "staff:" + selectedSite.Id + ":cashier";
            shopper.Cashier = Campaign.CitizenProfile(staffId,
                CountyPortfolio.CitizenName((int)CountyPortfolio.SeedFor(staffId)), "Employee");
            Vector3 center = new(selectedSite.Position.x, door.y, selectedSite.Position.z);
            float width = selectedSite.Footprint.x, depth = selectedSite.Footprint.y;
            shopper.RegisterPoint = center + new Vector3(-width * .30f, 0, -depth * .27f);
            int shelfRows = selectedSite.Classification == "Shopping mall" ? 1 :
                Mathf.Clamp(Mathf.FloorToInt(width / 5.4f), 2, 5);
            int shelf = (int)(selectedCustomer.appearance % shelfRows);
            float shelfX = selectedSite.Classification == "Shopping mall" ? 0 :
                (shelf - (shelfRows - 1) * .5f) * 3.25f;
            shopper.BrowsePoint = center + new Vector3(shelfX, 0,
                selectedSite.Classification == "Shopping mall" ? 1.8f : depth * .08f - 1.0f);
            shopper.ItemPrice = 5 + (int)(CountyPortfolio.SeedFor(selectedCustomer.id + selectedSite.Id) % 24);
            shopper.PlansToBuy = selectedCustomer.dailyBudget >= shopper.ItemPrice &&
                (selectedCustomer.favoriteBusinessId == selectedSite.Id ||
                 (selectedCustomer.personality + selectedCustomer.mood) % 3 != 0);

            shopper.Clerk = new MotelWalker(transform, "Receptionist", shopper.RegisterPoint,
                null, staffId);
            shopper.Clerk.SetHeading(Quaternion.Euler(0, 180, 0));
            IgnoreActorCollision(shopper.Clerk, caretaker);
            IgnoreActorCollision(shopper.Clerk, shopper.Walker);
            cityShoppers.Add(shopper);
        }

        private static bool ShopCompatible(string classification) =>
            classification == "Retail" || classification == "Fuel and convenience" ||
            classification == "Shopping mall";

        private void TickCityShopper(CityShopper shopper, float delta)
        {
            if (shopper.Phase is 2 or 4)
            {
                shopper.Walker.Move(Vector3.zero, delta);
                shopper.Clerk.Move(Vector3.zero, delta);
                if (Time.time < shopper.PauseUntil) return;
                if (shopper.Phase == 2)
                {
                    if (!shopper.PlansToBuy)
                    {
                        shopper.Activity = "Browsing only";
                        QueueShopperRoute(shopper, shopper.Entrance.PromptPosition + Vector3.forward * 1.2f,
                            shopper.Entrance.PromptPosition + Vector3.forward * .7f);
                        shopper.Route.Enqueue(shopper.Entrance.PromptPosition + Vector3.back * 7.3f);
                        shopper.Phase = 5;
                        return;
                    }
                    shopper.Phase = 3;
                    shopper.Activity = "Joining checkout";
                    QueueShopperRoute(shopper, shopper.BrowsePoint, shopper.RegisterPoint);
                    return;
                }

                int wait = Mathf.Max(0, Mathf.RoundToInt(Time.time - shopper.ActionStarted));
                int satisfaction = wait * 6 > shopper.Customer.patience ? 32 :
                    shopper.Customer.favoriteBusinessId == shopper.Site.Id ? 88 : 72;
                CompleteCityVisit(shopper, satisfaction);
                shopper.Activity = shopper.PlansToBuy ? $"Bought item · ${shopper.ItemPrice}" : "Browsing only";
                shopper.Entrance.OpenForTraffic(3.5f);
                QueueShopperRoute(shopper, shopper.RegisterPoint,
                    shopper.Entrance.PromptPosition + Vector3.forward * .7f);
                shopper.Route.Enqueue(shopper.Entrance.PromptPosition + Vector3.back * 7.3f);
                shopper.Phase = 5;
                return;
            }

            FollowCityShopperPath(shopper, delta);
            if (shopper.Route.Count > 0) return;
            switch (shopper.Phase)
            {
                case 0:
                    shopper.Entrance.OpenForTraffic(5f);
                    shopper.Activity = "Entering";
                    shopper.Phase = 1;
                    shopper.Route.Enqueue(shopper.Entrance.PromptPosition + Vector3.forward * 2.0f);
                    break;
                case 1:
                    shopper.Activity = "Moving to shelves";
                    shopper.Phase = 7;
                    QueueShopperRoute(shopper, shopper.Walker.Position, shopper.BrowsePoint);
                    break;
                case 7:
                    shopper.Activity = "Browsing shelves";
                    shopper.Phase = 2;
                    shopper.PauseUntil = Time.time + 2.1f + (shopper.Customer.patience % 19) * .07f;
                    shopper.Walker.LookAt(shopper.BrowsePoint + Vector3.up * 1.0f);
                    shopper.Walker.ReachFor(shopper.BrowsePoint + Vector3.up * .96f, .7f, .12f, HandPose.Reach);
                    break;
                case 3:
                    shopper.Entrance.OpenForTraffic(5f);
                    shopper.Phase = 4;
                    shopper.Activity = "At checkout";
                    shopper.Walker.Face(shopper.RegisterPoint, delta);
                    shopper.Clerk.Face(shopper.Walker.Position, delta);
                    shopper.Walker.LookAt(shopper.Clerk.EyePosition);
                    shopper.Clerk.LookAt(shopper.Walker.EyePosition);
                    shopper.Walker.ReachFor(shopper.RegisterPoint + Vector3.up * 1.05f, .6f, .06f, HandPose.Type);
                    shopper.Clerk.ReachFor(shopper.RegisterPoint + Vector3.up * 1.05f, .6f, .06f, HandPose.Reach);
                    float serviceSeconds = Mathf.Lerp(3.0f, 1.25f, shopper.Cashier.skill / 100f);
                    shopper.ActionStarted = Time.time;
                    shopper.PauseUntil = Time.time + serviceSeconds;
                    break;
                case 5:
                    shopper.Phase = 6;
                    shopper.Activity = "Leaving the shop";
                    break;
                case 6:
                    DisposeCityShopper(shopper);
                    cityShoppers.Remove(shopper);
                    break;
            }
        }

        private static void QueueShopperRoute(CityShopper shopper, Vector3 from, Vector3 to)
        {
            shopper.Route.Clear();
            shopper.Route.Enqueue(to);
        }

        private static void FollowCityShopperPath(CityShopper shopper, float delta)
        {
            if (shopper.Route.Count == 0)
            {
                shopper.Walker.Move(Vector3.zero, delta);
                return;
            }
            Vector3 target = shopper.Route.Peek();
            Vector3 offset = target - shopper.Walker.Position;
            offset.y = 0;
            if (offset.magnitude < .23f)
            {
                shopper.Route.Dequeue();
                shopper.Walker.Move(Vector3.zero, delta);
                return;
            }
            Vector3 direction = offset.normalized;
            Vector3 heading = direction;
            shopper.Walker.ApplyReplica(new LanPose
            {
                Position = Vector3.MoveTowards(shopper.Walker.Position, target,
                    MotelWalker.WalkSpeed * delta / Mathf.Max(.001f, 1 - Mathf.Exp(-19f * delta))),
                Rotation = Quaternion.LookRotation(heading, Vector3.up),
                Speed = MotelWalker.WalkSpeed
            }, delta);
        }

        private void CompleteCityVisit(CityShopper shopper, int satisfaction)
        {
            if (shopper.VisitRecorded) return;
            shopper.VisitRecorded = true;
            Campaign.RecordCitizenVisit(shopper.Customer.id, shopper.Site.Id,
                shopper.PlansToBuy ? shopper.ItemPrice : 0, satisfaction);
        }

        private static void DisposeCityShopper(CityShopper shopper)
        {
            shopper.Walker?.Dispose();
            shopper.Clerk?.Dispose();
        }

        private void DrawCityShopperLabels(float scale)
        {
            if (view == null || Modal || cityShoppers.Count == 0) return;
            cityShopperLabelStyle ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                wordWrap = true
            };
            cityShopperLabelStyle.fontSize = Mathf.Max(9, Mathf.RoundToInt(10 * scale));
            cityShopperLabelStyle.normal.textColor = new Color32(238, 236, 218, 255);
            foreach (CityShopper shopper in cityShoppers)
            {
                Vector3 projected = view.WorldToScreenPoint(shopper.Walker.ViewPosition + Vector3.up * 2.05f);
                if (projected.z <= 0) continue;
                Rect labelRect = new Rect(projected.x - 76 * scale, Screen.height - projected.y - 31 * scale,
                    152 * scale, 29 * scale);
                DrawPanelFill(labelRect, new Color32(19, 31, 27, 225));
                GUI.Label(labelRect, $"{shopper.Customer.name} · {shopper.Activity}", cityShopperLabelStyle);
            }
        }

        private void DisposeCityShoppers()
        {
            foreach (CityShopper shopper in cityShoppers) DisposeCityShopper(shopper);
            cityShoppers.Clear();
        }
    }
}
