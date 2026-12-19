using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using vechile.AppData;

namespace vechile.Pages
{
    public partial class OrderPage : Page
    {
        public OrderPage()
        {
            InitializeComponent();
            LoadOrders();
        }

        private void LoadOrders()
        {
            listOrders.ItemsSource = AppConnect.model1.orders
                .Include("users")
                .Include("statuses")
                .Include("order_items")
                .Include("order_items.vehicles")
                .OrderByDescending(o => o.order_date)
                .ToList();
        }

        private void Button_Click(object sender, RoutedEventArgs e)
            => AppFrame.mainFrame.Navigate(new ProductPage());

        private void listOrders_MouseDoubleClick(object sender, MouseButtonEventArgs e)
            => Edit_Click(sender, e);

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            if (AppConnect.user?.role_id != 1 && AppConnect.user?.role_id != 2)
            {
                MessageBox.Show("Доступ ограничен.", "Уведомление",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            AppFrame.mainFrame.Navigate(new AddOrderPage(null));
        }

        private void Edit_Click(object sender, RoutedEventArgs e)
        {
            if (AppConnect.user?.role_id != 1 && AppConnect.user?.role_id != 2)
            {
                MessageBox.Show("Редактирование доступно только администратору и менеджеру.",
                    "Доступ ограничен", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!(listOrders.SelectedItem is orders o))
            {
                MessageBox.Show("Выберите заказ.", "Уведомление",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            AppFrame.mainFrame.Navigate(new AddOrderPage(o));
        }

        private void del_Click(object sender, RoutedEventArgs e)
        {
            if (AppConnect.user?.role_id != 1)
            {
                MessageBox.Show("Удаление доступно только администратору.",
                    "Доступ ограничен", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!(listOrders.SelectedItem is orders o)) return;

            if (MessageBox.Show($"Удалить заказ №{o.id}?",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question)
                != MessageBoxResult.Yes) return;

            try
            {
                foreach (var item in o.order_items.ToList())
                {
                    var v = item.vehicles;
                    if (v != null)
                    {
                        v.status_id = 3;
                        var wh = AppConnect.model1.warehouse
                            .FirstOrDefault(w => w.model_id == v.model_id
                                              && w.point_id == v.current_point_id);
                        if (wh != null && wh.reserved > 0)
                            wh.reserved--;
                    }
                }

                var pays = AppConnect.model1.payments
                    .Where(p => p.order_id == o.id).ToList();
                foreach (var p in pays)
                    AppConnect.model1.payments.Remove(p);

                AppConnect.model1.order_items.RemoveRange(o.order_items.ToList());
                AppConnect.model1.orders.Remove(o);
                AppConnect.model1.SaveChanges();
                LoadOrders();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
