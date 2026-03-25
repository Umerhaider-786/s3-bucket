using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using Amazon.S3.Model;

namespace _301350936_haider__Lab1
{
    /// <summary>
    /// Interaction logic for BucketWindow.xaml
    /// </summary>
    public partial class BucketWindow : Window
    {
        private readonly S3Service _s3;
        private readonly ObservableCollection<BucketViewModel> _buckets = new();
        public BucketWindow()
        {
            InitializeComponent();

            DgBuckets.ItemsSource = _buckets;

            // Use profile "mydev" if you configured aws cli that way; otherwise leave null to use default chain
            _s3 = new S3Service(profileName: "mydev");

            _ = LoadBucketsAsync();
        }

        private async Task LoadBucketsAsync()
        {
            _buckets.Clear();
            try
            {
                var buckets = await _s3.GetBucketsAsync();
                foreach (var b in buckets.OrderBy(x => x.BucketName))
                {
                    _buckets.Add(new BucketViewModel { Name = b.BucketName, CreationDate = (DateTime)b.CreationDate });
                }
            }
            catch (Exception ex)
            {
                // do nothing
            }
        }

        private async void BtnCreate_Click(object sender, RoutedEventArgs e)
        {
            var name = TxtNewBucket.Text?.Trim();
            if (!ValidateBucketName(name)) { MessageBox.Show("Invalid bucket name. Rules: 3-63 chars, lowercase, no spaces."); return; }
            try
            {
                BtnCreate.IsEnabled = false;
                await _s3.CreateBucketAsync(name);
                await LoadBucketsAsync();
                TxtNewBucket.Clear();
            }
            catch (Exception ex) { MessageBox.Show("Create error: " + ex.Message); }
            finally { BtnCreate.IsEnabled = true; }
        }

        private async void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (DgBuckets.SelectedItem is not BucketViewModel selected) { MessageBox.Show("Select a bucket first"); return; }
            
            try
            {
                // Check if bucket has objects
                try
                {
                    var objects = await _s3.ListObjectsAsync(selected.Name);
                    if (objects.Count > 0)
                    {
                        var r = MessageBox.Show($"Bucket {selected.Name} is not empty. Delete all objects and bucket?", "Confirm", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                        if (r != MessageBoxResult.Yes) return;
                    }
                } 
                catch (Exception ex)
                {
                    // do nothing
                }
                

                await _s3.DeleteBucketAsync(selected.Name);
                await LoadBucketsAsync();
            }
            catch (Exception ex) 
            { 
                MessageBox.Show("Delete error: " + ex.Message); 
            }
        }

        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private bool ValidateBucketName(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            if (name.Length < 3 || name.Length > 63) return false;
            if (name != name.ToLowerInvariant()) return false;
            if (name.Contains(" ")) return false;
            return true;
        }
    }
}
