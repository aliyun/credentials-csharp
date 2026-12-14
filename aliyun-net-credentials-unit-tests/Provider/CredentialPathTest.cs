using System;
using System.Text;
using System.Threading.Tasks;

using Aliyun.Credentials.Http;
using Aliyun.Credentials.Models;
using Aliyun.Credentials.Provider;
using Aliyun.Credentials.Utils;

using Moq;

using Xunit;

namespace aliyun_net_credentials_unit_tests.Provider
{
    public class CredentialPathTest
    {
        private const string StsBody =
            "{\"Credentials\":{\"Expiration\":\"2039-01-01T1:1:1Z\",\"AccessKeyId\":\"ak\"," +
            "\"AccessKeySecret\":\"sk\",\"SecurityToken\":\"token\"}}";

        private class StubProvider : IAlibabaCloudCredentialsProvider
        {
            private readonly CredentialModel credential;

            public StubProvider(CredentialModel credential)
            {
                this.credential = credential;
            }

            public CredentialModel GetCredentials()
            {
                return credential;
            }

            public Task<CredentialModel> GetCredentialsAsync()
            {
                return Task.FromResult(credential);
            }

            public string GetProviderName()
            {
                return "stub";
            }
        }

        private static HttpResponse JsonResponse(string body)
        {
            return new HttpResponse("http://mock")
            {
                Status = 200,
                Encoding = "UTF-8",
                ContentType = FormatType.Json,
                Content = Encoding.UTF8.GetBytes(body)
            };
        }

        private static Mock<IConnClient> StsClient(string body)
        {
            var mock = new Mock<IConnClient>();
            mock.Setup(p => p.DoAction(It.IsAny<HttpRequest>())).Returns(JsonResponse(body));
            mock.Setup(p => p.DoActionAsync(It.IsAny<HttpRequest>())).ReturnsAsync(JsonResponse(body));
            return mock;
        }

        private static CredentialModel AssumeRole(RamRoleArnCredentialProvider provider, string body)
        {
            var result = (RefreshResult<CredentialModel>)TestHelper.RunInstanceMethod(
                typeof(RamRoleArnCredentialProvider), "CreateCredential", provider,
                new object[] { StsClient(body).Object });
            return result.Value;
        }

        private static CredentialModel OidcCredential(OIDCRoleArnCredentialProvider provider)
        {
            var result = (RefreshResult<CredentialModel>)TestHelper.RunInstanceMethod(
                typeof(OIDCRoleArnCredentialProvider), "CreateCredential", provider,
                new object[] { StsClient(StsBody).Object });
            return result.Value;
        }

        [Fact]
        public void StaticAccessKeyReportsMaterialSource()
        {
            var fromParams = new StaticAKCredentialsProvider("ak", "sk");
            Assert.Equal("p,a", fromParams.GetCredentials().CredentialPath);
            Assert.Equal("p,a", fromParams.GetCredentialsAsync().Result.CredentialPath);

            var fromBuilder = new StaticAKCredentialsProvider.Builder()
                .AccessKeyId("ak").AccessKeySecret("sk").Build();
            Assert.Equal("p,a", fromBuilder.GetCredentials().CredentialPath);

            var fromConfig = new StaticAKCredentialsProvider(new Config
            {
                AccessKeyId = "ak",
                AccessKeySecret = "sk"
            });
            Assert.Equal("p,a", fromConfig.GetCredentials().CredentialPath);

            string oldAk = Environment.GetEnvironmentVariable("ALIBABA_CLOUD_ACCESS_KEY_ID");
            string oldSk = Environment.GetEnvironmentVariable("ALIBABA_CLOUD_ACCESS_KEY_SECRET");
            try
            {
                Environment.SetEnvironmentVariable("ALIBABA_CLOUD_ACCESS_KEY_ID", "env-ak");
                Environment.SetEnvironmentVariable("ALIBABA_CLOUD_ACCESS_KEY_SECRET", "env-sk");

                var fromEnv = new StaticAKCredentialsProvider.Builder().Build();
                Assert.Equal("e,a", fromEnv.GetCredentials().CredentialPath);

                var mixed = new StaticAKCredentialsProvider("ak", null);
                Assert.Equal("m,a", mixed.GetCredentials().CredentialPath);
            }
            finally
            {
                Environment.SetEnvironmentVariable("ALIBABA_CLOUD_ACCESS_KEY_ID", oldAk);
                Environment.SetEnvironmentVariable("ALIBABA_CLOUD_ACCESS_KEY_SECRET", oldSk);
            }
        }

        [Fact]
        public void StaticSecurityTokenReportsMaterialSource()
        {
            var fromParams = new StaticSTSCredentialsProvider("ak", "sk", "token");
            Assert.Equal("p,t", fromParams.GetCredentials().CredentialPath);

            var fromBuilder = new StaticSTSCredentialsProvider.Builder()
                .AccessKeyId("ak").AccessKeySecret("sk").SecurityToken("token").Build();
            Assert.Equal("p,t", fromBuilder.GetCredentials().CredentialPath);

            string oldAk = Environment.GetEnvironmentVariable("ALIBABA_CLOUD_ACCESS_KEY_ID");
            string oldSk = Environment.GetEnvironmentVariable("ALIBABA_CLOUD_ACCESS_KEY_SECRET");
            string oldToken = Environment.GetEnvironmentVariable("ALIBABA_CLOUD_SECURITY_TOKEN");
            try
            {
                Environment.SetEnvironmentVariable("ALIBABA_CLOUD_ACCESS_KEY_ID", "env-ak");
                Environment.SetEnvironmentVariable("ALIBABA_CLOUD_ACCESS_KEY_SECRET", "env-sk");
                Environment.SetEnvironmentVariable("ALIBABA_CLOUD_SECURITY_TOKEN", "env-token");

                var fromEnv = new StaticSTSCredentialsProvider.Builder().Build();
                Assert.Equal("e,t", fromEnv.GetCredentials().CredentialPath);

                var accessKeyFromEnv = new StaticAKCredentialsProvider.Builder().Build();
                Assert.Equal("e,a", accessKeyFromEnv.GetCredentials().CredentialPath);
            }
            finally
            {
                Environment.SetEnvironmentVariable("ALIBABA_CLOUD_ACCESS_KEY_ID", oldAk);
                Environment.SetEnvironmentVariable("ALIBABA_CLOUD_ACCESS_KEY_SECRET", oldSk);
                Environment.SetEnvironmentVariable("ALIBABA_CLOUD_SECURITY_TOKEN", oldToken);
            }
        }

        [Fact]
        public void EnvironmentProviderReportsEnvironmentSource()
        {
            string oldAk = AuthUtils.EnvironmentAccessKeyId;
            string oldSk = AuthUtils.EnvironmentAccesskeySecret;
            string oldToken = AuthUtils.EnvironmentSecurityToken;
            try
            {
                AuthUtils.EnvironmentAccessKeyId = "env-ak";
                AuthUtils.EnvironmentAccesskeySecret = "env-sk";
                AuthUtils.EnvironmentSecurityToken = null;
                var provider = new EnvironmentVariableCredentialsProvider();
                Assert.Equal("e,a", provider.GetCredentials().CredentialPath);
                Assert.Equal("e,a", provider.GetCredentialsAsync().Result.CredentialPath);

                AuthUtils.EnvironmentSecurityToken = "env-token";
                Assert.Equal("e,t", provider.GetCredentials().CredentialPath);
                Assert.Equal("e,t", provider.GetCredentialsAsync().Result.CredentialPath);
            }
            finally
            {
                AuthUtils.EnvironmentAccessKeyId = oldAk;
                AuthUtils.EnvironmentAccesskeySecret = oldSk;
                AuthUtils.EnvironmentSecurityToken = oldToken;
            }
        }

        [Fact]
        public void InstanceMetadataReportsInstanceRole()
        {
            var provider = new EcsRamRoleCredentialProvider.Builder()
                .RoleName("roleName")
                .DisableIMDSv1(true)
                .Build();
            try
            {
                var mock = new Mock<IConnClient>();
                mock.Setup(p => p.DoAction(It.IsAny<HttpRequest>())).Returns((HttpRequest request) =>
                {
                    if (request.Method == MethodType.PUT)
                    {
                        return new HttpResponse("http://token")
                        {
                            Status = 200,
                            Encoding = "UTF-8",
                            Content = Encoding.UTF8.GetBytes("metadata-token")
                        };
                    }
                    return new HttpResponse("http://meta")
                    {
                        Status = 200,
                        Encoding = "UTF-8",
                        ContentType = FormatType.Json,
                        Content = Encoding.UTF8.GetBytes("{\"Code\":\"Success\",\"AccessKeyId\":\"ak\"," +
                            "\"AccessKeySecret\":\"sk\",\"SecurityToken\":\"ststoken\",\"Expiration\":\"2200-08-08T01:01:01Z\"}")
                    };
                });

                var result = (RefreshResult<CredentialModel>)TestHelper.RunInstanceMethod(
                    typeof(EcsRamRoleCredentialProvider), "CreateCredential", provider,
                    new object[] { mock.Object });
                Assert.Equal("i,f,t", result.Value.CredentialPath);

                mock.Setup(p => p.DoActionAsync(It.IsAny<HttpRequest>())).ReturnsAsync((HttpRequest request) =>
                {
                    if (request.Method == MethodType.PUT)
                    {
                        return new HttpResponse("http://token")
                        {
                            Status = 200,
                            Encoding = "UTF-8",
                            Content = Encoding.UTF8.GetBytes("metadata-token")
                        };
                    }
                    return new HttpResponse("http://meta")
                    {
                        Status = 200,
                        Encoding = "UTF-8",
                        ContentType = FormatType.Json,
                        Content = Encoding.UTF8.GetBytes("{\"Code\":\"Success\",\"AccessKeyId\":\"ak\"," +
                            "\"AccessKeySecret\":\"sk\",\"SecurityToken\":\"ststoken\",\"Expiration\":\"2200-08-08T01:01:01Z\"}")
                    };
                });
                var asyncResult = (RefreshResult<CredentialModel>)TestHelper.RunInstanceMethodAsync(
                    typeof(EcsRamRoleCredentialProvider), "CreateCredentialAsync", provider,
                    new object[] { mock.Object });
                Assert.Equal("i,f,t", asyncResult.Value.CredentialPath);
            }
            finally
            {
                provider.Dispose();
            }
        }

        [Fact]
        public void OidcReportsTokenSource()
        {
            string oldToken = AuthUtils.EnvironmentOIDCToken;
            string oldTokenFile = AuthUtils.EnvironmentOIDCTokenFilePath;
            string oldTokenFileEnv = Environment.GetEnvironmentVariable("ALIBABA_CLOUD_OIDC_TOKEN_FILE");
            try
            {
                AuthUtils.EnvironmentOIDCToken = null;
                AuthUtils.EnvironmentOIDCTokenFilePath = null;
                Environment.SetEnvironmentVariable("ALIBABA_CLOUD_OIDC_TOKEN_FILE", null);

                var explicitToken = new OIDCRoleArnCredentialProvider.Builder()
                    .RoleArn("roleArn").OIDCProviderArn("providerArn").OIDCToken("explicit-token").Build();
                Assert.Equal("p,w,t", OidcCredential(explicitToken).CredentialPath);

                var explicitFile = new OIDCRoleArnCredentialProvider.Builder()
                    .RoleArn("roleArn").OIDCProviderArn("providerArn")
                    .OIDCTokenFilePath(TestHelper.GetOIDCTokenFilePath()).Build();
                Assert.Equal("p,o,w,t", OidcCredential(explicitFile).CredentialPath);

                AuthUtils.EnvironmentOIDCToken = "env-token";
                var environmentToken = new OIDCRoleArnCredentialProvider.Builder()
                    .RoleArn("roleArn").OIDCProviderArn("providerArn").Build();
                Assert.Equal("e,w,t", OidcCredential(environmentToken).CredentialPath);

                AuthUtils.EnvironmentOIDCToken = null;
                AuthUtils.EnvironmentOIDCTokenFilePath = TestHelper.GetOIDCTokenFilePath();
                Environment.SetEnvironmentVariable("ALIBABA_CLOUD_OIDC_TOKEN_FILE",
                    TestHelper.GetOIDCTokenFilePath());
                var environmentFile = new OIDCRoleArnCredentialProvider.Builder()
                    .RoleArn("roleArn").OIDCProviderArn("providerArn").Build();
                Assert.Equal("e,o,w,t", OidcCredential(environmentFile).CredentialPath);

                var emptyConfiguredFile = new OIDCRoleArnCredentialProvider.Builder()
                    .RoleArn("roleArn").OIDCProviderArn("providerArn").OIDCTokenFilePath("").Build();
                Assert.Equal("e,o,w,t", OidcCredential(emptyConfiguredFile).CredentialPath);
            }
            finally
            {
                AuthUtils.EnvironmentOIDCToken = oldToken;
                AuthUtils.EnvironmentOIDCTokenFilePath = oldTokenFile;
                Environment.SetEnvironmentVariable("ALIBABA_CLOUD_OIDC_TOKEN_FILE", oldTokenFileEnv);
            }
        }

        [Fact]
        public void OidcLegacyConstructorKeepsTheExplicitFileSource()
        {
            string oldToken = AuthUtils.EnvironmentOIDCToken;
            try
            {
                AuthUtils.EnvironmentOIDCToken = null;
                var provider = new OIDCRoleArnCredentialProvider("roleArn", "providerArn",
                    TestHelper.GetOIDCTokenFilePath());
                Assert.Equal("p,o,w,t", OidcCredential(provider).CredentialPath);
            }
            finally
            {
                AuthUtils.EnvironmentOIDCToken = oldToken;
            }
        }

        [Fact]
        public void AssumeRoleAppendsActionToInnerPath()
        {
            string oldAk = AuthUtils.EnvironmentAccessKeyId;
            string oldSk = AuthUtils.EnvironmentAccesskeySecret;
            string oldToken = AuthUtils.EnvironmentSecurityToken;
            try
            {
                AuthUtils.EnvironmentAccessKeyId = "env-ak";
                AuthUtils.EnvironmentAccesskeySecret = "env-sk";
                AuthUtils.EnvironmentSecurityToken = null;

                var accessKey = new RamRoleArnCredentialProvider(
                    new EnvironmentVariableCredentialsProvider(), "roleArn");
                Assert.Equal("e,a,r,t", AssumeRole(accessKey, StsBody).CredentialPath);

                AuthUtils.EnvironmentSecurityToken = "env-token";
                var securityToken = new RamRoleArnCredentialProvider(
                    new EnvironmentVariableCredentialsProvider(), "roleArn");
                Assert.Equal("e,t,r,t", AssumeRole(securityToken, StsBody).CredentialPath);

                var nested = new RamRoleArnCredentialProvider(
                    new StubProvider(new CredentialModel
                    {
                        AccessKeyId = "ak",
                        AccessKeySecret = "sk",
                        SecurityToken = "token",
                        Type = AuthConstant.RamRoleArn,
                        CredentialPath = "e,a,r,t"
                    }), "roleArn");
                Assert.Equal("e,a,r,t,r,t", AssumeRole(nested, StsBody).CredentialPath);

                var unknown = new RamRoleArnCredentialProvider(
                    new StubProvider(new CredentialModel
                    {
                        AccessKeyId = "ak",
                        AccessKeySecret = "sk",
                        SecurityToken = "token"
                    }), "roleArn");
                Assert.Equal("u,r,t", AssumeRole(unknown, StsBody).CredentialPath);
            }
            finally
            {
                AuthUtils.EnvironmentAccessKeyId = oldAk;
                AuthUtils.EnvironmentAccesskeySecret = oldSk;
                AuthUtils.EnvironmentSecurityToken = oldToken;
            }
        }

        [Fact]
        public void CliProfileRewritesTheMaterialSource()
        {
            string oldProfile = Environment.GetEnvironmentVariable("ALIBABA_CLOUD_PROFILE");
            try
            {
                Environment.SetEnvironmentVariable("ALIBABA_CLOUD_PROFILE", null);
                var cli = new CLIProfileCredentialsProvider("AK");
                var credential = cli.GetCredentials(TestHelper.GetCLIConfigFilePath("full"));
                Assert.Equal("c,a", credential.CredentialPath);

                var fromProfile = cli.WrapCredential(new CredentialModel
                {
                    AccessKeyId = "ak",
                    AccessKeySecret = "sk",
                    SecurityToken = "token",
                    CredentialPath = "p,a,r,t"
                });
                Assert.Equal("c,a,r,t", fromProfile.CredentialPath);

                var nested = cli.WrapCredential(new CredentialModel
                {
                    AccessKeyId = "ak",
                    AccessKeySecret = "sk",
                    SecurityToken = "token",
                    CredentialPath = "p,a,r,t,r,t"
                });
                Assert.Equal("c,a,r,t,r,t", nested.CredentialPath);

                var unknownPath = cli.WrapCredential(new CredentialModel
                {
                    AccessKeyId = "ak",
                    AccessKeySecret = "sk",
                    SecurityToken = "token"
                });
                Assert.Equal("c,t", unknownPath.CredentialPath);

                var unknownType = cli.WrapCredential(new CredentialModel
                {
                    AccessKeyId = "ak",
                    AccessKeySecret = "sk"
                });
                Assert.Equal("c,a", unknownType.CredentialPath);
            }
            finally
            {
                Environment.SetEnvironmentVariable("ALIBABA_CLOUD_PROFILE", oldProfile);
            }
        }

        [Fact]
        public void SdkProfileRewritesTheMaterialSource()
        {
            var provider = new ProfileCredentialsProvider();
            var assumed = provider.WrapCredentialPath(new CredentialModel
            {
                AccessKeyId = "ak",
                AccessKeySecret = "sk",
                SecurityToken = "token",
                CredentialPath = "p,a,r,t"
            });
            Assert.Equal("s,a,r,t", assumed.CredentialPath);

            var unknownPath = provider.WrapCredentialPath(new CredentialModel
            {
                AccessKeyId = "ak",
                AccessKeySecret = "sk",
                SecurityToken = "token"
            });
            Assert.Equal("s,t", unknownPath.CredentialPath);

            var unknownType = provider.WrapCredentialPath(new CredentialModel
            {
                AccessKeyId = "ak",
                AccessKeySecret = "sk"
            });
            Assert.Equal("s,a", unknownType.CredentialPath);

            Assert.Null(provider.WrapCredentialPath(null));

            string oldFile = AuthUtils.EnvironmentCredentialsFile;
            string oldClientType = AuthUtils.ClientType;
            try
            {
                AuthUtils.EnvironmentCredentialsFile = TestHelper.GetIniFilePath();
                AuthUtils.ClientType = "default";
                var credential = provider.GetCredentials();
                Assert.Equal("s,a", credential.CredentialPath);
                Assert.Equal("s,a", provider.GetCredentialsAsync().Result.CredentialPath);
            }
            finally
            {
                AuthUtils.EnvironmentCredentialsFile = oldFile;
                AuthUtils.ClientType = oldClientType;
            }
        }

        [Fact]
        public void DefaultProviderPassesTheSnapshotPathThrough()
        {
            var provider = new DefaultCredentialsProvider(false);
            provider.AddCredentialsProvider(new StubProvider(new CredentialModel
            {
                AccessKeyId = "ak",
                AccessKeySecret = "sk",
                CredentialPath = "e,a"
            }));
            Assert.Equal("e,a", provider.GetCredentials().CredentialPath);
            Assert.Equal("e,a", provider.GetCredentialsAsync().Result.CredentialPath);

            var tokenProvider = new DefaultCredentialsProvider(false);
            tokenProvider.AddCredentialsProvider(new StubProvider(new CredentialModel
            {
                AccessKeyId = "ak",
                AccessKeySecret = "sk",
                SecurityToken = "token",
                CredentialPath = "e,t"
            }));
            Assert.Equal("e,t", tokenProvider.GetCredentials().CredentialPath);
        }

        [Fact]
        public void OpaqueProducersReportTheirOwnPath()
        {
            var uri = new URLCredentialProvider(new Config { CredentialsURI = "http://10.10.10.10" });
            var uriResult = (RefreshResult<CredentialModel>)TestHelper.RunInstanceMethod(
                typeof(URLCredentialProvider), "CreateCredential", uri,
                new object[] { StsClient("{\"Expiration\":\"2019-01-01T1:1:1Z\",\"Code\":\"Success\"," +
                    "\"AccessKeyId\":\"ak\",\"AccessKeySecret\":\"sk\",\"SecurityToken\":\"token\"}").Object });
            Assert.Equal("h,t", uriResult.Value.CredentialPath);

            var external = new ExternalCredentialProvider.Builder().ProcessCommand("echo").Build();
            var externalResult = (CredentialModel)TestHelper.RunInstanceMethod(
                typeof(ExternalCredentialProvider), "ParseCredentialResponse", external,
                new object[] { "{\"access_key_id\":\"ak\",\"access_key_secret\":\"sk\",\"sts_token\":\"token\"," +
                    "\"mode\":\"StsToken\",\"expiration\":\"2019-01-01T1:1:1Z\"}" });
            Assert.Equal("x,t", externalResult.CredentialPath);

            var externalAk = (CredentialModel)TestHelper.RunInstanceMethod(
                typeof(ExternalCredentialProvider), "ParseCredentialResponse", external,
                new object[] { "{\"access_key_id\":\"ak\",\"access_key_secret\":\"sk\",\"mode\":\"AK\"," +
                    "\"expiration\":\"\"}" });
            Assert.Equal("x,a", externalAk.CredentialPath);
            Assert.Equal(AuthConstant.AccessKey, externalAk.Type);

            var cloudSso = new CloudSSOCredentialProvider.Builder()
                .SignInUrl("https://signin.aliyuncs.com/saml/sso")
                .AccountId("accountId")
                .AccessConfig("accessConfig")
                .AccessToken("token")
                .AccessTokenExpire(4102444800)
                .Build();
            var cloudSsoResult = (RefreshResult<CredentialModel>)TestHelper.RunInstanceMethod(
                typeof(CloudSSOCredentialProvider), "GetNewSessionCredentials", cloudSso,
                new object[] { StsClient("{\"CloudCredential\":{\"AccessKeyId\":\"ak\",\"AccessKeySecret\":\"sk\"," +
                    "\"SecurityToken\":\"token\",\"Expiration\":\"2019-12-12T1:1:1Z\"}}").Object });
            Assert.Equal("p,l,t", cloudSsoResult.Value.CredentialPath);

            var oauth = new OAuthCredentialProvider.Builder()
                .ClientId("clientId")
                .SignInUrl("https://oauth.aliyun.com")
                .AccessToken("accessToken")
                .AccessTokenExpire(4102444800)
                .Build();
            var oauthResult = (RefreshResult<CredentialModel>)TestHelper.RunInstanceMethod(
                typeof(OAuthCredentialProvider), "GetNewSessionCredentials", oauth,
                new object[] { StsClient("{\"accessKeyId\":\"ak\",\"accessKeySecret\":\"sk\"," +
                    "\"securityToken\":\"token\",\"expiration\":\"2019-12-12T1:1:1Z\"}").Object });
            Assert.Equal("p,v,t", oauthResult.Value.CredentialPath);

            var rsa = new RsaKeyPairCredentialProvider("publicKeyId", "privateKey");
            var rsaResult = (RefreshResult<CredentialModel>)TestHelper.RunInstanceMethod(
                typeof(RsaKeyPairCredentialProvider), "CreateCredential", rsa,
                new object[] { StsClient("{\"SessionAccessKey\":{\"SessionAccessKeyId\":\"ak\"," +
                    "\"SessionAccessKeySecret\":\"sk\",\"Expiration\":\"2019-12-12T1:1:1Z\"}}").Object });
            Assert.Equal("p,q,a", rsaResult.Value.CredentialPath);
        }

        [Fact]
        public void ParameterProviderDescribesHandedInMaterial()
        {
            var accessKey = new StaticCredentialsProvider(new CredentialModel
            {
                AccessKeyId = "ak",
                AccessKeySecret = "sk",
                Type = AuthConstant.AccessKey
            });
            Assert.Equal("p,a", accessKey.GetCredentials().CredentialPath);
            Assert.Equal("p,a", accessKey.GetCredentialsAsync().Result.CredentialPath);

            var securityToken = new StaticCredentialsProvider(new CredentialModel
            {
                AccessKeyId = "ak",
                AccessKeySecret = "sk",
                SecurityToken = "token",
                Type = AuthConstant.Sts
            });
            Assert.Equal("p,t", securityToken.GetCredentials().CredentialPath);

            var bearer = new StaticCredentialsProvider(new CredentialModel
            {
                AccessKeyId = "token",
                Type = AuthConstant.BeareaToken
            });
            Assert.Equal("p,b", bearer.GetCredentials().CredentialPath);

            var unknownType = new StaticCredentialsProvider(new CredentialModel
            {
                Type = "opaque"
            });
            Assert.Equal("", unknownType.GetCredentials().CredentialPath);

            var alreadyKnown = new StaticCredentialsProvider(new CredentialModel
            {
                Type = AuthConstant.AccessKey,
                CredentialPath = "s,a,r,t"
            });
            Assert.Equal("s,a,r,t", alreadyKnown.GetCredentials().CredentialPath);

            var empty = new StaticCredentialsProvider(null);
            Assert.Null(empty.GetCredentials());
        }

        [Fact]
        public void HelpersEncodeSourcesActionsAndTypes()
        {
            Assert.Equal("p,a", CredentialPathUtils.Path(CredentialPathUtils.SourceParams, null));
            Assert.Equal("e,t", CredentialPathUtils.Path(CredentialPathUtils.SourceEnv, "token"));
            Assert.Equal("p", CredentialPathUtils.MaterialSource(2, 0));
            Assert.Equal("e", CredentialPathUtils.MaterialSource(0, 2));
            Assert.Equal("m", CredentialPathUtils.MaterialSource(1, 1));
            Assert.Equal("p,a", CredentialPathUtils.ParameterPath(AuthConstant.AccessKey, null));
            Assert.Equal("", CredentialPathUtils.ParameterPath(AuthConstant.RamRoleArn, null));
            Assert.Equal("p,t", CredentialPathUtils.ParameterPath(null, "token"));
            Assert.Equal("p,b", CredentialPathUtils.ParameterPath(AuthConstant.BeareaToken, null));
            Assert.Equal("", CredentialPathUtils.ParameterPath(AuthConstant.RsaKeyPair, null));
            Assert.Equal("u,r,t", CredentialPathUtils.AppendAction("", CredentialPathUtils.ActionAssumeRole,
                CredentialPathUtils.TypeSts));
            Assert.Equal("s,a,r,t", CredentialPathUtils.AppendAction("s,a", CredentialPathUtils.ActionAssumeRole,
                CredentialPathUtils.TypeSts));
            Assert.Equal("", CredentialPathUtils.RewriteSource("", CredentialPathUtils.SourceSdkProfile));
            Assert.Equal("s,a", CredentialPathUtils.RewriteSource("p,a", CredentialPathUtils.SourceSdkProfile));
            Assert.Equal("s,raw", CredentialPathUtils.RewriteSource("raw", CredentialPathUtils.SourceSdkProfile));
            Assert.Equal("c,a", CredentialPathUtils.FromProfile("", CredentialPathUtils.SourceCliProfile, null));
            Assert.Equal("c,t", CredentialPathUtils.FromProfile(null, CredentialPathUtils.SourceCliProfile, "token"));
            Assert.Equal("c,t,r,t", CredentialPathUtils.FromProfile("p,t,r,t", CredentialPathUtils.SourceCliProfile, "token"));
            Assert.Equal("m,t", CredentialPathUtils.FromProfile("m,t", CredentialPathUtils.SourceCliProfile, "token"));
            Assert.Equal("i,f,t", CredentialPathUtils.FromProfile("i,f,t", CredentialPathUtils.SourceCliProfile, "token"));

            Assert.Equal("p", CredentialPathUtils.ResolveOidcTokenSource("token", "env", false));
            Assert.Equal("e", CredentialPathUtils.ResolveOidcTokenSource(null, "env", false));
            Assert.Equal("p,o", CredentialPathUtils.ResolveOidcTokenSource(null, null, true));
            Assert.Equal("e,o", CredentialPathUtils.ResolveOidcTokenSource(null, null, false));

            foreach (string source in new[]
            {
                CredentialPathUtils.SourceParams, CredentialPathUtils.SourceEnv, CredentialPathUtils.SourceSystem,
                CredentialPathUtils.SourceSdkProfile, CredentialPathUtils.SourceCliProfile,
                CredentialPathUtils.SourceInstance, CredentialPathUtils.SourceOidcFile,
                CredentialPathUtils.SourceRsaFile, CredentialPathUtils.SourceUri,
                CredentialPathUtils.SourceExternal, CredentialPathUtils.SourceMaterial,
                CredentialPathUtils.SourceUnknown
            })
            {
                Assert.True(CredentialPathUtils.IsKnownSource(source));
            }
            Assert.False(CredentialPathUtils.IsKnownSource("z"));
            Assert.False(CredentialPathUtils.IsKnownSource(null));
        }
    }
}
