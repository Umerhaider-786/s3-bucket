using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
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
using System.Windows.Shapes;

namespace _301350936_haider__Lab1
{
    /// <summary>
    /// Interaction logic for ObjectWindow.xaml
    /// </summary>
    public partial class ObjectWindow : Window
    {
        private readonly S3Service _s3;
        private readonly ObservableCollection<BucketViewModel> _buckets = new();
        private readonly ObservableCollection<S3ObjectViewModel> _objects = new();
        public ObjectWindow()
        {
            InitializeComponent();

            CbBuckets.ItemsSource = _buckets;
            DgObjects.ItemsSource = _objects;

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
                    _buckets.Add(new BucketViewModel { Name = b.BucketName, CreationDate = (DateTime)b.CreationDate });
            }
            catch (Exception ex)
            { 
                // do nothing
            }
        }

        private async void BtnLoadObjects_Click(object sender, RoutedEventArgs e)
        {
            var bucket = (BucketViewModel)CbBuckets.SelectedItem;
            if (bucket == null) { MessageBox.Show("Select a bucket first."); return; }
            await LoadObjectsAsync(bucket.Name);
        }

        private async Task LoadObjectsAsync(string bucketName)
        {
            _objects.Clear();
            try
            {
                var objs = await _s3.ListObjectsAsync(bucketName);
                foreach (var o in objs.OrderBy(x => x.Key))
                {
                    _objects.Add(new S3ObjectViewModel { Key = o.Key, Size = (long)o.Size, LastModified = (DateTime)o.LastModified });
                }
            }
            catch (Exception ex) 
            { 
                // do nothing
            }
        }

        private async void BtnUpload_Click(object sender, RoutedEventArgs e)
        {
            var bucket = (BucketViewModel)CbBuckets.SelectedItem;
            if (bucket == null) { MessageBox.Show("Select a bucket first."); return; }

            var ofd = new OpenFileDialog { Multiselect = true };
            if (ofd.ShowDialog() != true) return;

            try
            {
                foreach (var f in ofd.FileNames)
                    await _s3.UploadFileAsync(bucket.Name, f);
                await LoadObjectsAsync(bucket.Name);
            }
            catch (Exception ex)
            {
                // do nothing
            }
        }

        private async void BtnDownload_Click(object sender, RoutedEventArgs e)
        {
            var bucket = (BucketViewModel)CbBuckets.SelectedItem;
            if (bucket == null) { MessageBox.Show("Select a bucket first."); return; }

            if (DgObjects.SelectedItem is not S3ObjectViewModel sel) { MessageBox.Show("Select one object to download."); return; }

            var sfd = new SaveFileDialog { FileName = sel.Key };
            if (sfd.ShowDialog() != true) return;

            try
            {
                await _s3.DownloadFileAsync(bucket.Name, sel.Key, sfd.FileName);
                MessageBox.Show("Downloaded to: " + sfd.FileName);
            }
            catch (Exception ex) 
            { 
                MessageBox.Show("Download error: " + ex.Message); 
            }
        }

        private async void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            var bucket = (BucketViewModel)CbBuckets.SelectedItem;
            if (bucket == null) { MessageBox.Show("Select a bucket first."); return; }

            var selected = DgObjects.SelectedItems.Cast<S3ObjectViewModel>().ToList();
            if (selected.Count == 0) { MessageBox.Show("Select object(s) to delete."); return; }

            var r = MessageBox.Show($"Delete {selected.Count} object(s) from bucket {bucket.Name}?", "Confirm", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (r != MessageBoxResult.Yes) return;

            try
            {
                var keys = selected.Select(x => x.Key);
                await _s3.DeleteObjectsAsync(bucket.Name, keys);
                await LoadObjectsAsync(bucket.Name);
            }
            catch (Exception ex) 
            { 
                // do nothing
            }
        }

        private async void BtnRefreshBuckets_Click(object sender, RoutedEventArgs e) => await LoadBucketsAsync();

        private async void CbBuckets_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var bucket = (BucketViewModel)CbBuckets.SelectedItem;
            await LoadObjectsAsync(bucket.Name);
        }

        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}
