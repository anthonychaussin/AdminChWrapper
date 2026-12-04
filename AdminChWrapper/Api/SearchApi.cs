using AdminChWrapper.Exceptions;
using AdminChWrapper.Models;
using System.ServiceModel;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using WseAdmin.Enums;
using WseAdmin.Models;
using WseAdmin.Models.Organisation;
using WseAdmin.Models.UidEntity;

namespace AdminChWrapper.Api
{
    /// <summary>
    /// Client helpers for searching the Swiss UID/IDE public registry.
    /// </summary>
    public partial class SearchApi
    {
        private static readonly string JsonPath = Path.Combine(".", "resources", "organisations.json");
        private static readonly Lock CacheFileLock = new();
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            PropertyNameCaseInsensitive = true,
            WriteIndented = false,
            Converters = { new JsonStringEnumConverter() },
        };

        /// <summary>
        /// Gets or sets the in-memory organisation cache keyed by UID organisation id.
        /// </summary>
        public Dictionary<int, Organisation> Organizations { get; set; } = [];

        /// <summary>
        /// Gets the generated WCF client used to call the public services.
        /// </summary>
        public PublicServicesClient ClientBase { get; }

        /// <summary>
        /// Gets or sets the list of UID organisation ids known to be invalid or inaccessible.
        /// </summary>
        public HashSet<int> BadVAT { get; set; } = [0, 1001001];

        /// <summary>
        /// Initializes a new instance of the <see cref="SearchApi"/> class.
        /// </summary>
        public SearchApi() : this(LoadJson()) { }

        /// <summary>
        /// Initializes a new instance of the <see cref="SearchApi"/> class.
        /// </summary>
        /// <param name="organisations">The organisations seed cache.</param>
        public SearchApi(List<Organisation> organisations)
        {
            Organizations = organisations.ToDictionary(
                o => int.Parse(o.organisation.organisationIdentification.uid.uidOrganisationId),
                o => o);
            ClientBase = new PublicServicesClient();
        }

        /// <summary>
        /// Executes a public registry search.
        /// </summary>
        /// <param name="searchRequest">The search request.</param>
        /// <param name="searchConfiguration">The search configuration.</param>
        /// <returns>The search response.</returns>
        public Task<UidEntitySearchResponse> Search(
            UidEntityPublicSearchRequest searchRequest,
            SearchConfiguration searchConfiguration)
            => ClientBase.SearchAsync(searchRequest, searchConfiguration);

        /// <summary>
        /// Searches an organisation by numeric UID.
        /// </summary>
        /// <typeparam name="T">The desired organisation representation.</typeparam>
        /// <param name="vatIde">The numeric UID organisation id.</param>
        /// <returns>The matching organisation representation.</returns>
        public T VatSearch<T>(int vatIde) where T : IOrganisation
            => VatSearchAsync<T>(vatIde).GetAwaiter().GetResult();

        /// <summary>
        /// Gets the sample organisation supplied by the UID web service.
        /// </summary>
        /// <returns>A sample organisation.</returns>
        public Task<Organisation> GetOrganisationSample()
        {
            return ClientBase.GetOrganisationSampleAsync();
        }

        /// <summary>
        /// Gets the organisations matching a UID.
        /// </summary>
        /// <param name="uid">The UID structure.</param>
        /// <returns>The matching organisations.</returns>
        public Task<Organisation[]> GetByUID(UidStructure uid)
        {
            return ClientBase.GetByUIDAsync(uid);
        }

        /// <summary>
        /// Gets the organisation matching a numeric UID.
        /// </summary>
        /// <param name="uid">The nine-digit UID.</param>
        /// <returns>The matching organisations.</returns>
        public Task<Organisation[]> GetByUID(int uid)
        {
            return GetByUID(new UidStructure
            {
                uidOrganisationIdCategorie = UidOrganisationIdCategorie.CHE,
                uidOrganisationId = uid.ToString(),
            });
        }

        /// <summary>
        /// Gets the organisation matching a formatted UID.
        /// </summary>
        /// <param name="uid">The UID, with or without the CHE prefix and separators.</param>
        /// <returns>The matching organisations.</returns>
        public Task<Organisation[]> GetByUID(string uid)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(uid);

            if (!int.TryParse(VatParser().Replace(uid.ToLowerInvariant(), string.Empty), out int parsedUid))
            {
                throw new InvalidVatException("VAT number format is invalid", uid);
            }

            return GetByUID(parsedUid);
        }

        /// <summary>
        /// Validates a UID with the UID web service.
        /// </summary>
        /// <param name="uid">The UID to validate.</param>
        /// <returns><see langword="true"/> when the UID is registered.</returns>
        public Task<bool> ValidateUID(string uid)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(uid);
            return ClientBase.ValidateUIDAsync(uid);
        }

        /// <summary>
        /// Validates a VAT number with the UID web service.
        /// </summary>
        /// <param name="vatNumber">The VAT number to validate.</param>
        /// <returns><see langword="true"/> when the VAT number is active.</returns>
        public Task<bool> ValidateVatNumber(string vatNumber)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(vatNumber);
            return ClientBase.ValidateVatNumberAsync(vatNumber);
        }

        /// <summary>
        /// Vats the search.
        /// </summary>
        /// <typeparam name="T">The desired organisation representation.</typeparam>
        /// <param name="vatIde">The UID string.</param>
        /// <returns>The matching organisation representation.</returns>
        public T VatSearch<T>(string vatIde) where T : IOrganisation
            => VatSearchAsync<T>(vatIde).GetAwaiter().GetResult();

        /// <summary>
        /// Asynchronously searches an organisation by numeric UID.
        /// </summary>
        /// <typeparam name="T">The desired organisation representation.</typeparam>
        /// <param name="vatIde">The numeric UID organisation id.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The matching organisation representation.</returns>
        public async Task<T> VatSearchAsync<T>(int vatIde, CancellationToken cancellationToken = default)
            where T : IOrganisation
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(vatIde);

            if (BadVAT.Contains(vatIde))
            {
                throw new InvalidVatException("VAT number is incorrect or not accessible", vatIde.ToString());
            }

            if (Organizations.Count == 0 || !Organizations.TryGetValue(vatIde, out Organisation? organisationFound))
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    if (!await ClientBase.ValidateUIDAsync("CHE" + vatIde).ConfigureAwait(false))
                    {
                        BadVAT.Add(vatIde);
                        throw new InvalidVatException("VAT number is incorrect or not accessible", vatIde.ToString());
                    }

                    UidEntitySearchResponse response = await Search(
                        new UidEntityPublicSearchRequest
                        {
                            Item = new UidStructure { uidOrganisationId = vatIde.ToString() },
                        },
                        new SearchConfiguration
                        {
                            searchMode = SearchMode.Auto,
                            maxNumberOfRecords = 1,
                            searchNameAndAddressHistory = false,
                        }).ConfigureAwait(false);

                    organisationFound = response.uidEntitySearchResultItem?[0].organisation
                        ?? throw new InvalidVatException("VAT number not found", vatIde.ToString());

                    AddToOrganisation(
                        int.Parse(organisationFound.organisation.organisationIdentification.uid.uidOrganisationId),
                        organisationFound);
                }
                catch (FaultException ex)
                {
                    BadVAT.Add(vatIde);
                    throw new InvalidVatException("VAT number not found", vatIde.ToString(), ex);
                }
            }

            return MapOrganisation<T>(organisationFound);
        }

        /// <summary>
        /// Asynchronously searches an organisation by UID string.
        /// </summary>
        /// <typeparam name="T">The desired organisation representation.</typeparam>
        /// <param name="vatIde">The UID string.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The matching organisation representation.</returns>
        public Task<T> VatSearchAsync<T>(string vatIde, CancellationToken cancellationToken = default)
            where T : IOrganisation
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(vatIde);

            if (!int.TryParse(VatParser().Replace(vatIde.ToLowerInvariant(), string.Empty), out int parsedVat))
            {
                throw new InvalidVatException("VAT number format is invalid", vatIde);
            }

            return VatSearchAsync<T>(parsedVat, cancellationToken);
        }

        /// <summary>
        /// Clears the in-memory organisation cache.
        /// </summary>
        /// <returns><see langword="true"/> when the cache is empty.</returns>
        public bool CleanCache()
        {
            Organizations.Clear();
            return Organizations.Count == 0;
        }

        private static T MapOrganisation<T>(Organisation organisation) where T : IOrganisation
        {
            if (typeof(T) == typeof(Organisation))
            {
                return (T)(object)organisation;
            }

            return (T)(object)Company.CompanyFromOrganisation(organisation);
        }

        /// <summary>
        /// Loads the organisations cache from disk.
        /// </summary>
        /// <returns>The cached organisations.</returns>
        private static List<Organisation> LoadJson()
        {
            if (!File.Exists(JsonPath))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(JsonPath))!);
                File.WriteAllText(JsonPath, "[]", Encoding.UTF8);
                return [];
            }

            string json = File.ReadAllText(JsonPath, Encoding.UTF8);
            return JsonSerializer.Deserialize<List<Organisation>>(json, JsonOptions) ?? [];
        }

        /// <summary>
        /// Adds an organisation to the in-memory and on-disk cache.
        /// </summary>
        /// <param name="organisationId">The organisation id.</param>
        /// <param name="organisation">The organisation payload.</param>
        private void AddToOrganisation(int organisationId, Organisation organisation)
        {
            if (!Organizations.TryAdd(organisationId, organisation))
            {
                return;
            }

            lock (CacheFileLock)
            {
                List<Organisation> organisations = LoadJson();
                if (organisations.Exists(o =>
                        int.Parse(o.organisation.organisationIdentification.uid.uidOrganisationId) == organisationId))
                {
                    return;
                }

                organisations.Add(organisation);
                string json = JsonSerializer.Serialize(organisations, JsonOptions);
                File.WriteAllText(JsonPath, json, Encoding.UTF8);
            }
        }

        /// <summary>
        /// Regex used to strip CHE formatting characters from a VAT/UID string.
        /// </summary>
        /// <returns>The generated regular expression.</returns>
        [GeneratedRegex(@"[che\-\. ]")]
        private static partial Regex VatParser();
    }
}
