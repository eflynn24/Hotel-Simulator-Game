using UnityEngine;
using static DesertLantern.EvergreenLayout;

namespace DesertLantern
{
    public sealed partial class PropertyView
    {
        private void DrawEvergreenRooms(Rect area, float scale)
        {
            var hotel = Campaign.Evergreen();
            float width = area.width - 20 * scale;
            countyScroll = GUI.BeginScrollView(area, countyScroll, new Rect(0, 0, width, (44 + RoomCount * 39) * scale));
            GUI.Label(new Rect(0, 0, width, 30 * scale), $"Reputation {hotel.reputation}% · {hotel.completed} stays completed", detail);
            for (int room = 0; room < RoomCount; room++)
            {
                var record = Campaign.PhysicalRoom(PropertyId.BusinessHotel, room);
                float y = (36 + room * 39) * scale;
                GUI.Label(new Rect(0, y, width - 93 * scale, 17 * scale),
                    $"{Number(room)} · {Category(Tier(room) + 1)} · ${Rate(room) + hotel.suiteLevel * 12}/night", detail);
                GUI.Label(new Rect(0, y + 16 * scale, width - 93 * scale, 17 * scale),
                    (record.guest ?? record.state.ToString()) + (record.requested ? " · Service due" : ""), settingsLabelStyle);
                var button = new Rect(width - 94 * scale, y + 2 * scale, 94 * scale, 27 * scale);
                if (record.state == CountyPortfolio.RoomState.Occupied)
                {
                    if (DrawButton(button, "Check out") && Campaign.CheckOutPhysicalRoom(PropertyId.BusinessHotel, room))
                    {
                        lodgeDepartures.Enqueue(room);
                        lodgeVisits.Remove(room);
                        Campaign.Save();
                    }
                }
                else if (DrawButton(button, "Walk to room"))
                {
                    SetHotelComputer(false, PropertyId.BusinessHotel);
                    WalkToEvergreen(Origin + Approach(room));
                }
            }
            GUI.EndScrollView();
        }
    }
}
