using Microsoft.VisualStudio.TestTools.UnitTesting;
using MaterialsCalculator;

namespace MaterialsCalculator.Tests
{
    [TestClass]
    public class BatchCostTests
    {
        private MaterialBatchCalculator _calculator;

        [TestInitialize]
        public void Setup()
        {
            // Для тестов не нужно подключение к БД, используем перегрузку с параметрами
            _calculator = new MaterialBatchCalculator("");
        }

        /// Тест 1: Когда остатка достаточно, стоимость должна быть 0
        [TestMethod]
        public void CalculateBatchCost_WhenStockIsEnough_ReturnsZero()
        {
            // Arrange 
            decimal quantityOnStock = 5000;// на складе
            decimal minQuantity = 1000; //минимум
            int quantityPerPack = 10;
            decimal price = 100;

            // Act 
            decimal result = _calculator.CalculateBatchCost(quantityOnStock, minQuantity, quantityPerPack, price);

            // Assert
            Assert.AreEqual(0, result); // 0, т.к. материалов достаточно и без закупки
        }

        /// Тест 2: Когда остатка не хватает ровно на 1 упаковку
        [TestMethod]
        public void CalculateBatchCost_WhenExactlyOnePackNeeded_ReturnsCorrectCost()
        {
            // Arrange
            decimal quantityOnStock = 900;
            decimal minQuantity = 1000;
            int quantityPerPack = 100;
            decimal price = 50;

            // Act
            decimal result = _calculator.CalculateBatchCost(quantityOnStock, minQuantity, quantityPerPack, price);

            // Assert (нужно 100 единиц, это 1 упаковка по 50 = 50)
            Assert.AreEqual(5000, result);
        }

        /// Тест 3: Когда остатка не хватает, и нужно несколько упаковок (с округлением вверх)
        [TestMethod]
        public void CalculateBatchCost_WhenNeedMultiplePacks_RoundsUpToFullPacks()
        {
            // Arrange
            decimal quantityOnStock = 700; //склад
            decimal minQuantity = 1000; //минимум
            int quantityPerPack = 100; // 100 кг в упак
            decimal price = 50; // 50 рубкг

            // Act (нужно 300 единиц → 3 упаковки по 100 → 3 * 50 = 150)
            decimal result = _calculator.CalculateBatchCost(quantityOnStock, minQuantity, quantityPerPack, price);

            // Assert
            Assert.AreEqual(15000, result);
        }

        /// Тест 4: Проверка округления вверх (неполная упаковка)
        [TestMethod]
        public void CalculateBatchCost_WhenPartialPackNeeded_RoundsUp()
        {
            // Arrange
            decimal quantityOnStock = 950; // на складе
            decimal minQuantity = 1000; // минимум
            int quantityPerPack = 30; // упак 30 кг
            decimal price = 10; // 10 рубкг

            // Act (нужно 50 единиц → упаковка 30 → нужно 2 упаковки → 2 * 10 = 20)
            decimal result = _calculator.CalculateBatchCost(quantityOnStock, minQuantity, quantityPerPack, price);

            // Assert
            Assert.AreEqual(600, result);
        }

        /// Тест 5: Когда остаток равен минимальному количеству
        [TestMethod]
        public void CalculateBatchCost_WhenStockEqualsMin_ReturnsZero()
        {
            // Arrange
            decimal quantityOnStock = 1000; //склад
            decimal minQuantity = 1000; // минимум
            int quantityPerPack = 10; //в упак
            decimal price = 100; //рубкг

            // Act
            decimal result = _calculator.CalculateBatchCost(quantityOnStock, minQuantity, quantityPerPack, price);

            // Assert
            Assert.AreEqual(0, result);
        }
    }
}