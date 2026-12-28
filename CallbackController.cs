using EAMHarness.Web.App_Start;
using EAMHarness.Web.Common;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NLog;
using PBEDMSP.Web.Common;
using System;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Web.Mvc;
using static System.Convert;

namespace PBEDMSP.Web.Controllers
{
    [OutputCache(NoStore = true, Duration = 0, VaryByParam = "*")]
    public class CallbackController : Controller
    {
        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();
        private static readonly Client client = Client.Instance;
        private readonly string issuer = AppConfig.Instance.GetIssuer();
        private readonly string jwksUrl = AppConfig.Instance.GetJwksUri();

        private JObject idTokenObj;

        public ActionResult Index()
        {
            // Log all query string parameters
            foreach (string key in Request.QueryString.AllKeys)
            {
                Logger.Info("QueryString[{0}] = {1}", key, Request.QueryString[key]);
            }

            // Log all form parameters
            foreach (string key in Request.Form.AllKeys)
            {
                Logger.Info("Form[{0}] = {1}", key, Request.Form[key]);
            }

            // Log all cookies
            foreach (string key in Request.Cookies.AllKeys)
            {
                Logger.Info("Cookie[{0}] = {1}", key, Request.Cookies[key]?.Value);
            }

            // Log all headers
            foreach (string key in Request.Headers.AllKeys)
            {
                Logger.Info("Header[{0}] = {1}", key, Request.Headers[key]);
            }

            var redirect = "";
            try
            {
                Logger.Info("CallbackController Index called with lang cookie: {0}", Request.Cookies["lang"]?.Value );
                var lang = Request.Cookies["lang"]?.Value ?? Constants.ENG;

                redirect = $"/?lang={LocaleUtils.TwoLetterName(lang)}";
                //string redirect = "/Home/ProtectedPage?lang = en";
                string stateVerfication = Request.QueryString["state"];
                var nonce = Session["Nonce"] as string;
                var state = Session["State"] as string;
                Logger.Debug("Nonce from session: {0}, State from session: {1} with Session id: {2}", nonce, state, Session.SessionID);
                Session.Remove("Nonce");
                Session.Remove("State");
                 if (string.IsNullOrEmpty(state) || !string.Equals(state, stateVerfication, StringComparison.Ordinal))
                {
                    Session["error"] = "State code does not match!";
                    Logger.Error("State code does not match! Session id: {0}, session state code: {1}, B2C state code: {2}", Session.SessionID, state, stateVerfication);
                    return Redirect(redirect);
                }

                string responseString = client.GetToken(Request.QueryString["code"]);
                redirect = SaveDataToSession(responseString, lang, nonce); // Returns updated locale if changed on GCCF chooser page
            }
            catch (JwtValidationException e)
            {
                 Session.Clear();   
                Session["error"] = e.Message;
                Logger.Error(e, "JWT validation failed in CallbackController Index method. Session ID: {0}", Session.SessionID);
            }
            catch (OAuthClientException e)
            {
                 Session.Clear();
                string error = Request.QueryString["error"];
                string errorDesc = Request.QueryString["error_description"];

                Logger.Error(e, "OAuth client exception in CallbackController Index method. Session ID: {0}, Error: {1}, Description: {2}", Session.SessionID, error, errorDesc);

                if (error == "access_denied" && errorDesc.Contains("Access denied"))
                {
                    // This is the response returned from B2C if user presses cancel on GCCF chooser page
                    Logger.Info("User cancelled sign-in on GCCF chooser page. Redirecting to index. Error: {0}", error);
                }
                else
                {
                    Session["error"] = $"Sign in failed: {e.Message} {error} {errorDesc}";
                    Logger.Error("Sign in failed in CallbackController Index method. Session ID: {0}, Error: {1}, Description: {2}", Session.SessionID, error, errorDesc);
                }
                 return Redirect(redirect);
            }
            catch(Exception e)
            {
                 Session.Clear();
                Logger.Error(e, "error when processing callback with Session: {0}", Session.SessionID);
                return Redirect(redirect);
            }


            return RedirectToAction("Index", "ProtectedZone");
        }

        public string SaveDataToSession(string tokenStr, string locale, string ceciNonce)
        {
            // Log input parameters
           // Logger.Info("SaveDataToSession called with tokenStr: {0}", tokenStr);
           // Logger.Info("SaveDataToSession called with locale: {0}", locale);
          //  Logger.Info("SaveDataToSession called with ceciNonce: {0}", ceciNonce);

            // Server side storage
            JObject tokenObj = JObject.Parse(tokenStr);
          //  Logger.Info("Parsed tokenObj: {0}", tokenObj.ToString(Formatting.None));

            //FR - 003
           // Session["access_token"] = tokenObj.GetValue("access_token");
           // Logger.Info("Session[\"access_token\"] set to: {0}", Session["access_token"]);

          //  Session["id_token"] = tokenObj.GetValue("id_token");
          //  Logger.Info("Session[\"id_token\"] set to: {0}", Session["id_token"]);

          //  Session["refresh_token"] = tokenObj.GetValue("refresh_token");
          //  Logger.Info("Session[\"refresh_token\"] set to: {0}", Session["refresh_token"]);

         //   Session["scope"] = tokenObj.GetValue("scope");
         //   Logger.Info("Session[\"scope\"] set to: {0}", Session["scope"]);
	    if (tokenObj.GetValue("id_token") == null)
            {
                Logger.Error("id_token missing from token response");

                throw new JwtValidationException("id_token  ");
            }

            if (tokenObj.GetValue("id_token") != null && IsJwtValid(tokenObj.GetValue("id_token").ToString()))
            {
                Logger.Info("id_token is present and valid.");

                string payload = idTokenObj.GetValue("decodedPayload").ToString();
                Logger.Info("Decoded JWT payload: {0}", payload);

                //FR - 003
                //Session["id_token"] = tokenObj.GetValue("id_token");
                //Logger.Info("Session[\"id_token\"] set to: {0}", Session["id_token"]);

                //Session["id_token_json0"] = idTokenObj.GetValue("decodedHeader").ToString();
                //Logger.Info("Session[\"id_token_json0\"] set to: {0}", Session["id_token_json0"]);

              //  Session["id_token_json1"] = payload;
              //  Logger.Info("Session[\"id_token_json1\"] set to: {0}", Session["id_token_json1"]);

                dynamic json = JsonConvert.DeserializeObject(payload);
                Logger.Info("Deserialized JWT payload: {0}", JsonConvert.SerializeObject(json));

                string employeeNumber = json["employeeNumber"].Value;
                Logger.Info("Extracted employeeNumber: {0}", employeeNumber);

                //Session["employeeNumber"] = employeeNumber.Trim();
                //Logger.Info("Session[\"employeeNumber\"] set to: {0}", Session["employeeNumber"]);

                string localeFromPayload = json["locale"]?.ToString();
                Logger.Info("Extracted localeFromPayload: {0}", localeFromPayload);

                string nonce = json["nonce"].ToString();
                Logger.Info("Extracted nonce from JWT payload: {0}", nonce);

                 if (string.IsNullOrEmpty(ceciNonce) || !string.Equals(nonce, ceciNonce, StringComparison.Ordinal))
                {
                 // FR - 003       
 Logger.Error("Nonce code does not match! Aborting connection, nonce: {0}, ceciNonce: {1}", nonce, ceciNonce);
                    throw new JwtValidationException("Nonce code does not match! Aborting connection");
            }

                    Session["employeeNumber"] = employeeNumber.Trim();
                Logger.Info("Session[\"employeeNumber\"] set to: {0}", Session["employeeNumber"]);

                Session["access_token"] = tokenObj.GetValue("access_token");
                Logger.Info("Session[\"access_token\"] set to: {0}", Session["access_token"]);

                Session["id_token"] = tokenObj.GetValue("id_token");
                Logger.Info("Session[\"id_token\"] set to: {0}", Session["id_token"]);

                Session["refresh_token"] = tokenObj.GetValue("refresh_token");
                Logger.Info("Session[\"refresh_token\"] set to: {0}", Session["refresh_token"]);

                Session["scope"] = tokenObj.GetValue("scope");
                Logger.Info("Session[\"scope\"] set to: {0}", Session["scope"]);

                Session["id_token_json0"] = idTokenObj.GetValue("decodedHeader").ToString();
                Logger.Info("Session[\"id_token_json0\"] set to: {0}", Session["id_token_json0"]);

                Session["id_token_json1"] = payload;
                Logger.Info("Session[\"id_token_json1\"] set to: {0}", Session["id_token_json1"]);

                // Detect language change which occurred on the GCCF chooser page
                if (!string.IsNullOrEmpty(localeFromPayload))
                {
                    Logger.Info("Returning redirect URL with localeFromPayload: /?lang={0}", LocaleUtils.TwoLetterName(localeFromPayload));
                    return $"/?lang={LocaleUtils.TwoLetterName(localeFromPayload)}";
                }
            }

            Logger.Info("Returning redirect URL with locale: /?lang={0}", locale);
            return $"/?lang={locale}";
        }

        private  string SafeDecodeBase64(string str)
        {
            return Encoding.UTF8.GetString(GetPaddedBase64String(str));
        }

        private byte[] GetPaddedBase64String(string base64Url)
        {
            string padded = base64Url.Length % 4 == 0 ? base64Url : base64Url + "====".Substring(base64Url.Length % 4);
            string base64 = padded.Replace("_", "/").Replace("-", "+");
            return FromBase64String(base64);
        }

        public bool IsJwtValid(string jwt)
        {
            string[] jwtParts = jwt.Split('.');

            string decodedHeader = SafeDecodeBase64(jwtParts[0]);
            string decodedPayload = SafeDecodeBase64(jwtParts[1]);

            idTokenObj = new JObject
            {
                { "decodedHeader", decodedHeader },
                { "decodedPayload", decodedPayload }
            };

            string keyId = JObject.Parse(decodedHeader).GetValue("kid").ToString();
            JToken keyFound = (JToken)System.Web.HttpContext.Current.Application[keyId];

            if (keyFound == null)
            {
                keyFound = FetchKeys(keyId);
                if (keyFound == null)
                {
                    Logger.Error("Key not found in JWKS endpoint or Application State. Key ID: {0}", keyId);
                    throw new JwtValidationException("Key not found in JWKS endpoint or Application State");
                }
            }
            if (!JObject.Parse(decodedPayload).GetValue("iss").ToString().Equals(issuer))
            {
                Logger.Error("Issuer validation failed. Expected: {0}, Found: {1}", issuer, JObject.Parse(decodedPayload).GetValue("iss").ToString());
                throw new JwtValidationException("Issuer not validated");
            }

            using (RSACryptoServiceProvider rsa = new RSACryptoServiceProvider())
            {
                rsa.ImportParameters(new RSAParameters()
                {
                    Modulus = GetPaddedBase64String(keyFound["n"].ToString()),
                    Exponent = GetPaddedBase64String(keyFound["e"].ToString())
                });

                using (SHA256 sha256 = SHA256.Create())
                {
                    byte[] hash = sha256.ComputeHash(Encoding.UTF8.GetBytes($"{jwtParts[0]}.{jwtParts[1]}"));

                    RSAPKCS1SignatureDeformatter rsaDeformatter = new RSAPKCS1SignatureDeformatter(rsa);
                    rsaDeformatter.SetHashAlgorithm("SHA256");

                    if (rsaDeformatter.VerifySignature(hash, GetPaddedBase64String(jwtParts[2])))
                    {
                        return true; // Jwt Validated
                    }
                    else
                    {
                        Logger.Error("Signature validation failed for JWT with Key ID: {0}", keyId);
                        throw new JwtValidationException("Could not validate signature of JWT");
                    }
                }
            }
        }

        public JToken FetchKeys(string keyId)
        {
            using (HttpClient jwksclient = new HttpClient())
            {
                jwksclient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                using (HttpResponseMessage response = jwksclient.GetAsync(jwksUrl).Result)
                {
                    if (response.IsSuccessStatusCode)
                    {
                        using (HttpContent responseContent = response.Content)
                        {
                            string responseString = responseContent.ReadAsStringAsync().Result;

                            foreach (JToken key in JObject.Parse(responseString).GetValue("keys").ToArray())
                            {
                                if (key["kid"].ToString().Equals(keyId))
                                {
                                    System.Web.HttpContext.Current.Application.Lock();
                                    System.Web.HttpContext.Current.Application[keyId] = key;
                                    System.Web.HttpContext.Current.Application.UnLock();

                                    return key;
                                }
                            }
                           // Logger.Error("Key with ID {0} not found in JWKS endpoint response", keyId);
                            throw new JwtValidationException("Key not found in JWKS endpoint");
                        }
                    }
                }
            }
            return null;
        }
    }
}