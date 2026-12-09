using MaterialDB.MaterialData;
using MaterialDB.Materials;
using MaterialDB.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Model.GroupsData;
using Model.Interfaces;
using Model.IO;
using OperationalController;
using Project.Interfaces.Tasks;
using Project.Tasks;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;

namespace TestProject_test.Project
{
    [TestClass]
    public class ProjectControllerContractTests
    {
        /// <summary>
        /// Проверяет независимость опубликованного пакета от исходного изменяемого списка.
        /// </summary>
        [TestMethod]
        public void ProjectMessageEventArgs_CopiesSourceChanges()
        {
            var source = new List<ChangeMessage>
            {
                new ProjectChange(ProjectChange.ProjectChangeKind.Created)
            };
            var args = new ProjectMessageEventArgs(source);

            source.Clear();

            Assert.AreEqual(1, args.Changes.Count);
            Assert.IsInstanceOfType<ProjectChange>(args.Changes[0]);
        }

        /// <summary>
        /// Проверяет изменение имени проекта через команду и отсутствие повторного уведомления.
        /// </summary>
        [TestMethod]
        public void ChangeProjectName_PublishesOnlyWhenChanged()
        {
            var controller = new ProjectController();
            controller.Create("old.bpf2");
            var changes = new List<ProjectChange>();
            controller.Message += (_, args) =>
            {
                foreach (var message in args.Changes)
                    if (message is ProjectChange change)
                        changes.Add(change);
            };

            controller.ChangeProjectName("new.bpf2");
            controller.ChangeProjectName("new.bpf2");

            Assert.AreEqual("new.bpf2", controller.Name);
            Assert.IsTrue(controller.IsModified);
            Assert.AreEqual(1, changes.Count);
            Assert.AreEqual(ProjectChange.ProjectProperty.Name, changes[0].Property);
        }

        /// <summary>
        /// Проверяет создание, изменение и удаление условия по индексу.
        /// </summary>
        [TestMethod]
        public void ConditionLifecycle_PublishesActionsAndIndices()
        {
            var controller = new ProjectController();
            controller.Create("conditions.bpf2");
            controller.CreateNode(7, 0, 0, 0);
            var modelObject = controller.GetModelObject(ObjType.Узел, 7);
            controller.CreateGroup("test", new[] { modelObject });
            var group = controller.GetModelGroup("test");
            var changes = new List<CondChange>();
            controller.Message += (_, args) =>
            {
                foreach (var message in args.Changes)
                    if (message is CondChange change)
                        changes.Add(change);
            };

            var load = new LoadData(group, 0, 1);
            controller.AddTaskData(load);
            var heat = new HeatData(group, 0, 1);
            controller.UpdateCondition(0, heat);
            controller.DeleteCond(0);

            Assert.AreEqual(3, changes.Count);
            CollectionAssert.AreEqual(new[] { ChangeAction.Created, ChangeAction.Updated, ChangeAction.Deleted }, changes.Select(change => change.Action).ToArray());
            CollectionAssert.AreEqual(new[] { DataKind.Нагрузка, DataKind.Нагрев, DataKind.Нагрев }, changes.Select(change => change.DataKind).ToArray());
            Assert.IsTrue(changes.All(change => change.Id == 0));
        }

        /// <summary>
        /// Проверяет согласованную замену базы и назначений либо полный отказ при отсутствии материала.
        /// </summary>
        [DataTestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void ReplaceMaterialsDB_UpdatesAssignmentsOnlyWhenAllKeysExist(bool includeCopper)
        {
            var controller = new ProjectController();
            controller.Create("materials.bpf2");

            var importer = new LegacyMaterialImporter();
            var legacySteel = new SolidMaterialItem("Old steel");
            var legacyCopper = new SolidMaterialItem("Old copper");
            var replacementSteel = new SolidMaterialItem("New steel");
            var replacementCopper = new SolidMaterialItem("New copper");
            foreach (var item in new[] { legacySteel, legacyCopper, replacementSteel, replacementCopper })
                item[CategoryEnum.General].PropertyData.Remove("Кристаллизация");

            var steel = importer.Import(legacySteel);
            var copper = importer.Import(legacyCopper);
            var oldMaterials = new Dictionary<string, Material>
            {
                ["steel"] = steel,
                ["copper"] = copper
            };
            var oldDatabase = new MaterialCatalog("old.jsf", oldMaterials);
            controller.MaterialsDB = oldDatabase;

            var casing = new Group("Casing", ObjType.Элемент3D);
            var cover = new Group("Cover", ObjType.Элемент3D);
            var leftInsert = new Group("Left insert", ObjType.Элемент3D);
            var rightInsert = new Group("Right insert", ObjType.Элемент3D);
            var first = new MatData(steel, casing, 0, 1);
            var load = new LoadData(casing, 0, 1);
            var second = new MatData(steel, cover, 0, 1);
            var third = new MatData(copper, leftInsert, 0, 1);
            var fourth = new MatData(copper, rightInsert, 0, 1);
            var conditions = new ICondData[] { first, load, second, third, fourth };
            foreach (var condition in conditions)
                controller.AddTaskData(condition);

            var newSteel = importer.Import(replacementSteel);
            var newCopper = importer.Import(replacementCopper);
            var newMaterials = new Dictionary<string, Material> { ["steel"] = newSteel };
            if (includeCopper)
                newMaterials.Add("copper", newCopper);
            var newDatabase = new MaterialCatalog("new.jsf", newMaterials);

            var batches = new List<ProjectMessageEventArgs>();
            controller.Message += (_, args) => batches.Add(args);

            if (includeCopper)
            {
                controller.MaterialsDB = newDatabase;

                Assert.AreSame(newDatabase, controller.MaterialsDB);
                Assert.AreSame(newSteel, first.Material);
                Assert.AreSame(newSteel, second.Material);
                Assert.AreSame(newCopper, third.Material);
                Assert.AreSame(newCopper, fourth.Material);
                Assert.AreEqual(1, batches.Count);
                var changes = batches[0].Changes;
                Assert.AreEqual(5, changes.Count);
                var databaseChange = changes.OfType<ProjectChange>().Single();
                Assert.AreEqual(ProjectChange.ProjectProperty.MaterialsDB, databaseChange.Property);
                var conditionChanges = changes.OfType<CondChange>().ToArray();
                CollectionAssert.AreEqual(new[] { 0, 2, 3, 4 }, conditionChanges.Select(change => change.Id).ToArray());
                Assert.IsTrue(conditionChanges.All(change => change.DataKind == DataKind.Материал && change.Action == ChangeAction.Updated));
            }
            else
            {
                var error = Assert.ThrowsException<InvalidOperationException>(() => controller.MaterialsDB = newDatabase);

                StringAssert.Contains(error.Message, "'copper'");
                StringAssert.Contains(error.Message, "'Left insert'");
                StringAssert.Contains(error.Message, "'Right insert'");
                Assert.AreSame(oldDatabase, controller.MaterialsDB);
                Assert.AreSame(steel, first.Material);
                Assert.AreSame(steel, second.Material);
                Assert.AreSame(copper, third.Material);
                Assert.AreSame(copper, fourth.Material);
                Assert.AreEqual(0, batches.Count);
            }

            CollectionAssert.AreEqual(conditions, controller.GetAllCondData().ToArray());
        }

        /// <summary>
        /// Проверяет установку и очистку каталога в зависимости от наличия материальных условий.
        /// </summary>
        [DataTestMethod]
        [DataRow(false, false)]
        [DataRow(false, true)]
        [DataRow(true, false)]
        [DataRow(true, true)]
        public void SetMaterialsDB_AllowsMissingCatalogOnlyWithoutMaterialAssignments(bool hasCatalog, bool hasMaterialAssignment)
        {
            var controller = new ProjectController();
            controller.Create("materials.bpf2");

            var group = new Group("Body", ObjType.Элемент3D);
            controller.AddTaskData(new LoadData(group, 0, 1));

            var importer = new LegacyMaterialImporter();
            var legacyMaterial = new SolidMaterialItem("Steel");
            legacyMaterial[CategoryEnum.General].PropertyData.Remove("Кристаллизация");
            var material = importer.Import(legacyMaterial);
            var materials = new Dictionary<string, Material> { ["steel"] = material };
            var catalog = new MaterialCatalog("materials.jsf", materials);

            var currentCatalog = hasCatalog ? catalog : null;
            var proposedCatalog = hasCatalog ? null : catalog;
            controller.MaterialsDB = currentCatalog;

            if (hasMaterialAssignment)
                controller.AddTaskData(new MatData(material, group, 0, 1));

            var batches = new List<ProjectMessageEventArgs>();
            controller.Message += (_, args) => batches.Add(args);

            if (hasMaterialAssignment)
            {
                Assert.ThrowsException<InvalidOperationException>(() => controller.MaterialsDB = proposedCatalog);
                Assert.AreSame(currentCatalog, controller.MaterialsDB);
                Assert.AreEqual(0, batches.Count);

                var matData = controller.GetAllCondData().OfType<MatData>().Single();
                Assert.AreSame(material, matData.Material);
            }
            else
            {
                controller.MaterialsDB = proposedCatalog;
                Assert.AreSame(proposedCatalog, controller.MaterialsDB);

                var batch = batches.Single();
                var change = batch.Changes.OfType<ProjectChange>().Single();
                Assert.AreEqual(ProjectChange.ProjectProperty.MaterialsDB, change.Property);
            }
        }
    }
}
