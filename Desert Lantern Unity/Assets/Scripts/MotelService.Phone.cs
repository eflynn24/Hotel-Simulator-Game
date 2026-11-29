using Unity.Netcode;

namespace DesertLantern
{
    internal partial struct MotelService
    {
        // Kept in the save record so older properties and bookings remain readable.
        private ulong bookingPhoneOwner;
        private int missedBookingMinute;

        public bool TryAnswerPhone(ulong worker)
        {
            int room = WaitingRequest(true);
            if (room < 0)
                return false;
            AcknowledgeRequest(room);
            return true;
        }

        public bool DeclinePhone(ulong worker)
        {
            int room = WaitingRequest(true);
            if (room < 0)
                return false;
            RecordMissed(requestMinutes[room]);
            AcknowledgeRequest(room);
            return true;
        }

        private void SerializePhone<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref bookingPhoneOwner);
            serializer.SerializeValue(ref missedBookingMinute);
        }

        private bool PhoneEquals(MotelService other) =>
            bookingPhoneOwner == other.bookingPhoneOwner && missedBookingMinute == other.missedBookingMinute;
    }
}
