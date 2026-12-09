using MaterialDB.FunctionData;
using MaterialDB;
using MaterialDB.MaterialData;
using MaterialDB.Materials;
using MaterialDB.State;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json;
using Model.GroupsData;
using Model.Interfaces;
using OperationalController;
using Project.IO;
using Project.Tasks;
using Project.Tasks.IO;
using Project.Tasks.Materials;
using System.Data;
using System.Text;

namespace TestProject_test.Project
{
    [TestClass]
    public class ProjectPathTests
    {
        [TestMethod]
        public void Open_LoadsDatabasesWhenProjectPathContainsOnlyFileName()
        {
            var prefix = $"relative-{Guid.NewGuid():N}";
            var projectName = prefix + ".bpf2";
            var materialName = prefix + "-materials.jsf";
            var functionName = prefix + "-functions.jsf";
            try
            {
                File.WriteAllText(materialName, "{}");
                File.WriteAllText(functionName, "{}");
                var lines = new[] { "Проект", $"БазаМатериалов : {materialName}", $"БазаФункций : {functionName}", "#Проект" };
                File.WriteAllLines(projectName, lines);
                var controller = new ProjectController();

                controller.Open(projectName);

                Assert.IsTrue(controller.HasProject);
                Assert.AreEqual(materialName, controller.MaterialsDB.Name);
                Assert.AreEqual(functionName, controller.FunctionsDB.Name);
            }
            finally
            {
                File.Delete(projectName);
                File.Delete(materialName);
                File.Delete(functionName);
            }
        }

        [DataTestMethod]
        [DataRow("bpf")]
        [DataRow("bpf2")]
        public void Open_LoadsAdjacentDatabasesWithSpacesAndUnicode(string extension)
        {
            var folder = Path.Combine(Path.GetTempPath(), $"Рабочий стол {Guid.NewGuid():N}");
            Directory.CreateDirectory(folder);
            try
            {
                var materialName = "База материалов.jsf";
                var functionName = "База функций.jsf";
                var materials = new MaterialDBData();
                var material = new SolidMaterialItem("Сталь");
                material[CategoryEnum.Mechanical]["Предел текучести"].DataTable.Rows.Add(20.0, 200.0);
                materials.Add(material.Name, material);
                var functions = new FunctionDBData();
                var table = new DataTable();
                table.Columns.Add("Time", typeof(double));
                table.Columns.Add("Value", typeof(double));
                table.Rows.Add(0d, 42d);
#pragma warning disable CS0618 // PropertyItem/FunctionItem устарели до MaterialDB 2.0.0; тест использует их как хранилище
                var function = new FunctionItem("Нагрев", "s", "K", "K", table);
#pragma warning restore CS0618
                functions.Add(function.Name, function);
                var materialPath = Path.Combine(folder, materialName);
                var functionPath = Path.Combine(folder, functionName);
                var materialJson = JsonConvert.SerializeObject(materials);
                var functionJson = JsonConvert.SerializeObject(functions);
                File.WriteAllText(materialPath, materialJson);
                File.WriteAllText(functionPath, functionJson);
                var projectPath = Path.Combine(folder, $"Проект.{extension}");
                var lines = new[] { "Проект", "Тип : термическая", "Вид : Volume", $"БазаМатериалов :   {materialName}  ", $"БазаФункций :   {functionName}  ", "#Проект" };
                File.WriteAllLines(projectPath, lines);

                var controller = new ProjectController();
                controller.Open(projectPath);

                Assert.IsTrue(controller.HasProject);
                Assert.AreEqual(projectPath, controller.FilePath);
                Assert.AreEqual(materialName, controller.MaterialsDB.Name);
                Assert.IsInstanceOfType<SolidMaterial>(controller.MaterialsDB["Сталь"]);
                Assert.AreEqual("Сталь", controller.MaterialsDB["Сталь"].Name);
                Assert.AreEqual(functionName, controller.FunctionsDB.Name);
                Assert.AreEqual(42d, controller.FunctionsDB["Нагрев"][0, 1]);

                var loader = new LoadProjectFromTextFormat();
                var savedPath = Path.Combine(folder, $"Сохранённый проект.{extension}");
                controller.Save(savedPath);
                var reloaded = loader.Load(savedPath);
                Assert.AreEqual("Сталь", reloaded.TaskData.Materials["Сталь"].Name);
                Assert.AreEqual(42d, reloaded.TaskData.Functions["Нагрев"][0, 1]);
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        /// <summary>
        /// Проверяет привязку к доменным материалам и запись ключей, отличных от отображаемых имён.
        /// </summary>
        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void TaskData_RoundTripsLegacyMaterialAssignmentsByCatalogKey(bool hasCrystallization)
        {
            var folder = Path.Combine(Path.GetTempPath(), $"materials-{Guid.NewGuid():N}");
            Directory.CreateDirectory(folder);
            try
            {
                var oldSteel = new SolidMaterialItem("Display steel");
                if (hasCrystallization)
                    oldSteel[CategoryEnum.Mechanical]["Предел текучести"].DataTable.Rows.Add(20.0, 200.0);
                else
                    oldSteel[CategoryEnum.General].PropertyData.Remove("Кристаллизация");

                var oldFluid = new LiquidMaterialItem("Display fluid");
                var density = oldSteel[CategoryEnum.Thermal]["Плотность"].DataTable;
                density.Rows.Add(20.0, 2.0);
                density.Rows.Add(100.0, 6.0);
                var structure = new DataTable();
                structure.Columns.Add("Фаза", typeof(string));
                structure.Columns.Add("Масс.доли", typeof(double));
                structure.Rows.Add("liquid", 0.5);
                structure.Rows.Add("vapor", 0.5);
#pragma warning disable CS0618
                var structureProperty = new PropertyItem("Структура", "", "", "", structure, ArgumentKind.Descriptor);
#pragma warning restore CS0618
                oldFluid[CategoryEnum.General].PropertyData.Add("Структура", structureProperty);
                var fluidDensity = oldFluid[CategoryEnum.Thermal]["Плотность"].DataTable;
                fluidDensity.Columns[1].ColumnName = "liquid";
                fluidDensity.Columns.Add("vapor", typeof(double));
                fluidDensity.Rows.Add(20.0, 2.0, 8.0);
                var fluidHeat = oldFluid[CategoryEnum.Thermal]["Теплоемкость"].DataTable;
                fluidHeat.Columns[1].ColumnName = "liquid";
                fluidHeat.Columns.Add("vapor", typeof(double));
                fluidHeat.Rows.Add(20.0, 10.0, 30.0);
                var viscosity = oldFluid[CategoryEnum.Fluid]["Динамическая вязкость"].DataTable;
                viscosity.Rows.Add(20.0, 0.25);

                var db = new MaterialDBData { ["steel"] = oldSteel, ["fluid"] = oldFluid };
                var dbName = "materials.jsf";
                File.WriteAllText(Path.Combine(folder, dbName), JsonConvert.SerializeObject(db));

                var groups = new GroupData();
                groups.Add(new Group(1, "Body", ObjType.Элемент3D));
                groups.Add(new Group(2, "Coolant", ObjType.Элемент3D));
                var originalPath = Path.Combine(folder, "original.bpf2");
                var header = new[] { "Проект", $"БазаМатериалов : {dbName}" };
                File.WriteAllLines(originalPath, header.Concat(new[]
                {
                    "Материал : 1 * * None Body 0 1 steel стержни 2",
                    "Материал : 1 * * None Coolant 0 1 fluid",
                    "#Проект"
                }), Encoding.Unicode);

                var loader = new LoadTaskDataTextFormat();
                var task = loader.Load(originalPath, groups);
                var beam = task.Find<BeamMatData>().Single();
                var fluid = task.Find<MatData>().Single(assignment => assignment.Group.Name == "Coolant");
                Assert.IsInstanceOfType<SolidMaterial>(task.Materials["steel"]);
                Assert.IsInstanceOfType<FluidMaterial>(task.Materials["fluid"]);
                Assert.AreSame(task.Materials["steel"], beam.Material);
                Assert.AreSame(task.Materials["fluid"], fluid.Material);
                Assert.AreEqual(2.0, beam.Diameter);
                var solid = task.Materials.Values.OfType<SolidMaterial>().Single();
                if (hasCrystallization)
                {
                    var metal = task.Materials.Values.OfType<MetalicMaterial>().Single();
                    Assert.AreEqual(1400.0, metal.SolidusTemperature);
                    Assert.AreEqual(1500.0, metal.LiquidusTemperature);
                }
                else
                {
                    Assert.AreEqual(typeof(SolidMaterial), solid.GetType());
                }

                var solidState = new TermalSolidMaterialState(60.0, solid.Phases);
                Assert.AreEqual(4.0, solid.GetDensity(solidState));

                var coolant = task.Materials.Values.OfType<FluidMaterial>().Single();
                var coolantState = new FluidMaterialState(60.0, coolant.Phases);
                var fluidPhase = coolant.Phases.OfType<FluidMaterialPhase>().First();
                Assert.AreEqual(0.5, coolantState.PhaseFractions.Span[0]);
                Assert.AreEqual(0.5, coolantState.PhaseFractions.Span[1]);
                Assert.AreEqual(5.0, coolant.GetDensity(coolantState), 1e-12);
                Assert.AreEqual(26.0, coolant.GetSpecificHeat(coolantState), 1e-12);
                Assert.AreEqual(0.25, fluidPhase.DynamicViscosity.Evaluate(coolantState));

                var savedPath = Path.Combine(folder, "saved.bpf2");
                var functionName = "functions.jsf";
                File.WriteAllText(Path.Combine(folder, functionName), "{}");
                task.Functions = new FunctionDBData { Name = functionName };
                var project = new global::Project.ProjectData(savedPath) { TaskData = task };
                project.Saver.Save(project, savedPath);

                var savedText = File.ReadAllText(savedPath);
                StringAssert.Contains(savedText, "Body 0 1 steel стержни 2");
                StringAssert.Contains(savedText, "Coolant 0 1 fluid");
                var reloaded = loader.Load(savedPath, groups);
                Assert.AreSame(reloaded.Materials["steel"], reloaded.Find<BeamMatData>().Single().Material);
                Assert.AreSame(reloaded.Materials["fluid"], reloaded.Find<MatData>().Single(assignment => assignment.Group.Name == "Coolant").Material);
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }
    }
}
