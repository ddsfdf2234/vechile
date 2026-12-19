using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using vechile.AppData;

namespace vechile.Pages
{
    public partial class CartPage : Page
    {
        private List<CartItemView> _items = new List<CartItemView>();
        private List<rental_points> _points;

        public CartPage()
        {
            InitializeComponent();

            if (AppConnect.user == null)
            {
                MessageBox.Show("Сначала авторизуйтесь.",
                    "Внимание", MessageBoxButton.OK, MessageBoxImage.Information);
                AppFrame.mainFrame.Navigate(new Auto());
                return;
            }

            Load();
        }

        private void Load()
        {
            try
            {
                _points = AppConnect.model1.rental_points
                    .Where(p => p.is_active == "Y")
                    .ToList();

                cmbPickup.ItemsSource = _points;
                cmbPickup.DisplayMemberPath = "point_name";

                cmbReturn.ItemsSource = _points;
                cmbReturn.DisplayMemberPath = "point_name";

                if (_points.Count >= 2)
                {
                    cmbPickup.SelectedIndex = 0;
                    cmbReturn.SelectedIndex = 1;
                }
                else if (_points.Count == 1)
                {
                    cmbPickup.SelectedIndex = 0;
                    cmbReturn.SelectedIndex = 0;
                }

                var carts = AppConnect.model1.carts
                    .Include("vehicles.vehicle_models.vehicle_types")
                    .Include("pricing_tariffs")
                    .Where(c => c.user_id == AppConnect.user.id)
                    .ToList();

                _items = carts.Select(c => new CartItemView { Cart = c }).ToList();
                listCart.ItemsSource = _items;

                UpdateTotal();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки корзины: " + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateTotal()
        {
            int total = _items.Sum(i => i.TotalPrice);
            tbTotal.Text = $"Итого: {total:N0} ₽";
        }

        private void Hours_LostFocus(object sender, RoutedEventArgs e)
        {
            if (sender is TextBox tb && tb.DataContext is CartItemView item)
            {
                if (!int.TryParse(tb.Text, out int hours) || hours <= 0)
                {
                    MessageBox.Show("Количество часов должно быть целым числом > 0.",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    tb.Text = item.RentalHours.ToString();
                    return;
                }

                if (hours > 720)
                {
                    MessageBox.Show("Максимальный срок аренды — 720 часов (30 суток).",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    tb.Text = item.RentalHours.ToString();
                    return;
                }

                item.RentalHours = hours;
                listCart.Items.Refresh();
                UpdateTotal();
            }
        }

        private void Remove_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button b && b.Tag is CartItemView item)
            {
                try
                {
                    var cart = AppConnect.model1.carts.Find(item.Id);
                    if (cart != null)
                    {
                        AppConnect.model1.carts.Remove(cart);
                        AppConnect.model1.SaveChanges();
                    }

                    _items.Remove(item);
                    listCart.Items.Refresh();
                    UpdateTotal();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка удаления: " + ex.Message,
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void Clear_Click(object sender, RoutedEventArgs e)
        {
            if (_items.Count == 0) return;

            if (MessageBox.Show("Очистить корзину?", "Подтверждение",
                MessageBoxButton.YesNo, MessageBoxImage.Question)
                != MessageBoxResult.Yes) return;

            try
            {
                var carts = AppConnect.model1.carts
                    .Where(c => c.user_id == AppConnect.user.id)
                    .ToList();

                foreach (var c in carts)
                    AppConnect.model1.carts.Remove(c);

                AppConnect.model1.SaveChanges();
                _items.Clear();
                listCart.Items.Refresh();
                UpdateTotal();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка очистки: " + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            AppFrame.mainFrame.Navigate(new ProductPage());
        }

        private void Checkout_Click(object sender, RoutedEventArgs e)
        {
            if (_items.Count == 0)
            {
                MessageBox.Show("Корзина пуста.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (cmbPickup.SelectedItem == null || cmbReturn.SelectedItem == null)
            {
                MessageBox.Show("Выберите точки выдачи и возврата.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            foreach (var item in _items)
            {
                if (item.RentalHours <= 0)
                {
                    MessageBox.Show($"Укажите корректное количество часов для «{item.Brand} {item.Model}».",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
            }

            if (MessageBox.Show($"Оформить заказ на сумму {tbTotal.Text}?",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question)
                != MessageBoxResult.Yes) return;

            try
            {
                var pickup = (rental_points)cmbPickup.SelectedItem;
                var ret = (rental_points)cmbReturn.SelectedItem;
                int total = _items.Sum(i => i.TotalPrice);

                int newOrderId = AppConnect.model1.orders.Any()
                    ? AppConnect.model1.orders.Max(o => o.id) + 1
                    : 1;

                var order = new orders
                {
                    id = newOrderId,
                    user_id = AppConnect.user.id,
                    pickup_point_id = pickup.id,
                    return_point_id = ret.id,
                    total_amount = total,
                    status_id = 1,
                    order_date = DateTime.Now
                };

                AppConnect.model1.orders.Add(order);

                int nextItemId = AppConnect.model1.order_items.Any()
                    ? AppConnect.model1.order_items.Max(i => i.id) + 1
                    : 1;

                foreach (var item in _items)
                {
                    var v = item.Cart.vehicles;
                    if (v == null) continue;

                    var orderItem = new order_items
                    {
                        id = nextItemId++,
                        order_id = newOrderId,
                        vehicle_id = v.id,
                        tariff_id = item.Cart.tariff_id,
                        start_date = DateTime.Now,
                        end_date = DateTime.Now.AddHours(item.RentalHours),
                        final_price = item.TotalPrice
                    };
                    AppConnect.model1.order_items.Add(orderItem);

                    v.status_id = 4;

                    var wh = AppConnect.model1.warehouse
                        .FirstOrDefault(w => w.model_id == v.model_id
                                          && w.point_id == v.current_point_id);
                    if (wh != null && wh.reserved > 0)
                        wh.reserved--;
                }

                var userCarts = AppConnect.model1.carts
                    .Where(c => c.user_id == AppConnect.user.id)
                    .ToList();
                foreach (var c in userCarts)
                    AppConnect.model1.carts.Remove(c);

                AppConnect.model1.SaveChanges();

                MessageBox.Show($"Заказ №{newOrderId} оформлен!\nСумма: {total:N0} ₽",
                    "Успех", MessageBoxButton.OK, MessageBoxImage.Information);

                AppFrame.mainFrame.Navigate(new ProductPage());
            }
            catch (Exception ex)
            {
                string inner = ex.InnerException?.Message ?? ex.Message;
                MessageBox.Show("Ошибка оформления: " + inner,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}