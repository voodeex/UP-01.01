using System;

namespace WSUniversalLib
{
    public class Calculation
    {
        public static int GetQuantityForOrder(int categoryId, int supplierId, int count, float price, float discount)
        {
            decimal factor = categoryId == 1 ? 2.3m : categoryId == 2 ? 4.5m : 0m;
            decimal loss = supplierId == 1 ? 0.001m : supplierId == 2 ? 0.005m : 0m;
            if (factor == 0 || loss == 0 || count <= 0 || !(price > 0 && price < 1e15f)
                || !(discount >= 0 && discount < 100))
                return -1;

            decimal volume = count * (decimal)price * (1 - (decimal)discount / 100) * factor;
            decimal result = Math.Ceiling(volume / (1 - loss));
            return result > int.MaxValue ? -1 : (int)result;
        }
    }
}
