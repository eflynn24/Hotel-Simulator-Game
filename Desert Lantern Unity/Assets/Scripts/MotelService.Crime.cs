namespace DesertLantern
{
    internal partial struct MotelService
    {
        public bool RemoveInventory(int item, int quantity)
        {
            if (quantity <= 0 || Stock(item) < quantity)
                return false;
            switch (item)
            {
                case 0: CleaningKits -= quantity; break;
                case 1: Towels -= quantity; break;
                case 2: LinenSets -= quantity; break;
                case 3: TrashBags -= quantity; break;
                case 4: Vacuums -= quantity; break;
                case 5: Detergent -= quantity; break;
                case 6: Pillows -= quantity; break;
                case 7: Toiletries -= quantity; break;
                case 8: Snacks -= quantity; break;
                case 9: Drinks -= quantity; break;
                default: return false;
            }
            return true;
        }

        public void RecoverInventory(int item, int quantity)
        {
            if (quantity <= 0) return;
            switch (item)
            {
                case 0: CleaningKits += quantity; break;
                case 1: Towels += quantity; break;
                case 2: LinenSets += quantity; break;
                case 3: TrashBags += quantity; break;
                case 4: Vacuums += quantity; break;
                case 5: Detergent += quantity; break;
                case 6: Pillows += quantity; break;
                case 7: Toiletries += quantity; break;
                case 8: Snacks += quantity; break;
                case 9: Drinks += quantity; break;
            }
        }

        public bool PurchaseSecurity(int cost)
        {
            if (GuidedFirstDay || cost <= 0 || Cash < cost)
                return false;
            Post(Account.Maintenance, -cost);
            return true;
        }

        public void RecordCrimeLoss(int amount)
        {
            if (!GuidedFirstDay && amount > 0)
                Post(Account.Adjustments, -amount);
        }

        public void RecoverCrimeLoss(int amount)
        {
            if (amount > 0)
                Post(Account.Adjustments, amount);
        }
    }
}
