using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace _301350936_haider__Lab1
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        private void Exit_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }

        private void Bucket_Click(object sender, RoutedEventArgs e)
        {
            var w = new BucketWindow();
            this.Hide();
            w.Owner = this;
            w.Closed += (_, __) => this.Show();
            w.Show();
        }

        private void Object_Click(object sender, RoutedEventArgs e)
        {
            var w = new ObjectWindow();
            this.Hide();
            w.Owner = this;
            w.Closed += (_, __) => this.Show();
            w.Show();
        }
    }
}