using System;

namespace Aliyun.Credentials.Utils
{
    /// <summary>
    /// Encodes the acquisition path reported next to a credential snapshot.
    /// <para>Sources: p caller parameters, e environment variables, j JVM system properties, s SDK profile,
    /// c CLI profile, i instance metadata, o OIDC file, k RSA private key file, h HTTP credentials URI,
    /// x external process, m mixed material, u unknown. Actions: f instance role, w OIDC exchange,
    /// r AssumeRole, l CloudSSO, v OAuth, q RSA session key, g opaque upstream.
    /// Types: a AK/SK, t STS, b Bearer, d ID token, y RSA key pair, z unknown.</para>
    /// <para>Tokens are comma separated in acquisition order; the last token is the final credential type.
    /// The whole field is "u" when nothing is known.</para>
    /// </summary>
    public class CredentialPathUtils
    {
        public const string SourceParams = "p";
        public const string SourceEnv = "e";
        public const string SourceSystem = "j";
        public const string SourceSdkProfile = "s";
        public const string SourceCliProfile = "c";
        public const string SourceInstance = "i";
        public const string SourceOidcFile = "o";
        public const string SourceRsaFile = "k";
        public const string SourceUri = "h";
        public const string SourceExternal = "x";
        public const string SourceMaterial = "m";
        public const string SourceUnknown = "u";

        public const string ActionInstanceRole = "f";
        public const string ActionOidc = "w";
        public const string ActionAssumeRole = "r";
        public const string ActionCloudSso = "l";
        public const string ActionOAuth = "v";
        public const string ActionRsa = "q";
        public const string ActionOpaque = "g";

        public const string TypeAk = "a";
        public const string TypeSts = "t";
        public const string TypeBearer = "b";
        public const string TypeIdToken = "d";
        public const string TypeRsa = "y";
        public const string TypeUnknown = "z";

        /// <summary>
        /// Report whether the token is one of the known source codes.
        /// </summary>
        public static bool IsKnownSource(string token)
        {
            switch (token)
            {
                case SourceParams:
                case SourceEnv:
                case SourceSystem:
                case SourceSdkProfile:
                case SourceCliProfile:
                case SourceInstance:
                case SourceOidcFile:
                case SourceRsaFile:
                case SourceUri:
                case SourceExternal:
                case SourceMaterial:
                case SourceUnknown:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Report where the material came from when a provider accepts both explicit
        /// parameters and environment fallbacks.
        /// </summary>
        /// <param name="explicitFields">number of fields supplied by the caller</param>
        /// <param name="fromEnvFields">number of fields read from the environment</param>
        public static string MaterialSource(int explicitFields, int fromEnvFields)
        {
            if (fromEnvFields == 0)
            {
                return SourceParams;
            }
            if (explicitFields == 0)
            {
                return SourceEnv;
            }
            return SourceMaterial;
        }

        /// <summary>
        /// Report the final material type this snapshot represents.
        /// </summary>
        public static string MaterialType(string securityToken)
        {
            return string.IsNullOrEmpty(securityToken) ? TypeAk : TypeSts;
        }

        /// <summary>
        /// Encode a path whose material came directly from one known source.
        /// </summary>
        public static string Path(string source, string securityToken)
        {
            return source + "," + MaterialType(securityToken);
        }

        /// <summary>
        /// Encode the path of a credential handed to a provider as parameters. The
        /// type of the handed in snapshot decides the final type token; types this
        /// helper cannot describe keep an empty path so consumers fall back to the
        /// provider-name mapping.
        /// </summary>
        public static string ParameterPath(string type, string securityToken)
        {
            if (TypeBearer == type || AuthConstant.BeareaToken == type)
            {
                return SourceParams + "," + TypeBearer;
            }
            if (TypeSts == type || AuthConstant.Sts == type || !string.IsNullOrEmpty(securityToken))
            {
                return SourceParams + "," + TypeSts;
            }
            if (string.IsNullOrEmpty(type) || AuthConstant.AccessKey == type || TypeAk == type)
            {
                return SourceParams + "," + TypeAk;
            }
            return "";
        }

        /// <summary>
        /// Replace the source of an inner path with the outer source, keeping the
        /// observed material and actions. It is used when a profile provider drills
        /// into another provider: the profile is the real origin of the material even
        /// though the inner provider read it.
        /// </summary>
        public static string RewriteSource(string innerPath, string source)
        {
            if (string.IsNullOrEmpty(innerPath))
            {
                return "";
            }
            string[] tokens = innerPath.Split(',');
            if (tokens.Length > 0 && IsKnownSource(tokens[0]))
            {
                tokens[0] = source;
                return string.Join(",", tokens);
            }
            return source + "," + innerPath;
        }

        /// <summary>
        /// Attribute credentials passed by the profile while preserving sources
        /// that the inner provider observed itself.
        /// </summary>
        public static string FromProfile(string innerPath, string source, string securityToken)
        {
            if (string.IsNullOrEmpty(innerPath))
            {
                return Path(source, securityToken);
            }
            if (innerPath.StartsWith(SourceParams + ",", StringComparison.Ordinal))
            {
                return source + innerPath.Substring(SourceParams.Length);
            }
            return innerPath;
        }

        /// <summary>
        /// Append one action and the final credential type to an already ordered
        /// path, preserving duplicates.
        /// </summary>
        public static string AppendAction(string path, string action, string typeCode)
        {
            string basePath = string.IsNullOrEmpty(path) ? SourceUnknown : path;
            return basePath + "," + action + "," + typeCode;
        }

        /// <summary>
        /// Record where the OIDC token comes from: an explicit token, the environment
        /// token, an explicit token file or the environment token file, in that order
        /// of precedence.
        /// </summary>
        public static string ResolveOidcTokenSource(string explicitToken, string environmentToken, bool explicitTokenFile)
        {
            if (!string.IsNullOrEmpty(explicitToken))
            {
                return SourceParams;
            }
            if (!string.IsNullOrEmpty(environmentToken))
            {
                return SourceEnv;
            }
            if (explicitTokenFile)
            {
                return SourceParams + "," + SourceOidcFile;
            }
            return SourceEnv + "," + SourceOidcFile;
        }
    }
}
