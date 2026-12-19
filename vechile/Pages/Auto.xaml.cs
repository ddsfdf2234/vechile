using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using vechile.AppData;

namespace vechile.Pages
{
    /// <summary>
    /// Логика взаимодействия для Auto.xaml
    /// </summary>
    public partial class Auto : Page
    {
        public Auto()
        {
            InitializeComponent();
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            string login  = logintxt.Text.Trim();
            if (login.Length == 0) return;

            var u = AppConnect.model1.users.FirstOrDefault(x => x.Login == login);
            if (u == null)
            {
                MessageBox.Show("Пользователь не найден");
                return;

            }
            AppConnect.user = u;

            if (u.role_id == 1 || u.role_id == 2)
                AppFrame.mainFrame.Navigate(new OrderPage());
            else
                AppFrame.mainFrame.Navigate(new ProductPage());
        }

        private void guesttxt_Click(object sender, RoutedEventArgs e)
        {
            AppConnect.user = null;
            AppFrame.mainFrame.Navigate(new ProductPage());
        }
    }
}
