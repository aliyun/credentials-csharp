using System;
using Aliyun.Credentials;
using Aliyun.Credentials.Models;
using Aliyun.Credentials.Utils;
using Xunit;

namespace aliyun_net_credentials_unit_tests.Provider
{
    public class IntegrationTest
    {
        [Fact]
        public void IntegrationOIDCProviderTest()
        {
            var role = Required("ALIBABA_CLOUD_ROLE_ARN");
            var target = Required("SDK_CI_TARGET_ROLE_ARN");
            var session = Required("ALIBABA_CLOUD_ROLE_SESSION_NAME");
            Assert.NotEqual(role, target);
            var source = Exchange(new Config
            {
                RoleArn = role,
                OIDCProviderArn = Required("ALIBABA_CLOUD_OIDC_PROVIDER_ARN"),
                OIDCTokenFilePath = Required("ALIBABA_CLOUD_OIDC_TOKEN_FILE"),
                RoleSessionName = session,
                Type = AuthConstant.OIDCRoleArn
            });

            // Exercise the environment-based provider as well as explicit configuration.
            Exchange(new Config
            {
                RoleSessionName = session + "-env",
                Type = AuthConstant.OIDCRoleArn
            });

            var assumed = Exchange(new Config
            {
                AccessKeyId = source.AccessKeyId,
                AccessKeySecret = source.AccessKeySecret,
                SecurityToken = source.SecurityToken,
                RoleArn = target,
                RoleSessionName = session + "-chain",
                RoleSessionExpiration = 900,
                ExternalId = "for-test",
                Type = AuthConstant.RamRoleArn
            });
            Assert.False(source.SecurityToken == assumed.SecurityToken);
        }

        private static string Required(string name)
        {
            var value = Environment.GetEnvironmentVariable(name);
            Assert.False(string.IsNullOrWhiteSpace(value), "Missing " + name);
            return value;
        }

        private static CredentialModel Exchange(Config config)
        {
            CredentialModel credential;
            try
            {
                credential = new Client(config).GetCredential();
            }
            catch (Exception)
            {
                // Exceptions may include signed parameters. Fail without logging them.
                throw new InvalidOperationException("STS exchange failed for " + config.Type);
            }
            Assert.False(string.IsNullOrEmpty(credential.AccessKeyId));
            Assert.False(string.IsNullOrEmpty(credential.AccessKeySecret));
            Assert.False(string.IsNullOrEmpty(credential.SecurityToken));
            Assert.Equal(config.Type, credential.Type);
            return credential;
        }
    }
}
