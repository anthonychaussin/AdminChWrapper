using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AdminChWrapper.Models.Tests
{
    /// <summary>
    /// Tests for <see cref="Company"/>.
    /// </summary>
    [TestClass]
    public class CompanyTests
    {
        /// <summary>
        /// Validates translated name parsing.
        /// </summary>
        /// <param name="names">The raw translated names.</param>
        /// <param name="expectedNames">The expected parsed names.</param>
        [TestMethod]
        [DataRow("(INFOMANIAK NETWORK AG) (INFOMANIAK NETWORK LTD)", new string[] { "INFOMANIAK NETWORK AG", "INFOMANIAK NETWORK LTD" })]
        [DataRow("(Manufactory of Watches Rolex Ltd) (Uhrenfabrik Rolex AG)", new string[] { "Manufactory of Watches Rolex Ltd", "Uhrenfabrik Rolex AG" })]
        public void ListTranslatedNameParserTest(string names, string[] expectedNames)
        {
            CollectionAssert.AreEqual(expectedNames, Company.ListTranslatedNameParser(names).ToArray());
        }

        /// <summary>
        /// Validates CHE formatting for a numeric UID.
        /// </summary>
        [TestMethod]
        public void NormalizedVatFormatsNineDigits()
        {
            var company = new Company { Id = 103167648 };
            Assert.AreEqual("CHE-103.167.648", company.NormalizedVAT);
        }
    }
}
