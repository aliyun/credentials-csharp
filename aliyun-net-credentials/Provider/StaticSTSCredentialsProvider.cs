using System.Threading.Tasks;
using Aliyun.Credentials.Models;
using Aliyun.Credentials.Utils;

namespace Aliyun.Credentials.Provider
{
    /// <summary>
    /// Create a temporary security credential by applying Temporary Security Credentials (TSC) through the Security Token Service (STS).
    /// </summary>
    internal class StaticSTSCredentialsProvider : IAlibabaCloudCredentialsProvider
    {
        private readonly string accessKeyId;
        private readonly string accessKeySecret;
        private readonly string securityToken;
        private readonly string source;

        public StaticSTSCredentialsProvider(Config config) : this(config.AccessKeyId, config.AccessKeySecret, config.SecurityToken)
        {
        }

        public StaticSTSCredentialsProvider(Builder builder) : this(builder.accessKeyId, builder.accessKeySecret, builder.securityToken)
        {
        }

        public StaticSTSCredentialsProvider(string accessKeyId, string accessKeySecret, string securityToken)
        {
            int explicitFields = 0;
            int fromEnvFields = 0;
            this.securityToken = ParameterHelper.ValidateEnvNotEmptyCounted(securityToken, "ALIBABA_CLOUD_SECURITY_TOKEN", "SecurityToken", "SecurityToken must not be null or empty.", ref explicitFields, ref fromEnvFields);
            this.accessKeyId = ParameterHelper.ValidateEnvNotEmptyCounted(accessKeyId, "ALIBABA_CLOUD_ACCESS_KEY_ID", "AccessKeyId", "AccessKeyId must not be null or empty.", ref explicitFields, ref fromEnvFields);
            this.accessKeySecret = ParameterHelper.ValidateEnvNotEmptyCounted(accessKeySecret, "ALIBABA_CLOUD_ACCESS_KEY_SECRET", "AccessKeySecret", "AccessKeySecret must not be null or empty.", ref explicitFields, ref fromEnvFields);
            this.source = CredentialPathUtils.MaterialSource(explicitFields, fromEnvFields);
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

            public Builder SecurityToken(string securityToken)
            {
                this.securityToken = securityToken;
                return this;
            }

            public StaticSTSCredentialsProvider Build()
            {
                return new StaticSTSCredentialsProvider(this);
            } 
        }

        public CredentialModel GetCredentials()
        {
            return new CredentialModel
            {
                AccessKeyId = accessKeyId,
                AccessKeySecret = accessKeySecret,
                SecurityToken = securityToken,
                ProviderName = GetProviderName(),
                CredentialPath = CredentialPathUtils.Path(source, securityToken)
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
                    SecurityToken = securityToken,
                    ProviderName = GetProviderName(),
                    CredentialPath = CredentialPathUtils.Path(source, securityToken)
                };
            });
        }

        public string GetProviderName()
        {
            return AuthConstant.StaticSts;
        }
    }
}
