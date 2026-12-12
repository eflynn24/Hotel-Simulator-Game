using UnityEngine;

namespace DesertLantern
{
    internal sealed class ValetLot
    {
        public readonly PropertyId Property;
        public readonly Vector3 Station, DropOff, Pickup, Approach;
        public readonly Quaternion CurbHeading, PickupHeading;
        public readonly Vector3[] Bays;
        public readonly Quaternion BayHeading;

        public ValetLot(PropertyId property)
        {
            Property = property;
            if (property == PropertyId.BusinessHotel)
            {
                Vector3 lodge = EvergreenLayout.Origin;
                Station = lodge + new Vector3(4.9f, 0, -14.35f);
                DropOff = lodge + new Vector3(-5.65f, 0, -19.45f);
                Pickup = lodge + new Vector3(3.5f, 0, -24.05f);
                PickupHeading = Quaternion.Euler(0, 90, 0);
                Approach = lodge + new Vector3(-5.65f, 0, -31.8f);
                CurbHeading = BayHeading = Quaternion.identity;
                Bays = new Vector3[12];
                for (int i = 0; i < Bays.Length; i++)
                    Bays[i] = lodge + new Vector3(-19.25f + i * 3.5f, 0, -29.13f);
                return;
            }
            bool motel = property == PropertyId.RoadsideMotel;
            Vector3 origin = motel ? Vector3.zero : ForestRegion.Hotel;
            Station = origin + (motel ? new Vector3(-12.3f, 0, 1.7f) : new Vector3(5.5f, 0, -7f));
            DropOff = origin + (motel ? new Vector3(-18.5f, 0, -5.6f) : new Vector3(-8.5f, 0, -11.4f));
            Pickup = origin + (motel ? new Vector3(-8.5f, 0, -15.8f) : new Vector3(8.1f, 0, -11.4f));
            Approach = DropOff + Vector3.back * 10.7f;
            CurbHeading = PickupHeading = Quaternion.identity;
            BayHeading = Quaternion.identity;
            Bays = new Vector3[motel ? 5 : 8];
            for (int i = 0; i < Bays.Length; i++)
                Bays[i] = origin + (motel ? new Vector3(-15.0f + i * 4.1f, 0, -23.2f) :
                    new Vector3(-12.25f + i * 3.5f, 0, -24.8f));
        }

        public bool InRange(Vector3 point) => MotelWalker.Distance(Station, point) < 62;

        public bool AtBay(PlayerCar car, int bay) => bay >= 0 && bay < Bays.Length &&
            AtPose(car, Bays[bay], BayHeading, .95f);

        public static bool AtPose(PlayerCar car, Vector3 point, Quaternion rotation, float tolerance) =>
            MotelWalker.Distance(car.Position, point) <= tolerance &&
            Mathf.Abs(Mathf.DeltaAngle(car.Heading.eulerAngles.y, rotation.eulerAngles.y)) < 21f &&
            Mathf.Abs(car.Speed) < .2f;
    }

    internal sealed partial class MotelWorld
    {
        public void BuildValetLot(ValetLot lot)
        {
            if (lot.Property == PropertyId.RoadsideMotel)
            {
                Box("Valet curb lane", new Vector3(-18.5f, -.074f, -9.9f), new Vector3(4.2f, .16f, 18),
                    asphalt, GroundLayer);
                Box("Valet parking apron", new Vector3(-5.9f, -.074f, -21.9f), new Vector3(24, .16f, 16),
                    asphalt, GroundLayer);
                if (nativeEnvironment != null)
                    foreach (LODGroup scenery in nativeEnvironment.GetComponentsInChildren<LODGroup>())
                    {
                        Vector3 at = scenery.transform.position;
                        if (at.x > -17.9f && at.x < 6.1f && at.z > -29.9f && at.z < -13.9f)
                            scenery.gameObject.SetActive(false);
                    }
            }
            var parent = Node($"{CountyPortfolio.PropertyName(lot.Property)} valet station", Vector3.zero);
            var gold = new Color32(231, 207, 153, 255);
            var marking = Surface(gold, .78f, 13);
            MarkCurb(lot.DropOff, lot.CurbHeading);
            MarkCurb(lot.Pickup, lot.PickupHeading);
            for (int i = 0; i < lot.Bays.Length; i++)
            {
                Vector3 bay = lot.Bays[i];
                Stripe(bay + Vector3.left * 1.38f, .085f, 5.2f);
                Stripe(bay + Vector3.right * 1.38f, .085f, 5.2f);
                Stripe(bay + Vector3.forward * 2.6f, 2.76f, .085f);
                BuildRegionalSign(parent, $"P{i + 1:00}", bay + new Vector3(0, .38f, 2.85f),
                    .81f, .32f, gold);
            }
            BuildRegionalSign(parent, "VALET", lot.Station + Vector3.up * 1.4f, 1.42f, .45f, gold);
            BuildRegionalSign(parent, "DROP OFF", lot.DropOff + new Vector3(-1.75f, .7f, 1.7f), 1.4f, .34f, gold);
            BuildRegionalSign(parent, "PICKUP", lot.Pickup + new Vector3(-1.75f, .7f, 1.7f), 1.4f, .34f, gold);

            void MarkCurb(Vector3 at, Quaternion heading)
            {
                Stripe(at + heading * Vector3.left * 1.25f, .095f, 4.8f, heading);
                Stripe(at + heading * Vector3.right * 1.25f, .095f, 4.8f, heading);
                Stripe(at + heading * Vector3.forward * 2.4f, 2.5f, .095f, heading);
            }

            void Stripe(Vector3 at, float width, float length, Quaternion? heading = null)
            {
                var stripe = Box("Valet stall paint", at + Vector3.up * .018f, new Vector3(width, .007f, length), marking);
                if (heading.HasValue)
                    stripe.transform.rotation = heading.Value;
                stripe.GetComponent<Collider>().enabled = false;
            }
        }

        public PlayerCar CreateRegionalVehicle(Vector3 at, Quaternion heading, string label, Color paint)
        {
            Transform node = Node(label, at);
            node.rotation = heading;
            var car = node.gameObject.AddComponent<PlayerCar>();
            car.Initialize(new MotelSedanVisual(node, paint, .886f), nativeEnvironment, VehicleProfile.Sedan(.886f), label);
            return car;
        }
    }
}
