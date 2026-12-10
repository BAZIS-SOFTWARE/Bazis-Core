using MaterialDB.MaterialData;
using MaterialDB.Models;

namespace TestProject_test.MaterialDB
{
    [TestClass]
    public class TestHardnessModel
    {
        [TestMethod]
        [DataRow(new float[] { 0.18f, 0.25f, 0.62f, 0.8f, 0.0f, 0.4f, 0.05f }, new double[] { 0.0, 0.0, 0.3, 0.7, 0.0 }, 384.60132)]
        [DataRow(new float[] { 0.23f, 0.4f, 1.53f, 0.03f, 0.02f, 0.0f, 0.05f }, new double[] { 0.01, 0.01, 0.25, 0.73, 0.0 }, 414.747083)]
        [DataRow(new float[] { 0.44f, 0.22f, 0.66f, 0.15f, 0.02f, 0.0f, 0.05f }, new double[] { 0.03, 0.7, 0.17, 0.1, 0.0 }, 300.42334)]
        public void EvaluateMatchesKurkinCorrelations(float[] contents, double[] fractions, double expected)
        {
            var composition = new Dictionary<ChemElement, float>
            {
                [ChemElement.C] = contents[0],
                [ChemElement.Si] = contents[1],
                [ChemElement.Mn] = contents[2],
                [ChemElement.Cr] = contents[3],
                [ChemElement.Cu] = contents[4],
                [ChemElement.Mo] = contents[5],
                [ChemElement.Ti] = contents[6]
            };
            var model = new HardnessModel(composition);
            var state = new TestMetallState(0.0, fractions);

            Assert.AreEqual(expected, model.Evaluate(state), 1e-5);
        }

        [TestMethod]
        public void ConfigureAppliesEditedIndicesAndSkipsUnassignedPhases()
        {
            var composition = new Dictionary<ChemElement, float>();
            var model = new HardnessModel(composition);
            var state = new TestMetallState(0.0, 0.0, 0.0, 0.0, 0.5, 0.25, 0.25);
            var indices = model.PhaseIndices;
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4 }, indices);
            indices[3] = 5;

            Assert.AreEqual(168.5, model.Evaluate(state), 1e-10);

            model.Configure(indices);
            indices[3] = 3;

            Assert.AreEqual(5, model.PhaseIndices[3]);
            Assert.AreEqual(103.0, model.Evaluate(state), 1e-10);
        }

        [TestMethod]
        [DataRow(5)]
        [DataRow(8)]
        public void EvaluateRejectsConfiguredIndexOutsideTheState(int missingIndex)
        {
            var composition = new Dictionary<ChemElement, float>();
            var model = new HardnessModel(composition);
            var state = new TestMetallState(0.0, 0.0, 0.0, 0.0, 0.0, 1.0);
            model.Configure([0, 1, 2, 3, missingIndex]);

            var exception = Assert.ThrowsException<ArgumentException>(() => model.Evaluate(state));

            Assert.AreEqual("state", exception.ParamName);
            StringAssert.Contains(exception.Message, "all phases referenced");
        }

        [TestMethod]
        [DataRow(new int[] { 5, 1, 2, 3, -1 })]
        [DataRow(new int[] { 5, 1, 2, 3, 1 })]
        [DataRow(new int[] { 5, 1, 2, 3 })]
        [DataRow(new int[] { 5, 1, 2, 3, 4, 0 })]
        public void ConfigureRejectsInvalidIndicesWithoutChangingAssignments(int[] indices)
        {
            var composition = new Dictionary<ChemElement, float>();
            var model = new HardnessModel(composition);
            var expectedIndices = model.PhaseIndices;

            var exception = Assert.ThrowsException<ArgumentException>(() => model.Configure(indices));

            Assert.AreEqual("phaseIndices", exception.ParamName);
            CollectionAssert.AreEqual(expectedIndices, model.PhaseIndices);
        }

        [TestMethod]
        [DataRow(new double[] { 1.0 }, "all phases referenced")]
        [DataRow(new double[] { double.NaN, 0.0, 0.0, 0.0, 0.0 }, "between zero and one")]
        [DataRow(new double[] { 1.1, 0.0, 0.0, 0.0, 0.0 }, "between zero and one")]
        public void EvaluateRejectsInvalidPhaseFractions(double[] fractions, string expectedMessage)
        {
            var composition = new Dictionary<ChemElement, float>();
            var model = new HardnessModel(composition);
            var state = new TestMetallState(0.0, fractions);

            var exception = Assert.ThrowsException<ArgumentException>(() => model.Evaluate(state));

            Assert.AreEqual("state", exception.ParamName);
            StringAssert.Contains(exception.Message, expectedMessage);
        }
    }
}
