using Unity.Netcode;

namespace DesertLantern
{
    internal partial struct MotelService
    {
        // Kept in the save record so older properties and bookings remain readable.
        private ulong bookingPhoneOwner;
        private int missedBookingMinute;

        private void SerializePhone<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref bookingPhoneOwner);
            serializer.SerializeValue(ref missedBookingMinute);
        }

        private bool PhoneEquals(MotelService other) =>
            bookingPhoneOwner == other.bookingPhoneOwner && missedBookingMinute == other.missedBookingMinute;
    }
}
