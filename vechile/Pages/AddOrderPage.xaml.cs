using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using vechile.AppData;

namespace vechile.Pages
{
    public partial class AddOrderPage : Page
    {
        private orders _order;
        private bool _isNew;
        private List<OrderItemView> _items = new List<OrderItemView>();

        public AddOrderPage(orders order)
        {
            InitializeComponent();
            _isNew = order == null;
            _order = order ?? new orders();
            Load();
        }

        private void Load()
        {
            try
            {
                var clients = AppConnect.model1.users
                    .Where(u => u.role_id == 3)
                    .ToList();
                cbClient.ItemsSource = clients;

                var statuses = AppConnect.model1.statuses
                    .Where(s => s.status_code == "active"
                             || s.status_code == "completed"
                             || s.status_code == "canceled")
                    .ToList();
                cbStatus.ItemsSource = statuses;

                var points = AppConnect.model1.rental_points
                    .Where(p => p.is_active == "Y")
                    .ToList();
                cbPickup.ItemsSource = points;
                cbReturn.ItemsSource = points;

                var vehicles = AppConnect.model1.vehicles
                    .Include("vehicle_models")
                    .Include("rental_points")
                    .Include("statuses")
                    .Where(v => v.status_id == 3)
                    .ToList();
                cbVehicle.ItemsSource = vehicles;

                var tariffs = AppConnect.model1.pricing_tariffs
                    .Where(t => t.status_id == 1)
                    .ToList();
                cbTariff.ItemsSource = tariffs;

                if (_isNew)
                {
                    tbHeader.Text = "Новый заказ";
                    dpDate.SelectedDate = DateTime.Now;
                    if (statuses.Count > 0) cbStatus.SelectedIndex = 0;
                    if (points.Count > 0)
                    {
                        cbPickup.SelectedIndex = 0;
                        cbReturn.SelectedIndex = points.Count > 1 ? 1 : 0;
                    }
                }
                else
                {
                    tbHeader.Text = $"Заказ №{_order.id}";
                    dpDate.SelectedDate = _order.order_date;
                    cbClient.SelectedItem = clients.FirstOrDefault(c => c.id == _order.user_id);
                    cbClient.IsEnabled = false;
                    cbStatus.SelectedItem = statuses.FirstOrDefault(s => s.id == _order.status_id);
                    cbPickup.SelectedItem = points.FirstOrDefault(p => p.id == _order.pickup_point_id);
                    cbReturn.SelectedItem = points.FirstOrDefault(p => p.id == _order.return_point_id);

                    var dbItems = AppConnect.model1.order_items
                        .Include("vehicles.vehicle_models")
                        .Include("pricing_tariffs")
                        .Where(i => i.order_id == _order.id)
                        .ToList();

                    _items = dbItems.Select(i => new OrderItemView(i)).ToList();
                }

                dgItems.ItemsSource = _items;
                UpdateTotal();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки: " + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateTotal()
        {
            int total = _items.Sum(i => i.FinalPrice);
            tbTotal.Text = $"Итого: {total:N0} ₽";
        }

        private void AddItem_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidateItem()) return;

            var vehicle = (vehicles)cbVehicle.SelectedItem;
            var tariff = (pricing_tariffs)cbTariff.SelectedItem;
            int hours = int.Parse(txtHours.Text);

            bool alreadyAdded = _items.Any(i => i.VehicleId == vehicle.id);
            if (alreadyAdded)
            {
                MessageBox.Show("Этот транспорт уже добавлен в заказ.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int pricePerHour = tariff.price_per_hour ?? 0;
            int pricePerDay = tariff.price_per_day ?? 0;
            int finalPrice;

            if (pricePerDay > 0)
            {
                int days = (hours + 23) / 24;
                finalPrice = pricePerDay * days;
            }
            else
            {
                finalPrice = pricePerHour * hours;
            }

            var start = dpDate.SelectedDate ?? DateTime.Now;
            var end = start.AddHours(hours);

            var view = new OrderItemView
            {
                VehicleId = vehicle.id,
                VehicleText = $"{vehicle.serial_number} — {vehicle.vehicle_models?.brand} {vehicle.vehicle_models?.model}",
                TariffId = tariff.id,
                TariffName = tariff.tariff_name,
                RentalHours = hours,
                StartDate = start,
                EndDate = end,
                StartDateText = start.ToString("dd.MM.yyyy HH:mm"),
                EndDateText = end.ToString("dd.MM.yyyy HH:mm"),
                FinalPrice = finalPrice,
                FinalPriceText = $"{finalPrice:N0} ₽"
            };

            _items.Add(view);
            dgItems.ItemsSource = null;
            dgItems.ItemsSource = _items;
            UpdateTotal();

            txtHours.Clear();
        }

        private bool ValidateItem()
        {
            if (cbVehicle.SelectedItem == null)
            {
                MessageBox.Show("Выберите транспорт.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (cbTariff.SelectedItem == null)
            {
                MessageBox.Show("Выберите тариф.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (!int.TryParse(txtHours.Text, out int hours) || hours <= 0)
            {
                MessageBox.Show("Укажите корректное количество часов (целое число > 0).",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (hours > 720)
            {
                MessageBox.Show("Максимальный срок аренды — 720 часов (30 суток).",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            return true;
        }

        private void RemoveItem_Click(object sender, RoutedEventArgs e)
        {
            if (!(dgItems.SelectedItem is OrderItemView item))
            {
                MessageBox.Show("Выберите позицию для удаления.",
                    "Уведомление", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (MessageBox.Show($"Удалить «{item.VehicleText}» из заказа?",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question)
                != MessageBoxResult.Yes) return;

            if (!_isNew)
            {
                var dbItem = AppConnect.model1.order_items
                    .FirstOrDefault(i => i.id == item.DbId && i.order_id == _order.id);
                if (dbItem != null)
                {
                    AppConnect.model1.order_items.Remove(dbItem);
                    AppConnect.model1.SaveChanges();
                }
            }

            _items.Remove(item);
            dgItems.ItemsSource = null;
            dgItems.ItemsSource = _items;
            UpdateTotal();
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!ValidateOrder()) return;

                // Проверяем, что все SelectedItem не null ПЕРЕД приведением типа
                if (cbClient.SelectedItem == null || cbPickup.SelectedItem == null
                    || cbReturn.SelectedItem == null || cbStatus.SelectedItem == null)
                {
                    MessageBox.Show("Заполните все обязательные поля (Клиент, Откуда, Куда, Статус).",
                        "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (_isNew)
                {
                    int newId = AppConnect.model1.orders.Any()
                        ? AppConnect.model1.orders.Max(o => o.id) + 1
                        : 1;

                    _order.id = newId;
                    _order.user_id = ((users)cbClient.SelectedItem).id;
                    _order.pickup_point_id = ((rental_points)cbPickup.SelectedItem).id;
                    _order.return_point_id = ((rental_points)cbReturn.SelectedItem).id;
                    _order.status_id = ((statuses)cbStatus.SelectedItem).id;
                    _order.order_date = dpDate.SelectedDate ?? DateTime.Now;

                    AppConnect.model1.orders.Add(_order);
                    AppConnect.model1.SaveChanges();
                    _isNew = false;
                    tbHeader.Text = $"Заказ №{_order.id}";
                    cbClient.IsEnabled = false;
                }
                else
                {
                    _order.user_id = ((users)cbClient.SelectedItem).id;
                    _order.pickup_point_id = ((rental_points)cbPickup.SelectedItem).id;
                    _order.return_point_id = ((rental_points)cbReturn.SelectedItem).id;
                    _order.status_id = ((statuses)cbStatus.SelectedItem).id;
                    _order.order_date = dpDate.SelectedDate ?? DateTime.Now;
                }

                _order.total_amount = _items.Sum(i => i.FinalPrice);

                // Удаляем старые позиции при редактировании
                var existingItems = AppConnect.model1.order_items
                    .Where(i => i.order_id == _order.id)
                    .ToList();
                foreach (var old in existingItems)
                    AppConnect.model1.order_items.Remove(old);

                int nextItemId = AppConnect.model1.order_items.Any()
                    ? AppConnect.model1.order_items.Max(i => i.id) + 1
                    : 1;

                foreach (var item in _items)
                {
                    var orderItem = new order_items
                    {
                        id = nextItemId++,
                        order_id = _order.id,
                        vehicle_id = item.VehicleId,
                        tariff_id = item.TariffId,
                        start_date = item.StartDate,
                        end_date = item.EndDate,
                        final_price = item.FinalPrice
                    };
                    AppConnect.model1.order_items.Add(orderItem);

                    var v = AppConnect.model1.vehicles.Find(item.VehicleId);
                    if (v != null)
                    {
                        v.status_id = 4;
                        var wh = AppConnect.model1.warehouse
                            .FirstOrDefault(w => w.model_id == v.model_id
                                              && w.point_id == v.current_point_id);
                        if (wh != null && wh.reserved > 0)
                            wh.reserved--;
                    }
                }

                AppConnect.model1.SaveChanges();

                MessageBox.Show($"Заказ №{_order.id} сохранён!\nСумма: {_order.total_amount:N0} ₽",
                    "Успех", MessageBoxButton.OK, MessageBoxImage.Information);

                // Переход к списку заказов (см. Шаг 3 — безопасный способ)
                NavigateBack();
            }
            catch (Exception ex)
            {
                string inner = ex.InnerException?.Message ?? ex.Message;
                MessageBox.Show("Ошибка сохранения: " + inner,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            NavigateBack();
        }

        // Универсальный безопасный возврат — работает и в Frame, и в Window
        private void NavigateBack()
        {
            if (AppFrame.mainFrame != null)
            {
                AppFrame.mainFrame.Navigate(new OrderPage());
            }
            else
            {
                // Если страница открыта как отдельное окно — закрываем его
                var win = Window.GetWindow(this);
                if (win != null)
                    win.Close();
            }
        }

        private bool ValidateOrder()
        {
            if (cbClient.SelectedItem == null)
            {
                MessageBox.Show("Выберите клиента.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (cbPickup.SelectedItem == null)
            {
                MessageBox.Show("Выберите точку выдачи.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (cbReturn.SelectedItem == null)
            {
                MessageBox.Show("Выберите точку возврата.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (cbStatus.SelectedItem == null)
            {
                MessageBox.Show("Выберите статус заказа.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (dpDate.SelectedDate == null)
            {
                MessageBox.Show("Укажите дату заказа.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (_items.Count == 0)
            {
                MessageBox.Show("Добавьте хотя бы одну позицию в заказ.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            return true;
        }

       
    }

    public class OrderItemView
    {
        public int DbId { get; set; }
        public int VehicleId { get; set; }
        public string VehicleText { get; set; }
        public int TariffId { get; set; }
        public string TariffName { get; set; }
        public int RentalHours { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string StartDateText { get; set; }
        public string EndDateText { get; set; }
        public int FinalPrice { get; set; }
        public string FinalPriceText { get; set; }

     
        public OrderItemView() { }

      
        public OrderItemView(order_items item)
        {
            DbId = item.id;
            VehicleId = item.vehicle_id;
            VehicleText = item.vehicles != null
                ? $"{item.vehicles.serial_number} — {item.vehicles.vehicle_models?.brand} {item.vehicles.vehicle_models?.model}"
                : "";
            TariffId = item.tariff_id;
            TariffName = item.pricing_tariffs?.tariff_name ?? "";
            RentalHours = CalcHours(item);
            StartDate = item.start_date ?? DateTime.Now;
            EndDate = item.end_date ?? DateTime.Now;
            StartDateText = StartDate.ToString("dd.MM.yyyy HH:mm");
            EndDateText = EndDate.ToString("dd.MM.yyyy HH:mm");
            FinalPrice = item.final_price;
            FinalPriceText = $"{FinalPrice:N0} ₽";
        }

        private static int CalcHours(order_items item)
        {
            if (item.start_date.HasValue && item.end_date.HasValue)
                return (int)(item.end_date.Value - item.start_date.Value).TotalHours;
            return 0;
        }
    }
}