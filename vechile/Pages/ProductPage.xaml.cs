using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using vechile.AppData;

namespace vechile.Pages
{
    public partial class ProductPage : Page
    {
        private const int MaxSearchLength = 15;
        private List<vehicles> _all = new List<vehicles>();

        public ProductPage()
        {
            InitializeComponent();
            Load();
        }

        private void Load()
        {
            try
            {
                _all = AppConnect.model1.vehicles
                    .Include("vehicle_models.vehicle_types")
                    .Include("rental_points")
                    .Include("statuses")
                    .ToList();

                cmbSort.Items.Clear();
                cmbSort.Items.Add("Без сортировки");
                cmbSort.Items.Add("По бренду ↑");
                cmbSort.Items.Add("По бренду ↓");
                cmbSort.Items.Add("По цене ↑");
                cmbSort.Items.Add("По цене ↓");
                cmbSort.SelectedIndex = 0;

                cmbFilter.Items.Clear();
                cmbFilter.Items.Add("Все категории");
                foreach (var t in AppConnect.model1.vehicle_types.ToList())
                {
                    cmbFilter.Items.Add(t.type_name);
                }
                cmbFilter.SelectedIndex = 0;

                Apply();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки данных: " + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Apply()
        {
            try
            {
                var list = _all.AsEnumerable();

                string q = txtSearch.Text.Trim().ToLower();
                if (q.Length > 0)
                {
                    list = list.Where(v =>
                        v.serial_number.ToLower().Contains(q) ||
                        (v.vehicle_models != null &&
                         (v.vehicle_models.brand.ToLower().Contains(q) ||
                          v.vehicle_models.model.ToLower().Contains(q))));
                }

                if (cmbFilter.SelectedIndex > 0)
                {
                    string typeName = cmbFilter.SelectedItem.ToString();
                    list = list.Where(v =>
                        v.vehicle_models != null &&
                        v.vehicle_models.vehicle_types != null &&
                        v.vehicle_models.vehicle_types.type_name == typeName);
                }

                switch (cmbSort.SelectedIndex)
                {
                    case 1:
                        list = list.OrderBy(v =>
                            v.vehicle_models != null ? v.vehicle_models.brand : "");
                        break;
                    case 2:
                        list = list.OrderByDescending(v =>
                            v.vehicle_models != null ? v.vehicle_models.brand : "");
                        break;
                    case 3:
                        list = list.OrderBy(v => v.price ?? 0);
                        break;
                    case 4:
                        list = list.OrderByDescending(v => v.price ?? 0);
                        break;
                }

                listVeh.ItemsSource = list.ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка фильтрации: " + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void txtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (txtSearch.Text.Length > MaxSearchLength)
            {
                int caret = txtSearch.CaretIndex;
                txtSearch.Text = txtSearch.Text.Substring(0, MaxSearchLength);
                txtSearch.CaretIndex = Math.Min(caret, MaxSearchLength);
            }

            if (listVeh != null) Apply();
        }

        private void cmbSort_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (listVeh != null) Apply();
        }

        private void cmbFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (listVeh != null) Apply();
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            AppConnect.user = null;
            AppFrame.mainFrame.Navigate(new Auto());
        }

        private void Button_Click_1(object sender, RoutedEventArgs e)
        {
            if (AppConnect.user == null || AppConnect.user.role_id == 3)
            {
                MessageBox.Show("Раздел доступен менеджеру и администратору.",
                    "Доступ ограничен", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            AppFrame.mainFrame.Navigate(new OrderPage());
        }

        private void Button_Click_2(object sender, RoutedEventArgs e)
        {
            if (AppConnect.user == null)
            {
                MessageBox.Show("Авторизуйтесь.", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            AppFrame.mainFrame.Navigate(new CartPage());
        }

        private void AddToCart_Click(object sender, RoutedEventArgs e)
        {
            if (AppConnect.user == null)
            {
                MessageBox.Show("Сначала авторизуйтесь.",
                    "Внимание", MessageBoxButton.OK, MessageBoxImage.Information);
                AppFrame.mainFrame.Navigate(new Auto());
                return;
            }

            if (AppConnect.user.role_id != 3)
            {
                MessageBox.Show("Корзина доступна только клиентам.",
                    "Доступ ограничен", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!(sender is Button btn) || !(btn.Tag is vehicles v))
            {
                MessageBox.Show("Не удалось определить транспорт.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            try
            {
                if (v.status_id != 3)
                {
                    string statusName = v.statuses?.status_name ?? "неизвестный";
                    MessageBox.Show($"Нельзя добавить в корзину: транспорт недоступен (статус: {statusName}).\nВыбирайте только товары со статусом «Готовый».",
                        "Недоступно", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                bool alreadyInCart = AppConnect.model1.carts
                    .Any(c => c.user_id == AppConnect.user.id && c.vehicle_id == v.id);

                if (alreadyInCart)
                {
                    MessageBox.Show($"«{v.serial_number}» уже находится в вашей корзине.",
                        "Внимание", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                var defaultTariff = AppConnect.model1.pricing_tariffs
                    .FirstOrDefault(t => t.status_id == 1);

                if (defaultTariff == null)
                {
                    MessageBox.Show("Нет доступных тарифов. Обратитесь к администратору.",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                int newCartId = AppConnect.model1.carts.Any()
                    ? AppConnect.model1.carts.Max(c => c.id) + 1
                    : 1;

                var cartItem = new carts
                {
                    id = newCartId,
                    user_id = AppConnect.user.id,
                    vehicle_id = v.id,
                    tariff_id = defaultTariff.id,
                    rental_hours = 1,
                    start_date = DateTime.Now,
                    added_at = DateTime.Now
                };

                AppConnect.model1.carts.Add(cartItem);
                AppConnect.model1.SaveChanges();

                MessageBox.Show($"«{v.serial_number}» ({v.vehicle_models?.brand} {v.vehicle_models?.model}) добавлен в корзину.\nТариф: {defaultTariff.tariff_name}",
                    "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка добавления в корзину: " + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void del_Click(object sender, RoutedEventArgs e)
        {
            if (AppConnect.user?.role_id != 1)
            {
                MessageBox.Show("Удаление доступно только администратору.",
                    "Доступ ограничен", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!(listVeh.SelectedItem is vehicles v))
            {
                MessageBox.Show("Выберите транспорт для удаления.",
                    "Внимание", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            try
            {
                bool inOrders = AppConnect.model1.order_items
                    .Any(i => i.vehicle_id == v.id);

                if (inOrders)
                {
                    MessageBox.Show(
                        "Невозможно удалить товар, так как он присутствует в одном или нескольких заказах.",
                        "Целостность данных",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                }

                bool inCarts = AppConnect.model1.carts
                    .Any(c => c.vehicle_id == v.id);

                if (inCarts)
                {
                    MessageBox.Show(
                        "Невозможно удалить товар, так как он находится в чьей-то корзине.",
                        "Целостность данных",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                }

                if (MessageBox.Show($"Удалить «{v.serial_number}»?",
                    "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question)
                    != MessageBoxResult.Yes) return;

                AppConnect.model1.vehicles.Remove(v);
                AppConnect.model1.SaveChanges();
                Load();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при удалении: " + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}