namespace AdminChWrapper.Models
{
    /// <summary>
    /// Postal address details for a company.
    /// </summary>
    public class Address
    {
        /// <summary>
        /// Gets or sets the first address line.
        /// </summary>
        public string? Line1 { get; set; }

        /// <summary>
        /// Gets or sets the second address line.
        /// </summary>
        public string? Line2 { get; set; }

        /// <summary>
        /// Gets or sets the street name.
        /// </summary>
        public string? Street { get; set; }

        /// <summary>
        /// Gets or sets the house number.
        /// </summary>
        public string? Number { get; set; }

        /// <summary>
        /// Gets or sets the town.
        /// </summary>
        public string? Town { get; set; }

        /// <inheritdoc />
        public override string ToString()
        {
            var parts = new List<string>();

            if (!string.IsNullOrWhiteSpace(Line1))
            {
                parts.Add(Line1);
            }

            if (!string.IsNullOrWhiteSpace(Line2))
            {
                parts.Add(Line2);
            }

            string streetAndNumber = string.Join(' ', new[] { Street, Number }.Where(static s => !string.IsNullOrWhiteSpace(s)));
            if (!string.IsNullOrWhiteSpace(streetAndNumber))
            {
                parts.Add(streetAndNumber);
            }

            if (!string.IsNullOrWhiteSpace(Town))
            {
                parts.Add(Town);
            }

            return string.Join(", ", parts);
        }
    }
}
