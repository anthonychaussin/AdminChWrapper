using AdminChWrapper.Exceptions;
using AdminChWrapper.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AdminChWrapper.Api.Tests
{
    /// <summary>
    /// Tests for <see cref="SearchApi"/>.
    /// </summary>
    [TestClass]
    public class SearchApiTests
    {
        private static SearchApi? Api { get; set; }

        /// <summary>
        /// Initializes the shared API instance.
        /// </summary>
        /// <param name="testContext">The test context.</param>
        [ClassInitialize]
        public static void ClassInit(TestContext testContext) => Api = new SearchApi();

        /// <summary>
        /// Validates UID parsing and lookup for several CHE formats.
        /// </summary>
        /// <param name="vat">The VAT/UID input.</param>
        /// <param name="expected">The expected numeric id.</param>
        [TestMethod]
        [DataRow("103167648", 103167648)]
        [DataRow("CHE103167648", 103167648)]
        [DataRow("CHE-103167648", 103167648)]
        [DataRow("CHE-161.864.680", 161864680)]
        [DataRow("CHE-103.167.648", 103167648)]
        [DataRow("CHE-397.769.844", 397769844)]
        [DataRow("CHE-114.268.609", 114268609)]
        [DataRow("CHE-108.838.390", 108838390)]
        [DataRow("CHE-105.979.841", 105979841)]
        [DataRow("103.167.648", 103167648)]
        [DataRow("CHE103.167.648", 103167648)]
        [DataRow("103167648.", 103167648)]
        [DataRow(" CHE-103 167.648 ", 103167648)]
        public void VatSearchTest(string vat, int expected)
            => Assert.AreEqual(expected, Api!.VatSearch<Company>(vat).Id);

        /// <summary>
        /// Ensures invalid UIDs raise <see cref="InvalidVatException"/>.
        /// </summary>
        /// <param name="vat">The invalid VAT/UID input.</param>
        [TestMethod]
        [DataRow(" CHE-100 000.000 ")]
        public void VatSearchFailTest(string vat)
            => Assert.ThrowsExactly<InvalidVatException>(() => Api!.VatSearch<Company>(vat));

        /// <summary>
        /// Ensures async lookup works for a known UID.
        /// </summary>
        [TestMethod]
        public async Task VatSearchAsyncTest()
        {
            Company company = await Api!.VatSearchAsync<Company>("CHE-103.167.648");
            Assert.AreEqual(103167648, company.Id);
            Assert.AreEqual("CHE-103.167.648", company.NormalizedVAT);
        }
    }
}
