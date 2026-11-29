using UnityEngine;

namespace DesertLantern
{
    internal sealed partial class MotelWorld
    {
        private Transform receptionFan;

        private void BuildReceptionFinish(Material walnut, Material honey, Material woodPanels)
        {
            Transform desk = ImportedLobbyModel("WalnutCounter", "Walnut hotel reception desk",
                new Vector3(-9.37f, .009f, 7.43f), new Vector3(-1f, 1f, 1f), 180f);
            TintImportedParts(desk, "Marble", LobbyCream);
            TintImportedParts(desk, "Lamp_Green", LobbyTeal, .28f);
            TintImportedParts(desk, "Bulb", LobbyCream, 1.7f);
            Light banker = WarmLight(new Vector3(-8.26f, 1.33f, 7.44f), 2.45f, .67f);
            banker.color = new Color(1f, .83f, .57f);

            for (int side = 0; side < 2; side++)
                Box("Lobby walnut baseboard", new Vector3(side == 0 ? -11.887f : -7.423f, .09f, 6.40f + ReceptionExtension / 2),
                    new Vector3(.054f, .16f, 4.52f + ReceptionExtension), walnut);
            Box("East wainscot cap", new Vector3(-7.425f, 1.055f, 6.4f + ReceptionExtension / 2),
                new Vector3(.079f, .058f, 4.49f + ReceptionExtension), honey);
            Box("Low waiting wall wood panels", new Vector3(-11.88f, .38f, 5.78f),
                new Vector3(.017f, .64f, 2.59f), woodPanels);

            var signPosition = new Vector3(-11.11f, 2.56f, 9.39f);
            Material enamel = Surface(LobbyClay, .21f, 17, .48f);
            enamel.SetColor("_EmissionColor", new Color(.26f, .054f, .027f));
            Box("Porcelain welcome sign body", signPosition, new Vector3(1.14f, .30f, .075f), enamel);
            LobbyLettering("WELCOME", signPosition + Vector3.back * .043f, .184f, LobbyCream);
            lobbyWelcomeGlow = WarmLight(signPosition + new Vector3(.04f, -.03f, -.19f), 2.46f, .62f);
            lobbyWelcomeGlow.color = new Color(1f, .26f, .13f);

            Vector3 strip = new Vector3(-9.72f, 2.864f, 7.31f);
            Transform fixture = ImportedLobbyModel("Fluorescent", "Twin fluorescent ceiling fixture", strip,
                new Vector3(1.33f, 1.33f, 1.32f));
            TintImportedParts(fixture, "_glass", LobbyCream, 1.22f);
            Box("Ceiling fixture backing", strip + new Vector3(0f, .006f, 0f), new Vector3(1.16f, .045f, .20f), dark);
            lobbyTaskLight = WarmLight(strip + Vector3.down * .22f, 5.5f, 1.05f);
            lobbyTaskLight.type = LightType.Spot;
            lobbyTaskLight.renderMode = LightRenderMode.ForcePixel;
            lobbyTaskLight.spotAngle = 117f;
            lobbyTaskLight.transform.rotation = Quaternion.Euler(90, 0, 0);
            lobbyTaskLight.color = new Color(1f, .94f, .80f);

            Light wallBounce = WarmLight(new Vector3(-10.07f, 2.48f, 6.07f), 4.1f, .27f);
            wallBounce.color = new Color(.78f, .86f, 1f);
        }
    }
}
