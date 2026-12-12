using System.Collections.Generic;
using UnityEngine;

namespace DesertLantern
{
    public sealed partial class PropertyView
    {
        private bool crimeInteraction;
        private MotelWalker crimeSuspect;
        private int crimeSuspectId;
        private bool crimeSuspectFleeing;
        private Vector3 crimeSuspectStart;
        private string securityFeedback;
        private float securityFeedbackUntil;
        private PlayerCar policeCruiser;
        private readonly List<Vector3> policeRoute = new();
        private readonly List<Vector3> policeFootRoute = new();
        private int policeWaypoint, policeDispatchId;
        private bool policeReturning;
        private bool policeAtProperty, policeOfficerDone;
        private int policeFootWaypoint;
        private RegionalCrimeCase policeCase;
        private MotelWalker policeOfficer;
        private float policeOfficerReleaseAt, policeOfficerElapsed;

        private bool PoliceWorldAnchor(out float x)
        {
            RegionalCrimeCase crime = Campaign.ActiveCrime;
            bool needsPatrol = crime != null && (crime.status == (int)RegionalCrimeStatus.PoliceEnRoute ||
                crime.status == (int)RegionalCrimeStatus.ResponseInProgress) || policeDispatchId != 0;
            if (!needsPatrol) { x = 0; return false; }
            x = policeCruiser != null ? policeCruiser.Position.x : CountyPortfolio.PoliceStation.x;
            return true;
        }

        private void AddPoliceLightbar(PlayerCar car)
        {
            Transform bar = new GameObject("County police roof lightbar").transform;
            bar.SetParent(car.transform, false);
            bar.localPosition = new Vector3(0, 1.20f, .12f);
            bar.localScale = new Vector3(.62f, .12f, .23f);
            MakeLight(new Color32(30, 50, 58, 255), new Vector3(0, 0, 0), new Vector3(1, .35f, 1));
            MakeLight(new Color32(195, 48, 38, 255), new Vector3(-.22f, .16f, 0), new Vector3(.42f, .55f, .82f));
            MakeLight(new Color32(45, 102, 205, 255), new Vector3(.22f, .16f, 0), new Vector3(.42f, .55f, .82f));

            void MakeLight(Color color, Vector3 position, Vector3 scale)
            {
                var light = GameObject.CreatePrimitive(PrimitiveType.Cube);
                light.name = "Police emergency light";
                light.transform.SetParent(bar, false);
                light.transform.localPosition = position;
                light.transform.localScale = scale;
                Object.Destroy(light.GetComponent<Collider>());
                var renderer = light.GetComponent<Renderer>();
                var material = new Material(Shader.Find("Standard")) { color = color };
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * .45f);
                renderer.sharedMaterial = material;
            }
        }

        private bool TryStartCrimeInteraction()
        {
            RegionalCrimeCase crime = Campaign.ActiveCrime;
            if (crimeSuspect == null || crime == null || crime.id != crimeSuspectId ||
                crime.status != (int)RegionalCrimeStatus.Open || crime.decisionApplied ||
                MotelWalker.Distance(caretaker.Position, crimeSuspect.Position) > 1.85f)
                return false;
            crimeInteraction = true;
            walkRoute.Clear();
            SetActorPause(true);
            return true;
        }

        private void UpdateCrimeRuntime(float delta)
        {
            UpdatePoliceDispatch(delta);
            UpdateRespondingOfficer(delta);
            if (isMap || caretaker == null || lan != null)
            {
                ReleaseCrimeSuspect();
                return;
            }

            RegionalCrimeCase crime = Campaign.ActiveCrime;
            bool inScene = crime != null && CrimeSceneIsActive(crime.property) &&
                Vector3.Distance(caretaker.Position, crime.position) < 80f;
            if (crime != null && crime.suspectDeparted)
                crimeSuspectFleeing = true;
            if (!inScene && crimeSuspectFleeing && crimeSuspect != null)
            {
                MoveFleeingSuspect(delta);
                return;
            }
            if (!inScene)
            {
                ReleaseCrimeSuspect();
                return;
            }

            if (crimeSuspect == null || crimeSuspectId != crime.id)
            {
                ReleaseCrimeSuspect();
                if (crime.suspectDeparted)
                    return;
                crimeSuspectId = crime.id;
                crimeSuspectFleeing = crime.suspectDeparted;
                crimeSuspectStart = crime.position;
                crimeSuspect = new MotelWalker(transform, "Guest-Vic", crime.position + Vector3.back * 1.7f);
                crimeSuspect.SetHeading(Quaternion.LookRotation(Vector3.forward));
            }

            if (crimeSuspectFleeing)
                MoveFleeingSuspect(delta);
            else
                crimeSuspect.Move(Vector3.zero, delta);
        }

        private void MoveFleeingSuspect(float delta)
        {
            Vector3 away = crimeSuspect.Position - crimeSuspectStart;
            away.y = 0;
            if (away.sqrMagnitude < .05f) away = Vector3.back;
            crimeSuspect.Move(away.normalized * MotelWalker.RunSpeed, delta);
            if (away.sqrMagnitude > 38f)
            {
                ReleaseCrimeSuspect();
                crimeSuspectFleeing = false;
            }
        }

        private void UpdatePoliceDispatch(float delta)
        {
            RegionalCrimeCase crime = Campaign.ActiveCrime;
            bool policeResponding = crime != null && (crime.status == (int)RegionalCrimeStatus.PoliceEnRoute ||
                crime.status == (int)RegionalCrimeStatus.ResponseInProgress);
            if (policeDispatchId == 0 && policeResponding &&
                policeCruiser != null && !policeCruiser.Occupied)
            {
                policeDispatchId = crime.id;
                policeCase = crime;
                policeReturning = false;
                policeAtProperty = crime.status == (int)RegionalCrimeStatus.ResponseInProgress &&
                    MotelWalker.Distance(policeCruiser.Position, CountyPortfolio.PoliceArrivalPosition(crime.property)) < 12f;
                policeOfficerDone = false;
                policeCruiser.Reserved = true;
                policeCruiser.Record.status = ParkingStatus.Parked;
                policeRoute.Clear();
                policeRoute.AddRange(BuildPoliceRoute(crime.property));
                policeWaypoint = ClosestPoliceWaypoint(policeRoute, policeCruiser.Position);
                if (policeAtProperty)
                {
                    policeWaypoint = policeRoute.Count;
                    StartPoliceOfficer(crime);
                }
            }
            if (policeDispatchId == 0 || policeCruiser == null || policeCruiser.Occupied || policeRoute.Count == 0)
                return;

            if (policeWaypoint >= policeRoute.Count)
            {
                policeCruiser.SetControls(0, 0, true);
                if (policeReturning)
                {
                    policeRoute.Clear();
                    policeCruiser.Reserved = false;
                    policeCruiser.Record.Capture(policeCruiser);
                    policeDispatchId = 0;
                    policeReturning = policeAtProperty = policeOfficerDone = false;
                    policeCase = null;
                }
                else if (!policeAtProperty)
                {
                    policeAtProperty = true;
                    Campaign.MarkPoliceOnScene(policeDispatchId);
                    StartPoliceOfficer(policeCase);
                }
                else if (policeOfficerDone && Time.unscaledTime >= policeOfficerReleaseAt)
                {
                    policeOfficer?.Dispose();
                    policeOfficer = null;
                    policeReturning = true;
                    policeRoute.Reverse();
                    policeRoute.Add(CountyPortfolio.PoliceStation);
                    policeWaypoint = 0;
                }
                return;
            }

            Vector3 target = policeRoute[Mathf.Min(policeWaypoint, policeRoute.Count - 1)];
            Vector3 deltaToTarget = target - policeCruiser.Position;
            deltaToTarget.y = 0;
            if (deltaToTarget.magnitude < 3.0f)
            {
                policeWaypoint++;
                if (policeWaypoint >= policeRoute.Count) return;
                target = policeRoute[policeWaypoint];
                deltaToTarget = target - policeCruiser.Position;
                deltaToTarget.y = 0;
            }

            Vector3 forward = policeCruiser.Heading * Vector3.forward;
            float angle = Vector3.SignedAngle(forward, deltaToTarget.normalized, Vector3.up);
            float steer = Mathf.Clamp(angle / 35f, -1f, 1f);
            float distance = deltaToTarget.magnitude;
            bool braking = Mathf.Abs(angle) > 72f && policeCruiser.Speed > 3.2f || distance < 4.4f && policeCruiser.Speed > 2.2f;
            float throttle = Mathf.Abs(angle) > 105f ? .18f : Mathf.Abs(angle) > 54f ? .48f : .84f;
            if (braking) throttle = 0;
            policeCruiser.SetControls(throttle, steer, braking);
        }

        private List<Vector3> BuildPoliceRoute(PropertyId property)
        {
            var route = new List<Vector3>();
            Add(CountyPortfolio.PoliceStation + new Vector3(-22, 0, -17));
            Add(new Vector3(1430, 0, 78));
            Add(new Vector3(1430, 0, 27));
            if (property == PropertyId.LuxuryHotel)
            {
                Add(new Vector3(1350, 0, 27));
                Add(CountyPortfolio.PoliceArrivalPosition(property));
            }
            else if (property == PropertyId.BusinessHotel)
            {
                Add(new Vector3(1250, 0, 27));
                Add(new Vector3(1250, 0, -1));
                Add(new Vector3(1170, 0, 0));
                Add(new Vector3(1010, 0, 2));
                Add(new Vector3(850, 0, 3));
                Add(new Vector3(850, 0, 28));
                Add(new Vector3(850, 0, 58));
                Add(new Vector3(849, 0, 50));
                Add(CountyPortfolio.PoliceArrivalPosition(property));
            }
            else
            {
                Add(new Vector3(1420, 0, -29));
                Add(new Vector3(1430, 0, -1));
                int highwayPoint = 17;
                int lastHighwayPoint = property == PropertyId.BudgetHotel ? 8 : 0;
                for (int index = highwayPoint - 1; index >= lastHighwayPoint; index--)
                    Add(ForestRegion.Highway[index]);
                if (property == PropertyId.BudgetHotel)
                {
                    Add(new Vector3(526, 0, -51));
                    Add(new Vector3(529, 0, -45));
                    Add(new Vector3(532, 0, -37));
                    Add(CountyPortfolio.PoliceArrivalPosition(property));
                }
                else
                {
                    for (int index = ForestLayout.Road.Length - 2; index >= 6; index--)
                        Add(ForestLayout.Road[index]);
                    Add(new Vector3(9, 0, -39));
                    Add(new Vector3(13, 0, -34));
                    Add(new Vector3(16, 0, -28));
                    Add(new Vector3(12.7f, 0, -21));
                    Add(CountyPortfolio.PoliceArrivalPosition(property));
                }
            }
            return route;

            void Add(Vector3 point)
            {
                if (route.Count == 0 || Vector2.Distance(new Vector2(route[^1].x, route[^1].z), new Vector2(point.x, point.z)) > .3f)
                    route.Add(point);
            }
        }

        private void UpdateRespondingOfficer(float delta)
        {
            if (policeOfficer == null || policeCase == null || policeOfficerDone) return;
            policeOfficerElapsed += Mathf.Max(0, delta);
            if (policeOfficerElapsed > 120f)
            {
                Campaign.MarkPoliceNavigationFailed(policeDispatchId);
                policeOfficerDone = true;
                policeOfficerReleaseAt = Time.unscaledTime + 5f;
                securityFeedback = policeCase.outcome;
                securityFeedbackUntil = Time.unscaledTime + 7f;
                return;
            }
            if (policeFootWaypoint >= policeFootRoute.Count)
            {
                policeOfficer.Move(Vector3.zero, delta);
                policeOfficerDone = true;
                policeOfficerReleaseAt = Time.unscaledTime + 5f;
                Campaign.MarkPoliceArrived(policeDispatchId);
                securityFeedback = policeCase.outcome;
                securityFeedbackUntil = Time.unscaledTime + 7f;
                return;
            }
            Vector3 target = policeFootRoute[policeFootWaypoint];
            Vector3 remaining = target - policeOfficer.Position;
            remaining.y = 0;
            if (remaining.magnitude < 1.05f)
            {
                policeFootWaypoint++;
                policeOfficer.Move(Vector3.zero, delta);
                return;
            }
            policeOfficer.Move(MotelWalker.Toward(policeOfficer.Position, target, MotelWalker.WalkSpeed), delta);
        }

        private void StartPoliceOfficer(RegionalCrimeCase crime)
        {
            if (crime == null || policeOfficer != null) return;
            Vector3 officerStart = policeCruiser != null ? policeCruiser.ExitPoint(true) :
                CountyPortfolio.PoliceArrivalPosition(crime.property);
            if (policeCruiser == null) officerStart.y = crime.position.y;
            policeOfficer = new MotelWalker(transform, "Receptionist", officerStart,
                personaId: "county-officer:" + crime.id);
            policeOfficerElapsed = 0;
            policeOfficer.SetHeading(Quaternion.LookRotation((crime.position - officerStart).normalized));
            policeFootRoute.Clear();
            switch (crime.property)
            {
                case PropertyId.BudgetHotel:
                    Add(ForestRegion.Hotel + new Vector3(0, 0, -7.7f));
                    Add(ForestRegion.Hotel + new Vector3(0, 0, 7.5f));
                    break;
                case PropertyId.BusinessHotel:
                    Add(EvergreenLayout.Origin + new Vector3(0, 0, EvergreenLayout.Front + .8f));
                    Add(EvergreenLayout.Origin + new Vector3(0, 0, -8.5f));
                    Add(EvergreenLayout.Origin + new Vector3(0, 0, EvergreenLayout.Hall));
                    Add(new Vector3(crime.position.x, 0, EvergreenLayout.Origin.z + EvergreenLayout.Hall));
                    break;
                case PropertyId.LuxuryHotel:
                    Add(UpscaleHotelLayout.Origin + new Vector3(0, 0, UpscaleHotelLayout.Front - .8f));
                    Add(UpscaleHotelLayout.Origin + new Vector3(0, 0, -21f));
                    break;
                default:
                    Add(MotelWorld.OfficeApproach);
                    break;
            }
            Add(crime.position);
            policeFootWaypoint = 0;

            void Add(Vector3 point)
            {
                if (policeFootRoute.Count == 0 || MotelWalker.Distance(policeFootRoute[^1], point) > .5f)
                    policeFootRoute.Add(point);
            }
        }

        private static int ClosestPoliceWaypoint(List<Vector3> route, Vector3 position)
        {
            if (route == null || route.Count == 0) return 0;
            int closest = 0;
            float best = float.MaxValue;
            for (int index = 0; index < route.Count; index++)
            {
                float distance = MotelWalker.Distance(route[index], position);
                if (distance < best) { best = distance; closest = index; }
            }
            return best < 4f ? closest + 1 : closest;
        }

        private bool CrimeSceneIsActive(PropertyId property) => property switch
        {
            PropertyId.BudgetHotel => IsAtRiversideSite,
            PropertyId.BusinessHotel => IsAtEvergreenSite,
            PropertyId.LuxuryHotel => IsAtUpscaleSite,
            _ => !IsAtRiversideSite && !IsAtEvergreenSite && !IsAtUpscaleSite
        };

        private void ReleaseCrimeSuspect()
        {
            crimeSuspect?.Dispose();
            crimeSuspect = null;
            crimeSuspectId = 0;
        }

        private void HandleCrimeResponse(CrimeResponse response)
        {
            RegionalCrimeCase crime = Campaign.ActiveCrime;
            if (crime == null || crime.status != (int)RegionalCrimeStatus.Open || crime.decisionApplied) return;
            bool succeeded = Campaign.RespondToCrime(crime.id, response);
            if (!succeeded)
            {
                securityFeedback = response == CrimeResponse.ReviewFootage
                    ? "Install a security camera system to review footage." : "That response is unavailable.";
                securityFeedbackUntil = Time.unscaledTime + 3.5f;
                return;
            }

            securityFeedback = crime.outcome;
            securityFeedbackUntil = Time.unscaledTime + 5f;
            if (response == CrimeResponse.Confront && crime.outcome.Contains("fled"))
                crimeSuspectFleeing = true;
            if (crimeInteraction && response != CrimeResponse.ReviewFootage)
            {
                crimeInteraction = false;
                SetActorPause(false);
            }
        }

        private void DrawCrimeInteraction(Rect screen, float scale)
        {
            RegionalCrimeCase crime = Campaign.ActiveCrime;
            if (crime == null)
            {
                crimeInteraction = false;
                SetActorPause(false);
                return;
            }
            if (crime.status != (int)RegionalCrimeStatus.Open || crime.decisionApplied)
            {
                crimeInteraction = false;
                SetActorPause(false);
                return;
            }
            Rect panel = DrawOverlay(screen, 310 * scale, scale);
            float x = panel.x + 18 * scale, width = panel.width - 36 * scale;
            GUI.Label(new Rect(x, panel.y + 12 * scale, width, 38 * scale), crime.title + " incident", title);
            GUI.Label(new Rect(x, panel.y + 52 * scale, width, 38 * scale),
                crime.tutorialCase
                    ? "This is a practice incident. It cannot change your inventory, cash, reputation, or criminal record."
                    : $"The suspect took {crime.quantity} {crime.itemName} from {CountyPortfolio.PropertyName(crime.property)}.", detail);
            GUI.Label(new Rect(x, panel.y + 92 * scale, width, 38 * scale),
                crime.evidenceAvailable ? "A security guard or camera recorded the incident." : "No camera evidence is available.", label);
            if (DrawButton(new Rect(x, panel.y + 138 * scale, width, 34 * scale), "Ask them to return the goods"))
                HandleCrimeResponse(CrimeResponse.Confront);
            if (DrawButton(new Rect(x, panel.y + 178 * scale, width, 34 * scale), "Call county police"))
                HandleCrimeResponse(CrimeResponse.Report);
            if (DrawButton(new Rect(x, panel.y + 218 * scale, width, 34 * scale),
                crime.tutorialCase ? "Ignore · dismiss practice incident" : "Ignore · record inventory loss"))
                HandleCrimeResponse(CrimeResponse.Ignore);
            bool before = GUI.enabled;
            GUI.enabled = before && !crime.tutorialCase && !Campaign.TutorialInProgress;
            if (DrawButton(new Rect(x, panel.y + 258 * scale, width, 34 * scale),
                crime.tutorialCase ? "Unavailable During Tutorial" : "Keep proceeds · commit cover-up"))
                HandleCrimeResponse(CrimeResponse.CoverUp);
            GUI.enabled = before;
        }

        private void DrawSecurityManagement(Rect view, float scale)
        {
            float width = view.width - 20 * scale;
            float x = view.x, y = view.y;
            var property = CountyPortfolio.Offers[countyProperty];
            GUI.Label(new Rect(x, y, width, 25 * scale), property.Name + " · Security and incident response", countyBodyStyle);
            if (DrawButton(new Rect(x, y + 29 * scale, width, 29 * scale), "Change property · " + property.Name))
            {
                for (int attempt = 0; attempt < CountyPortfolio.Offers.Length; attempt++)
                {
                    countyProperty = (countyProperty + 1) % CountyPortfolio.Offers.Length;
                    if (Campaign.Owned(countyProperty)) break;
                }
            }

            int tier = Campaign.SecurityTier(property.Id);
            bool guard = Campaign.HasSecurityGuard(property.Id);
            bool insured = Campaign.Insured(property.Id);
            GUI.Label(new Rect(x, y + 63 * scale, width, 40 * scale),
                $"Cameras / alarms · {SecurityLevelName(tier)}     Guard · {(guard ? "on shift" : "not hired")}\nInsurance · {(insured ? "active · daily premium" : "not insured")}", detail);
            string nextSecurityLayer = tier switch { 0 => "cameras", 1 => "alarms", _ => "access control" };
            string upgrade = Campaign.TutorialInProgress ? "Unavailable During Tutorial" :
                tier >= 3 ? "Security system fully upgraded" : $"Install {nextSecurityLayer} · ${150 + tier * 110}";
            bool canInvest = !Campaign.TutorialInProgress && tier < 3;
            GUI.enabled = canInvest;
            if (DrawButton(new Rect(x, y + 108 * scale, width * .56f, 32 * scale), upgrade) && tier < 3 && Campaign.UpgradeSecurity(property.Id))
                securityFeedback = "Security investment installed. Incident risk is lower and footage can identify suspects.";
            GUI.enabled = !Campaign.TutorialInProgress;
            if (DrawButton(new Rect(x + width * .58f, y + 108 * scale, width * .42f, 32 * scale), insured ? "End insurance" : "Insure business") &&
                Campaign.ToggleBusinessInsurance(property.Id))
                securityFeedback = insured ? "Business insurance cancelled." : "Business insurance activated; premiums are recorded in operating expenses.";
            GUI.enabled = true;

            RegionalCrimeCase crime = Campaign.ActiveCrime;
            float cardY = y + 150 * scale;
            if (crime == null)
            {
                GUI.Label(new Rect(x, cardY, width, 50 * scale), "No open incidents. Reports and long-term criminal history remain saved in this campaign.", countyBodyStyle);
            }
            else
            {
                GUI.Label(new Rect(x, cardY, width, 32 * scale),
                    $"ACTIVE CASE #{crime.id} · {crime.title} · {CountyPortfolio.PropertyName(crime.property)}", detail);
                GUI.Label(new Rect(x, cardY + 31 * scale, width, 43 * scale),
                    $"Inventory discrepancy: {crime.quantity} {crime.itemName} · estimated loss ${crime.loss:N0}\n{crime.outcome ?? "Suspect is at the property; approach to speak with them."}", countyBodyStyle);
                float buttonY = cardY + 78 * scale;
                if (crime.status == (int)RegionalCrimeStatus.PoliceEnRoute)
                    GUI.Label(new Rect(x, buttonY, width, 32 * scale),
                        $"County patrol dispatched · ETA {Mathf.Max(0, crime.responseMinute - Campaign.ClockMinute)} game minutes\nOfficers are driving to the property.", detail);
                else if (crime.status == (int)RegionalCrimeStatus.ResponseInProgress)
                    GUI.Label(new Rect(x, buttonY, width, 32 * scale),
                        "County officer is on scene and approaching the suspect.", detail);
                else
                {
                    float half = (width - 8 * scale) * .5f;
                    if (DrawButton(new Rect(x, buttonY, half, 31 * scale), "Document and report"))
                        HandleCrimeResponse(CrimeResponse.Report);
                    if (DrawButton(new Rect(x + half + 8 * scale, buttonY, half, 31 * scale), "Accept loss"))
                        HandleCrimeResponse(CrimeResponse.Ignore);
                    if (Campaign.SecurityTier(crime.property) > 0 && DrawButton(new Rect(x, buttonY + 37 * scale, half, 31 * scale), "Review footage"))
                        HandleCrimeResponse(CrimeResponse.ReviewFootage);
                    bool coverEnabled = GUI.enabled;
                    GUI.enabled = coverEnabled && !crime.tutorialCase && !Campaign.TutorialInProgress;
                    if (DrawButton(new Rect(x + half + 8 * scale, buttonY + 37 * scale, half, 31 * scale),
                        crime.tutorialCase ? "Unavailable During Tutorial" : "Cover it up · illegal"))
                        HandleCrimeResponse(CrimeResponse.CoverUp);
                    GUI.enabled = coverEnabled;
                }
            }

            float statsY = view.y + view.height - 34 * scale;
            Fill(new Rect(x, statsY - 5 * scale, width, 1.2f * scale), CountyGold);
            GUI.Label(new Rect(x, statsY, width, 32 * scale),
                $"Community {Campaign.CommunityReputation} · Police trust {Campaign.LawEnforcementTrust} · Criminal history {Campaign.CriminalRecord} · Arrests {Campaign.Arrests}", countyBodyStyle);
            if (Time.unscaledTime < securityFeedbackUntil && !string.IsNullOrEmpty(securityFeedback))
                GUI.Label(new Rect(x, statsY - 32 * scale, width, 28 * scale), securityFeedback, countyStatusStyle);

            float logTop = cardY + 157 * scale;
            if (crime != null && (crime.status == (int)RegionalCrimeStatus.PoliceEnRoute ||
                crime.status == (int)RegionalCrimeStatus.ResponseInProgress))
                logTop = cardY + 114 * scale;
            GUI.Label(new Rect(x, logTop, width, 19 * scale), "RECENT INCIDENT LOG", countyStatusStyle);
            int shown = 0;
            for (int index = Campaign.CrimeHistory.Count - 1; index >= 0 && shown < 2; index--)
            {
                RegionalCrimeCase item = Campaign.CrimeHistory[index];
                if (item == null) continue;
                string summary = $"{MotelService.DisplayTime(item.openedMinute)} · {CountyPortfolio.PropertyName(item.property)} · {item.title}";
                GUI.Label(new Rect(x, logTop + (20 + shown * 23) * scale, width, 22 * scale), summary, countyStatusStyle);
                shown++;
            }
        }

        private static string SecurityLevelName(int tier) => tier switch
        {
            0 => "No cameras", 1 => "Camera coverage", 2 => "Cameras + alarms", _ => "Access control + alarms"
        };

        private void DrawCrimeBanner(Rect screen, float margin, float scale)
        {
            if (caretaker == null || Modal || Driving) return;
            RegionalCrimeCase crime = Campaign.ActiveCrime;
            if (crime != null)
            {
                bool sameSite = CrimeSceneIsActive(crime.property);
                if (sameSite && crime.status == (int)RegionalCrimeStatus.Open && !crime.decisionApplied &&
                    crimeSuspect != null && MotelWalker.Distance(caretaker.Position, crimeSuspect.Position) < 3.3f)
                {
                    Rect prompt = new Rect((screen.width - 420 * scale) * .5f, screen.height - margin - 49 * scale,
                        420 * scale, 32 * scale);
                    Fill(prompt, Ink);
                    GUI.Label(new Rect(prompt.x + 9 * scale, prompt.y, prompt.width - 18 * scale, prompt.height),
                        $"{crime.title} · Press {Binding(Control.Interact)} to speak with the suspect", detail);
                }
                else if (sameSite && crime.status == (int)RegionalCrimeStatus.PoliceEnRoute)
                    GUI.Label(new Rect(margin, screen.height - margin - 35 * scale, 520 * scale, 30 * scale),
                        $"County police dispatched · ETA {Mathf.Max(0, crime.responseMinute - Campaign.ClockMinute)} game minutes", detail);
                else if (sameSite && crime.status == (int)RegionalCrimeStatus.ResponseInProgress)
                    GUI.Label(new Rect(margin, screen.height - margin - 35 * scale, 500 * scale, 30 * scale),
                        "County officer on scene · responding to the suspect", detail);
                else if (sameSite)
                    GUI.Label(new Rect(margin, screen.height - margin - 35 * scale, 480 * scale, 30 * scale),
                        $"Security alert · {crime.title} reported · review County Map → Security", detail);
            }
            if (Time.unscaledTime < securityFeedbackUntil && !string.IsNullOrEmpty(securityFeedback))
            {
                Rect toast = new Rect((screen.width - 600 * scale) * .5f,
                    screen.height - margin - 91 * scale, 600 * scale, 44 * scale);
                Fill(toast, Ink);
                GUI.Label(new Rect(toast.x + 10 * scale, toast.y + 4 * scale,
                    toast.width - 20 * scale, toast.height - 8 * scale), securityFeedback, detail);
            }
        }
    }
}
