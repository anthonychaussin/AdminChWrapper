namespace AdminChWrapper.Exceptions
{
    /// <summary>
    /// Raised when a Swiss UID/VAT identifier is invalid or unavailable.
    /// </summary>
    public sealed class InvalidVatException : Exception
    {
        /// <summary>
        /// Gets the UID/VAT value that caused the failure, when available.
        /// </summary>
        public string? Vat { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="InvalidVatException"/> class.
        /// </summary>
        /// <param name="message">The error message.</param>
        /// <param name="vat">The related VAT/UID value.</param>
        /// <param name="innerException">The optional inner exception.</param>
        public InvalidVatException(string message, string? vat = null, Exception? innerException = null)
            : base(message, innerException)
        {
            Vat = vat;
        }
    }
}
