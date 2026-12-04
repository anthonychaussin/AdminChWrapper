using System.Text.RegularExpressions;
using WseAdmin.Models.Organisation;

namespace AdminChWrapper.Models
{
    /// <summary>
    /// Simplified company representation derived from a registry organisation.
    /// </summary>
    public partial class Company : IOrganisation
    {
        /// <summary>
        /// Gets or sets the numeric UID organisation id.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the organisation name.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the legal name.
        /// </summary>
        public string LegalName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the translated commercial register names.
        /// </summary>
        public List<string> TranslatedNames { get; set; } = [];

        /// <summary>
        /// Gets or sets the company address.
        /// </summary>
        public Address Address { get; set; } = new();

        /// <summary>
        /// Gets the normalized CHE VAT/UID representation (CHE-xxx.xxx.xxx).
        /// </summary>
        public string NormalizedVAT
        {
            get
            {
                string id = Id.ToString("D9");
                return $"CHE-{id[..3]}.{id.Substring(3, 3)}.{id.Substring(6, 3)}";
            }
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="Company"/> class.
        /// </summary>
        public Company() { }

        /// <summary>
        /// Creates a <see cref="Company"/> from a registry <see cref="Organisation"/>.
        /// </summary>
        /// <param name="organisationType">The source organisation.</param>
        /// <returns>The mapped company.</returns>
        public static Company CompanyFromOrganisation(Organisation organisationType)
        {
            ArgumentNullException.ThrowIfNull(organisationType);

            var organisation = organisationType.organisation
                ?? throw new ArgumentException("Organisation payload is missing.", nameof(organisationType));
            var identification = organisation.organisationIdentification
                ?? throw new ArgumentException("Organisation identification is missing.", nameof(organisationType));
            var address = organisation.address?.FirstOrDefault()
                ?? throw new ArgumentException("Organisation address is missing.", nameof(organisationType));

            return new Company
            {
                Id = int.Parse(identification.uid.uidOrganisationId),
                Name = identification.organisationName ?? string.Empty,
                LegalName = identification.organisationLegalName ?? string.Empty,
                TranslatedNames = ListTranslatedNameParser(
                    organisationType.commercialRegisterInformation?.commercialRegisterNameTranslation),
                Address = new Address
                {
                    Line1 = address.addressLine1,
                    Line2 = address.addressLine2,
                    Street = address.street,
                    Number = address.houseNumber,
                    Town = address.town,
                }
            };
        }

        /// <summary>
        /// Creates a <see cref="Company"/> from a registry <see cref="Organisation"/>.
        /// </summary>
        /// <param name="organisationType">The source organisation.</param>
        /// <returns>The mapped company.</returns>
        [Obsolete("Use CompanyFromOrganisation instead.")]
        public static Company CompanyFromOrganistation(Organisation organisationType)
            => CompanyFromOrganisation(organisationType);

        /// <summary>
        /// Parses translated commercial register names separated by ") (".
        /// </summary>
        /// <param name="translatedNames">The raw translated names payload.</param>
        /// <returns>The parsed names.</returns>
        public static List<string> ListTranslatedNameParser(string? translatedNames)
        {
            if (string.IsNullOrWhiteSpace(translatedNames))
            {
                return [];
            }

            return TranslatedNamesSplitter()
                .Replace(translatedNames, " § ")
                .Split(" § ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(n => n.Trim('(', ')', ' '))
                .Where(static n => n.Length > 0)
                .ToList();
        }

        /// <summary>
        /// Generated regex used to split translated names.
        /// </summary>
        /// <returns>The regular expression.</returns>
        [GeneratedRegex(@"\) \(")]
        private static partial Regex TranslatedNamesSplitter();
    }
}
