using System.Collections.Generic;
using UnityEngine;

namespace DesertLantern
{
    public sealed partial class PropertyView
    {
        private readonly List<CityBusinessEntrance> cityEntrances = new();
        private string cityAcquisitionId;

        private CityBusinessEntrance NearbyCityEntrance(float range = 2.35f)
        {
            if (caretaker == null || Driving) return null;
            CityBusinessEntrance nearest = null;
            float best = range;
            foreach (CityBusinessEntrance entrance in cityEntrances)
            {
                if (entrance == null) continue;
                float distance = Vector2.Distance(new Vector2(caretaker.Position.x, caretaker.Position.z),
                    new Vector2(entrance.PromptPosition.x, entrance.PromptPosition.z));
                if (distance > best) continue;
                best = distance;
                nearest = entrance;
            }
            return nearest;
        }

        private bool InteractWithCityBusiness()
        {
            if (AtUpscaleHotel)
                return InteractWithUpscale();
            CityBusinessEntrance entrance = NearbyCityEntrance();
            if (entrance != null)
            {
                entrance.Toggle();
                return true;
            }
            if (caretaker == null || Driving) return false;
            foreach (CityBusinessSite site in CityBusinessLayout.Sites)
            {
                Vector3 offset = caretaker.Position - site.Position;
                if (Mathf.Abs(offset.x) > site.Footprint.x * .5f || Mathf.Abs(offset.z) > site.Footprint.y * .5f ||
                    Mathf.Abs(offset.y) > 3.1f || site.PublicFacility || Campaign.CityOwned(site.Id))
                    continue;
                cityAcquisitionId = site.Id;
                walkRoute.Clear();
                SetActorPause(true);
                return true;
            }
            return false;
        }

        private bool ToggleCityDoor()
        {
            CityBusinessEntrance entrance = NearbyCityEntrance();
            if (entrance == null) return false;
            entrance.Toggle();
            return true;
        }

        private void DrawCityAcquisition(Rect screen, float scale)
        {
            if (!CityBusinessLayout.TryGet(cityAcquisitionId, out CityBusinessSite business))
            {
                cityAcquisitionId = null;
                SetActorPause(false);
                return;
            }
            Rect panel = DrawOverlay(screen, 238 * scale, scale);
            float x = panel.x + 16 * scale, width = panel.width - 32 * scale;
            GUI.Label(new Rect(x, panel.y + 9 * scale, width, 43 * scale), business.Name, title);
            GUI.Label(new Rect(x, panel.y + 56 * scale, width, 24 * scale),
                $"{business.Classification} · {CityBusinessLayout.DistrictName(business.District)}", detail);
            GUI.Label(new Rect(x, panel.y + 85 * scale, width, 52 * scale), business.Description, label);
            GUI.Label(new Rect(x, panel.y + 140 * scale, width, 44 * scale),
                Campaign.TutorialInProgress
                    ? $"Purchase price ${business.Price:N0} · Group funds ${Campaign.Funds:N0}\nUnavailable after the tutorial · building shell only"
                    : $"Purchase price ${business.Price:N0} · Group funds ${Campaign.Funds:N0}\nDevelopment status: building shell only", label);
            bool before = GUI.enabled;
            GUI.enabled &= Campaign.CanAcquireCityBusiness(business.Id);
            if (DrawButton(new Rect(x, panel.y + 188 * scale, width, 34 * scale),
                Campaign.TutorialInProgress ? "Unavailable During Tutorial" : "Acquire site") && Campaign.AcquireCityBusiness(business.Id))
            {
                cityAcquisitionId = null;
                SetActorPause(false);
            }
            GUI.enabled = before;
            if (DrawButton(new Rect(x, panel.y + 231 * scale, width, 30 * scale), "Close"))
            {
                cityAcquisitionId = null;
                SetActorPause(false);
            }
        }

        private void DrawCityDoorPrompt(Rect screen, float margin, float scale)
        {
            CityBusinessEntrance entrance = NearbyCityEntrance(3.3f);
            if (entrance == null) return;
            Rect prompt = new Rect(margin, screen.height - margin - 68 * scale, Mathf.Min(440 * scale, screen.width - margin * 2), 29 * scale);
            Fill(prompt, Ink);
            GUI.Label(new Rect(prompt.x + 9 * scale, prompt.y, prompt.width - 18 * scale, prompt.height),
                $"{entrance.BusinessName}  ·  Press {Binding(Control.Interact)} to open or close the door", detail);
        }
    }
}
