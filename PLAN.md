# Motel simulator development plan

1. Build a playable daily loop. Check reservations and walk-ins into ready rooms, close the day, collect room revenue, and prepare rooms for the next guests.
2. Add operational choices. Balance cleaning, repairs, pest control, incident paperwork, and advertising against cash and daily work hours.
3. Connect progression to operations. Earn guest satisfaction, renovate rooms, and qualify for a luxury resort rating.
4. In a later iteration, expand guest stories, multi-night bookings, staffing, and resort amenities. Use playtesting to tune demand, prices, and workload.

The first version is a single-player terminal game with a local save. Run `python3 Game` from this folder. Use `python3 Game --new` to start a fresh game without loading the save. Saving afterward replaces the existing save.

## Browser prototype on WSL

From this folder, run `docker compose up --build -d` and open
[http://localhost:8080](http://localhost:8080). Select the motel marker on the
county map to visit the exterior. The browser prototype covers these two
scenes. The terminal version still runs with `python3 Game`.

Use `MOTEL_PORT=8081 docker compose up --build -d` if port 8080 is occupied.
Stop the container with `docker compose down`.

## Unity prototype

Open [Desert Lantern Unity](Desert%20Lantern%20Unity/README.md) in Unity 6.
The first Unity milestone ports the county map and the motel exterior as two
playable scenes. Build the front desk and port the management loop after
the exterior navigation is tested in the editor.

## Multiplayer and management roadmap

Implement and verify one milestone at a time. The current milestone is
night lighting, booked stays, visible shelf stock, a reception phone and
towel requests, and the first employee. The bellhop handles luggage and
the computer sells TV access and meals. Vacated rooms now require cleaning
and fresh bedding before reuse, with supplies and a shared laundry cycle.
Refunds and overbooking are still on the reception roadmap.
Desktop hosts accept browser players over WebSocket, including from the
local HTTP copy.

1. **LAN co-op** — Host or join a motel by local address, move together, and
   share the existing office, guest escorts, and room occupancy. Verify joins,
   late joins, and disconnects before expanding the simulation.
2. **Reception and reservations** — Start with stays, check-in and checkout,
   room assignments, and keys. Add nightly rates and security deposits,
   reservations, luggage pickup from cars, then cancellations, refunds, and
   overbooking. Start with in-game online bookings before choosing any
   external service.
3. **Housekeeping** — Make beds and change linens, vacuum and mop floors,
   disinfect surfaces, clean bathrooms and toilets, collect garbage and
   forgotten belongings, and wash, dry, and fold laundry.
4. **Maintenance and repairs** — Fix plumbing and clogged toilets, electrical
   systems and lighting, air conditioners and televisions. Address water
   damage and mold, and replace equipment that cannot be repaired.
5. **Inventory and supplies** — Track towels, bedding, cleaning supplies, and
   toiletries. Compare supplier price and quality, place orders, receive and
   unload deliveries, and stock vending machines.
6. **Finances** — Add money and an accounting ledger. Pay utilities, internet,
   employee wages, insurance, and operating expenses. Add loans, demand-based
   pricing based on occupancy, season, and events, and reinvestment in expansion.
7. **Day and night** — Add a shared clock and vary customers and incidents at
   night.
8. **Food service** — Add breakfast, room service, bars, and restaurants.
9. **Advanced guest requests** — Extend guest requests to meals, repairs,
   and special services after the basic stay and room-turnover loop works.

### Guest stay and room turnover

1. Checked-in guests can stay in rooms, call reception, or walk to the
   desk and ask for towels. Players answer the request and serve the guest.
2. Expand guest routines and requests beyond towels. The computer lists the
   request and room, and players use existing stock or order a delivery.
3. Checkout marks the room dirty. Players clear trash, wipe, vacuum, and
   replace bedding before another arrival can use it. The laundry station
   washes used linens and towels.
4. Verify the complete loop with two LAN players. One player can accept the
   request while another orders, unloads, delivers the item, or services
   the vacated room. Keep the host authoritative over request progress,
   inventory, and room availability.

### Current service prototype

The current build adds a shared cash balance, a nightly charge, and the
first luggage run. Each guest parks in an assigned bay; after escorting
them to a room, collect their suitcase from that car and carry it to the
room's rack. The prototype tracks these transactions for the current
play session. Eight furnished rooms, the upper stairs and balcony, and reception are walkable.

### Upcoming systems

1. **Reservation desk and calendar**. Unify walk-ins, advance online bookings,
   and telephone reservations in one availability ledger. Track dates,
   lengths of stay, preferences and special requests. Add cancellation,
   extensions, room reassignment, and cross-channel availability checks.
2. **Supply ordering**. Add a multi-product cart with quantities and bulk
   pricing, multiple orders in flight, delivery tracking, order history,
   and low-stock alerts. Keep deliveries and inventory consumption connected
   to guest requests and housekeeping.
3. **Guest requests and notebook**. Track a shared queue with guest IDs, room
   IDs, priorities, wait time, completion, cancellation, and exclusive
   assignment. Add guest name and room tags, request indicators and
   interaction menus. The portable manager notebook shows guests, tasks,
   arrivals, departures and deliveries, with pinning for requests.
4. **Customer service and telephone**. Expand item fulfillment to pillows and
   toiletries, alongside luggage and escorts. Add complaints, patience and
   satisfaction. Handle incoming reservations and guest requests, outgoing
   supplier calls, and missed-call history on the reception phone.
5. **Staffing**. Expand the bellhop into a shared staff task system, then add
   guest service attendants, housekeepers, and stockers. Add hiring,
   dismissal, wages and task priorities.


### Reception fit-out and key handoff

Use `reception.jpg` as the 3D design reference for the next reception pass.
Match the long cream counter, wood paneling, warm lighting, wall clock,
rate board and key cubbies with modelled props.

- Give each room a numbered key. At check-in, select and pick up the key
  from the reception rack, then hand it to the guest being checked in.
- Keep the guest's door locked until the correct key is handed over.
  The guest unlocks their assigned door on arrival. Track rack, player,
  and guest ownership on the LAN host so a key cannot be issued twice.
