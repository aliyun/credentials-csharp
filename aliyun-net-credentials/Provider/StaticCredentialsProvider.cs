using System.Threading.Tasks;
using Aliyun.Credentials.Models;
using Aliyun.Credentials.Utils;

namespace Aliyun.Credentials.Provider
{
    public class StaticCredentialsProvider : IAlibabaCloudCredentialsProvider
    {
        private readonly CredentialModel credential;

        public StaticCredentialsProvider(CredentialModel credential)
        {
            this.credential = credential;
        }

        public CredentialModel GetCredentials()
        {
            if (credential != null && string.IsNullOrEmpty(credential.CredentialPath))
            {
                // The material was handed in by the caller, so it is reported as
                // caller parameters unless the snapshot already knows better.
                credential.CredentialPath = CredentialPathUtils.ParameterPath(credential.Type, credential.SecurityToken);
            }
            return credential;
        }

        public async Task<CredentialModel> GetCredentialsAsync()
        {
            return await Task.Run(() =>
            {
                return GetCredentials();
            });
        }

        public string GetProviderName()
        {
            return "static";
        }
    }
}
