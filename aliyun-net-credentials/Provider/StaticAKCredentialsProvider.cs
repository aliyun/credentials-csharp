using System;
using System.Threading.Tasks;
using Aliyun.Credentials.Models;
using Aliyun.Credentials.Utils;

namespace Aliyun.Credentials.Provider
{
    /// <summary>
    /// <para>Setup access_key credential through <see href="https://usercenter.console.aliyun.com/#/manage/ak">User Information Management</see>, it have full authority over the account, please keep it safe.</para>
    /// <para>Sometimes for security reasons, you cannot hand over a primary account AccessKey with full access to the developer of a project. You may create a sub-account <see href="https://ram.console.aliyun.com/users">RAM Sub-account</see>, grant its <see href="https://ram.console.aliyun.com/permissions">authorization</see>，and use the AccessKey of RAM Sub-account.</para>
    /// </summary>
    internal class StaticAKCredentialsProvider : IAlibabaCloudCredentialsProvider
    {
        private readonly string accessKeyId;
        private readonly string accessKeySecret;
        private readonly string source;

        public StaticAKCredentialsProvider(Config config) : this(config.AccessKeyId, config.AccessKeySecret)
        {
        }

        public StaticAKCredentialsProvider(string accessKeyId, string accessKeySecret)
        {
            int explicitFields = 0;
            int fromEnvFields = 0;
            this.accessKeyId = ParameterHelper.ValidateEnvNotEmptyCounted(accessKeyId, "ALIBABA_CLOUD_ACCESS_KEY_ID", "AccessKeyId", "AccessKeyId must not be null or empty.", ref explicitFields, ref fromEnvFields);
            this.accessKeySecret = ParameterHelper.ValidateEnvNotEmptyCounted(accessKeySecret, "ALIBABA_CLOUD_ACCESS_KEY_SECRET", "AccessKeySecret", "AccessKeySecret must not be null or empty.", ref explicitFields, ref fromEnvFields);
            this.source = CredentialPathUtils.MaterialSource(explicitFields, fromEnvFields);
        }

        public StaticAKCredentialsProvider(Builder builder) : this(builder.accessKeyId, builder.accessKeySecret)
        {
        }

        public class Builder
        {
            internal string securityToken;
            internal string accessKeyId;
            internal string accessKeySecret;

            public Builder AccessKeyId(string accessKeyId)
            {
                this.accessKeyId = accessKeyId;
                return this;
            }

            public Builder AccessKeySecret(string accessKeySecret)
            {
                this.accessKeySecret = accessKeySecret;
                return this;
            }

            public StaticAKCredentialsProvider Build()
            {
                return new StaticAKCredentialsProvider(this);
            } 

        }

        public CredentialModel GetCredentials()
        {
            return new CredentialModel
            {
                AccessKeyId = accessKeyId,
                AccessKeySecret = accessKeySecret,
                ProviderName = GetProviderName(),
                CredentialPath = CredentialPathUtils.Path(source, null)
            };
        }

        public Task<CredentialModel> GetCredentialsAsync()
        {
            return Task.Run(() =>
            {
                return new CredentialModel
            {
                AccessKeyId = accessKeyId,
                AccessKeySecret = accessKeySecret,
                ProviderName = GetProviderName(),
                CredentialPath = CredentialPathUtils.Path(source, null)
            };
            });
        }

        public string GetProviderName()
        {
            return AuthConstant.StaticAK;
        }
    }
}
