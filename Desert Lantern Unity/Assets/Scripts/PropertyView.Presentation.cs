using UnityEngine;

namespace DesertLantern
{
    public sealed partial class PropertyView
    {
        private const string CameraPreference = "DesertLantern.Camera.FirstPerson";
        private const string QualityPreference = "DesertLantern.GraphicsQuality";
        private static readonly string[] GraphicsModes = { "Low", "Balanced", "High" };
        private const float FirstPersonEyeHeight = 1.66f;
        private const float FirstPersonFieldOfView = 67f;
        private bool firstPerson;
        private bool firstPersonEyeReady;
        private float firstPersonEyeY;
        private int graphicsQuality;
        private float firstPersonPitch;
        private RoadsideColorGrade colorGrade;
        private Rect contextPrompt;
        private AudioSource outsideSound, insideSound, interactionSound;
        private AudioClip deskBell, keyJingle, interfaceTap;
        private float indoorAudio;

        private void LoadPresentationPreferences()
        {
            firstPerson = PlayerPrefs.GetInt(CameraPreference, 0) != 0;
            graphicsQuality = Mathf.Clamp(PlayerPrefs.GetInt(QualityPreference, 1), 0, GraphicsModes.Length - 1);
            ApplyGraphicsQuality();
        }

        private void ApplyGraphicsQuality()
        {
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowResolution = graphicsQuality == 2 ? ShadowResolution.High :
                graphicsQuality == 1 ? ShadowResolution.Medium : ShadowResolution.Low;
            QualitySettings.shadowDistance = graphicsQuality == 2 ? 68f : graphicsQuality == 1 ? 43f : 23f;
            QualitySettings.shadowCascades = graphicsQuality == 2 ? 4 : 2;
            QualitySettings.pixelLightCount = graphicsQuality == 2 ? 5 : graphicsQuality == 1 ? 3 : 2;
            QualitySettings.anisotropicFiltering = graphicsQuality == 0 ? AnisotropicFiltering.Disable : AnisotropicFiltering.Enable;
            if (view != null)
            {
                view.allowMSAA = graphicsQuality != 0;
                if (!isMap && !AtBudgetHotel && (lan == null || !lan.Dedicated))
                {
                    colorGrade ??= view.gameObject.AddComponent<RoadsideColorGrade>();
                    colorGrade.enabled = graphicsQuality > 0 && UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline == null;
                }
                QualitySettings.antiAliasing = graphicsQuality == 2 ? 4 : graphicsQuality == 1 ? 2 : 0;
            }
        }

        private void TogglePerspective()
        {
            firstPerson = !firstPerson;
            firstPersonEyeReady = false;
            PlayerPrefs.SetInt(CameraPreference, firstPerson ? 1 : 0);
            if (caretaker != null && !isMap && !AtBudgetHotel)
                PlaceCamera(1f);
        }

        private void InitializeMotelSounds()
        {
            if (lan != null && lan.Dedicated)
                return;
            outsideSound = AmbientLoop("DesertWind", .42f);
            insideSound = AmbientLoop("LobbyRoomTone", 0f);
            interactionSound = view.gameObject.AddComponent<AudioSource>();
            interactionSound.playOnAwake = false;
            deskBell = Resources.Load<AudioClip>("MotelAudio/CounterBell");
            keyJingle = Resources.Load<AudioClip>("MotelAudio/KeyHandoff");
            interfaceTap = Resources.Load<AudioClip>("MotelAudio/InterfaceTap");
        }

        private AudioSource AmbientLoop(string clip, float initialVolume)
        {
            var source = view.gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.clip = Resources.Load<AudioClip>("MotelAudio/" + clip);
            source.loop = true;
            source.volume = initialVolume;
            if (source.clip != null)
                source.Play();
            return source;
        }

        private void UpdateMotelSounds(bool inside, float delta)
        {
            if (insideSound == null)
                return;
            indoorAudio = Mathf.MoveTowards(indoorAudio, inside ? 1f : 0f, delta * 2.5f);
            outsideSound.volume = Mathf.Lerp(.42f, .10f, indoorAudio);
            insideSound.volume = indoorAudio * .55f;
        }

        private bool NearReceptionSeat => lan == null && caretaker.CanSit && InsideOffice(caretaker.Position) &&
            MotelWalker.Distance(caretaker.Position, MotelWorld.ReceptionSeat) < .94f;

        private void ToggleReceptionSeat()
        {
            if (caretaker.Sitting)
            {
                caretaker.Stand();
                return;
            }
            if (!NearReceptionSeat)
                return;
            walkRoute.Clear();
            caretaker.Sit(MotelWorld.ReceptionSeat);
        }

        private void DrawContextPrompt(Rect screen, float ledgerTop, float scale)
        {
            contextPrompt = default;
            var prompt = new Rect(screen.center.x - 119 * scale, ledgerTop - 34 * scale, 238 * scale, 26 * scale);
            int room = Driving ? NoRoom : NearRoom();
            if (room != NoRoom)
            {
                string door = (Service.OpenDoors & (1 << room)) != 0 ? "Close door" : "Open door";
                contextPrompt = prompt;
                if (MotelHudButton(contextPrompt, $"F  ·  {door} {room + 101}", scale))
                    RequestDoor(room);
                return;
            }
            if (hudActionPrompt.width > 0 || !InsideOffice(caretaker.Position))
                return;
            string hint = null;
            if (GuestWaiting && deskCheckInApproved && AtKeyCounter(caretaker.Position))
                hint = "Take room key";
            else if (GuestWaiting && deskCheckInApproved && MotelWalker.Distance(caretaker.Position, guest.Position) < 1.4f)
                hint = "Hand over room key";
            else if (GuestToServe(caretaker.Position) != NoRoom)
                hint = "Talk to guest";
            else if (AtComputer(caretaker.Position))
                hint = "Use reception computer";
            bool seatPrompt = hint == null && (caretaker.Sitting || NearReceptionSeat);
            if (hint == null && !seatPrompt)
                return;
            contextPrompt = prompt;
            string label = seatPrompt ? caretaker.Sitting ? "F  ·  Stand up" : "F  ·  Sit down" : $"E  ·  {hint}";
            if (!MotelHudButton(contextPrompt, label, scale))
                return;
            if (seatPrompt)
                ToggleReceptionSeat();
            else
            {
                caretaker.Stand();
                Interact();
            }
        }

        private void PlayMotelSound(AudioClip clip, float gain)
        {
            if (interactionSound != null && clip != null)
                interactionSound.PlayOneShot(clip, gain);
        }
    }
}
