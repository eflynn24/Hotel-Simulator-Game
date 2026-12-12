using UnityEngine;
using UnityEngine.SceneManagement;

namespace DesertLantern
{
    internal static class PropertyTravelManager
    {
        private static PropertyId pendingProperty;
        private static Vector3? pendingOpenWorldPosition;

        public static void Reset()
        {
            pendingProperty = PropertyId.None;
            pendingOpenWorldPosition = null;
        }

        public static bool Visit(PropertyId property)
        {
            int slot = CountyPortfolio.MapSlot(property);
            if (slot < 0 || CountyPortfolio.Offers[slot].Layout == PropertyLayout.Dashboard)
                return false;
            pendingProperty = property;
            pendingOpenWorldPosition = null;
            SceneManager.LoadScene("ForestMotel");
            return true;
        }

        public static void ResumeOpenWorld(Vector3 position)
        {
            pendingProperty = PropertyId.RoadsideMotel;
            pendingOpenWorldPosition = position;
            SceneManager.LoadScene("ForestMotel");
        }

        public static Vector3? TakeOpenWorldPosition()
        {
            Vector3? position = pendingOpenWorldPosition;
            pendingOpenWorldPosition = null;
            return position;
        }

        public static PropertyId Arrive()
        {
            PropertyId property = pendingProperty == PropertyId.None ? PropertyId.RoadsideMotel : pendingProperty;
            pendingProperty = PropertyId.None;
            return property;
        }

        public static void ReturnToCounty()
        {
            Reset();
            SceneManager.LoadScene("CountyMap");
        }
    }
}
