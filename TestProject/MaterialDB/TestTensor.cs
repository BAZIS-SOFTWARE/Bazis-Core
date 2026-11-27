using MaterialDB.Core;

namespace TestProject_test.MaterialDB
{
    [TestClass]
    public class TestTensor
    {
        [TestMethod]
        [DataRow(6.0, 6.0, 6.0, 0.0, 0.0, 0.0, 6.0, 0.0, 0.0)]
        [DataRow(6.0, 0.0, 0.0, 0.0, 0.0, 0.0, 2.0, 6.0, 4.0)]
        [DataRow(-6.0, 0.0, 0.0, 0.0, 0.0, 0.0, -2.0, 6.0, 4.0)]
        [DataRow(0.0, 0.0, 0.0, 3.0, 0.0, 0.0, 0.0, 5.196152422706632, 3.464101615137754)]
        [DataRow(3.0, -3.0, 0.0, 0.0, 0.0, 0.0, 0.0, 5.196152422706632, 3.464101615137754)]
        [DataRow(8.0, 2.0, 2.0, 2.0, 4.0, 4.0, 4.0, 12.0, 8.0)]
        public void CalculatesMeanAndIntensity(double xx, double yy, double zz, double xy, double xz, double yz, double mean, double stressIntensity, double strainIntensity)
        {
            var stress = new StressTensor(xx, yy, zz, xy, xz, yz);
            var strain = new StrainTensor(xx, yy, zz, xy, xz, yz);

            Assert.AreEqual(mean, stress.CalculateMean(), 1e-12);
            Assert.AreEqual(mean, strain.CalculateMean(), 1e-12);
            Assert.AreEqual(stressIntensity, stress.CalculateIntensity(), 1e-12);
            Assert.AreEqual(strainIntensity, strain.CalculateIntensity(), 1e-12);
        }
    }
}
