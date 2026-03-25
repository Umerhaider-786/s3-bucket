using Amazon.Runtime.CredentialManagement;
using Amazon.Runtime;
using Amazon;
using Amazon.S3;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Amazon.S3.Model;
using System.IO;
using System.Windows;

namespace _301350936_haider__Lab1
{
    public class S3Service
    {
        private readonly AmazonS3Client _s3;

        /*public S3Service(string profileName = null, RegionEndpoint region = null)
        {
            region ??= RegionEndpoint.USEast1;

            AWSCredentials creds = null;
            if (!string.IsNullOrEmpty(profileName))
            {
                var chain = new CredentialProfileStoreChain();
                if (chain.TryGetAWSCredentials(profileName, out AWSCredentials stored))
                    creds = stored;
            }

            _s3 = creds != null ? new AmazonS3Client(creds, region) : new AmazonS3Client(region);
        }*/

        public S3Service(string profileName = "mydev")
        {
            // Load credentials from AWS CLI profile
            var chain = new CredentialProfileStoreChain();
            if (!chain.TryGetAWSCredentials(profileName, out AWSCredentials creds))
            {
                throw new Exception($"AWS profile '{profileName}' not found. " +
                                    $"Run 'aws configure --profile {profileName}' first.");
            }

            _s3 = new AmazonS3Client(creds, RegionEndpoint.USEast1);
        }

        public async Task<List<S3Bucket>> GetBucketsAsync()
        {
            var resp = await _s3.ListBucketsAsync();
            return resp.Buckets.ToList();
        }


        public async Task CreateBucketAsync(string bucketName)
        {
            // Use client's region for bucket creation
            var putReq = new PutBucketRequest
            {
                BucketName = bucketName,
                UseClientRegion = true
            };
            await _s3.PutBucketAsync(putReq);
        }

        public async Task<List<S3Object>> ListObjectsAsync(string bucketName)
        {
            var result = new List<S3Object>();
            string cont = null;
            do
            {
                var req = new ListObjectsV2Request { BucketName = bucketName, ContinuationToken = cont, MaxKeys = 1000 };
                var resp = await _s3.ListObjectsV2Async(req);
                result.AddRange(resp.S3Objects);
                cont = (bool)resp.IsTruncated ? resp.NextContinuationToken : null;
            } while (cont != null);
            return result;
        }

        public async Task UploadFileAsync(string bucketName, string filePath, string key = null)
        {
            key ??= Path.GetFileName(filePath);
            var put = new PutObjectRequest
            {
                BucketName = bucketName,
                Key = key,
                FilePath = filePath
            };
            await _s3.PutObjectAsync(put);
        }

        public async Task DownloadFileAsync(string bucketName, string key, string localPath)
        {
            using var resp = await _s3.GetObjectAsync(bucketName, key);
            await resp.WriteResponseStreamToFileAsync(localPath, false, CancellationToken.None);
        }

        public async Task DeleteObjectsAsync(string bucketName, IEnumerable<string> keys)
        {
            // Delete up to 1000 keys per request
            const int chunk = 1000;
            var list = keys.ToList();
            for (int i = 0; i < list.Count; i += chunk)
            {
                var chunkKeys = list.Skip(i).Take(chunk).Select(k => new KeyVersion { Key = k }).ToList();
                var delReq = new DeleteObjectsRequest
                {
                    BucketName = bucketName,
                    Objects = chunkKeys
                };
                await _s3.DeleteObjectsAsync(delReq);
            }
        }

        public async Task EmptyBucketAsync(string bucketName)
        {
            // 1) Delete all objects (non-versioned). Versioned buckets require extra steps.
            string cont = null;
            do
            {
                var req = new ListObjectsV2Request { BucketName = bucketName, ContinuationToken = cont, MaxKeys = 1000 };
                var resp = await _s3.ListObjectsV2Async(req);
                if (resp.S3Objects.Count > 0)
                {
                    var keys = resp.S3Objects.Select(o => o.Key);
                    await DeleteObjectsAsync(bucketName, keys);
                }
                cont = (bool)resp.IsTruncated ? resp.NextContinuationToken : null;
            } while (cont != null);
        }

        public async Task DeleteBucketAsync(string bucketName)
        {
            try
            {
                await EmptyBucketAsync(bucketName);
            }
            catch (Exception ex)
            {
                // do nothing
            }
            var del = new DeleteBucketRequest { BucketName = bucketName };
            await _s3.DeleteBucketAsync(del);
        }
    }
}
