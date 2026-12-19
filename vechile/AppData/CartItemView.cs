using vechile.AppData;

namespace vechile.AppData
{
    public class CartItemView
    {
        public carts Cart { get; set; }

        private vehicles Vehicle => Cart?.vehicles;
        private pricing_tariffs Tariff => Cart?.pricing_tariffs;

        public int Id => Cart?.id ?? 0;

        public string SerialNumber => Vehicle?.serial_number ?? "";
        public string Brand => Vehicle?.vehicle_models?.brand ?? "";
        public string Model => Vehicle?.vehicle_models?.model ?? "";
        public string TypeName => Vehicle?.vehicle_models?.vehicle_types?.type_name ?? "";
        public string TariffName => Tariff?.tariff_name ?? "";

        public int RentalHours
        {
            get => Cart?.rental_hours ?? 0;
            set { if (Cart != null) Cart.rental_hours = value; }
        }

        public int PricePerHour => Tariff?.price_per_hour ?? 0;
        public int PricePerDay => Tariff?.price_per_day ?? 0;

        public string PriceText
        {
            get
            {
                if (PricePerDay > 0)
                    return PricePerDay + " ₽/сут";
                return PricePerHour + " ₽/час";
            }
        }

        public int TotalPrice => CalculatePrice();

        private int CalculatePrice()
        {
            if (Tariff == null) return 0;

            int perDay = Tariff.price_per_day ?? 0;
            int perHour = Tariff.price_per_hour ?? 0;
            int hours = Cart?.rental_hours ?? 0;

            if (perDay > 0)
                return perDay * ((hours + 23) / 24);

            return perHour * hours;
        }
    }
}