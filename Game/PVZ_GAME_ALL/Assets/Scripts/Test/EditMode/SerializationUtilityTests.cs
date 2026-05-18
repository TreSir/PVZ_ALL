using NUnit.Framework;
using System.IO;

namespace Tests.EditMode
{
    public class SerializationUtilityTests
    {
        private string _tempDir;

        [SetUp]
        public void SetUp()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "PVZ_Tests_" + System.Guid.NewGuid());
            Directory.CreateDirectory(_tempDir);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_tempDir))
                Directory.Delete(_tempDir, true);
        }

        [System.Serializable]
        private class TestData
        {
            public string name;
            public int level;
        }

        [Test]
        public void Serialize_ReturnsValidJson()
        {
            var data = new TestData { name = "Player1", level = 5 };
            var json = DataManager.SerializationUtility.Serialize(data);
            Assert.IsNotNull(json);
            Assert.IsTrue(json.Contains("\"name\""));
            Assert.IsTrue(json.Contains("\"level\""));
        }

        [Test]
        public void Serialize_NullData_ReturnsNull()
        {
            var json = DataManager.SerializationUtility.Serialize<TestData>(null);
            Assert.IsNull(json);
        }

        [Test]
        public void Deserialize_RestoresObject()
        {
            var json = "{\"name\":\"Player1\",\"level\":10}";
            var data = DataManager.SerializationUtility.Deserialize<TestData>(json);
            Assert.AreEqual("Player1", data.name);
            Assert.AreEqual(10, data.level);
        }

        [Test]
        public void Deserialize_NullOrEmpty_ReturnsDefault()
        {
            Assert.IsNull(DataManager.SerializationUtility.Deserialize<TestData>(null));
            Assert.IsNull(DataManager.SerializationUtility.Deserialize<TestData>(""));
        }

        [Test]
        public void SaveAndLoad_RoundTrip()
        {
            var filePath = Path.Combine(_tempDir, "save.json");
            var original = new TestData { name = "SaveTest", level = 99 };
            Assert.IsTrue(DataManager.SerializationUtility.SaveToFile(original, filePath));
            Assert.IsTrue(DataManager.SerializationUtility.FileExists(filePath));
            var loaded = DataManager.SerializationUtility.LoadFromFile<TestData>(filePath);
            Assert.AreEqual(original.name, loaded.name);
            Assert.AreEqual(original.level, loaded.level);
        }

        [Test]
        public void FileExists_ReturnsFalse_ForMissingFile()
        {
            Assert.IsFalse(DataManager.SerializationUtility.FileExists(Path.Combine(_tempDir, "nonexistent.json")));
        }

        [Test]
        public void DeleteFile_RemovesFile()
        {
            var filePath = Path.Combine(_tempDir, "delete.json");
            DataManager.SerializationUtility.SaveToFile(new TestData { name = "D" }, filePath);
            Assert.IsTrue(DataManager.SerializationUtility.FileExists(filePath));
            DataManager.SerializationUtility.DeleteFile(filePath);
            Assert.IsFalse(DataManager.SerializationUtility.FileExists(filePath));
        }
    }
}
