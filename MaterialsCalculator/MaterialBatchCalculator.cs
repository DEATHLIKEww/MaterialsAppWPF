using System;
using System.Collections.Generic;
using Npgsql;

namespace MaterialsCalculator
{
    /// Класс для расчёта минимального объёма закупки материалов
    public class MaterialBatchCalculator
    {
        private string _connectionString;

        public MaterialBatchCalculator(string connectionString)
        {
            _connectionString = connectionString;
        }
        public decimal CalculateBatchCost(int materialId)
        {
            try
            {
                using (NpgsqlConnection conn = new NpgsqlConnection(_connectionString))
                {
                    conn.Open();
                    string sql = @"
                        SELECT quantity_on_stock, min_quantity, quantity_per_pack, price
                        FROM Materials 
                        WHERE id = @id";

                    NpgsqlCommand cmd = new NpgsqlCommand(sql, conn);
                    cmd.Parameters.AddWithValue("@id", materialId);
                    NpgsqlDataReader reader = cmd.ExecuteReader();

                    if (reader.Read())
                    {
                        decimal quantityOnStock = reader.GetDecimal(0);
                        decimal minQuantity = reader.GetDecimal(1);
                        int quantityPerPack = reader.GetInt32(2);
                        decimal price = reader.GetDecimal(3);

                        return CalculateBatchCost(quantityOnStock, minQuantity, quantityPerPack, price);
                    }
                    return 0;
                }
            }
            catch
            {
                return -1;
            }
        }
        public decimal CalculateBatchCost(decimal quantityOnStock, decimal minQuantity,
                                          int quantityPerPack, decimal pricePerKg)
        {
            // Проверка: если остаток больше или равен минимуму, закупка не нужна
            if (quantityOnStock >= minQuantity)
            {
                return 0;
            }

            // Рассчитываем необходимое количество для закупки
            decimal needed = minQuantity - quantityOnStock;

            // Рассчитываем количество упаковок (округляем вверх)
            int packs = (int)Math.Ceiling(needed / quantityPerPack);

            // Стоимость ОДНОЙ упаковки = количество_кг_в_упаковке × цена_за_кг
            decimal costPerPack = quantityPerPack * pricePerKg;

            // Общая стоимость = количество упаковок × стоимость упаковки
            decimal totalCost = packs * costPerPack;

            // Возвращаем с двумя знаками после запятой
            return Math.Round(totalCost, 2);
        }
        public int CalculateMinPacks(decimal quantityOnStock, decimal minQuantity, int quantityPerPack)
        {
            if (quantityOnStock >= minQuantity)
            {
                return 0;
            }

            decimal needed = minQuantity - quantityOnStock;
            return (int)Math.Ceiling(needed / quantityPerPack);
        }

        /// Рассчитывает стоимость для всех материалов
        public Dictionary<int, decimal> CalculateAllBatchCosts()
        {
            var result = new Dictionary<int, decimal>();

            try
            {
                using (NpgsqlConnection conn = new NpgsqlConnection(_connectionString))
                {
                    conn.Open();
                    string sql = @"
                        SELECT id, quantity_on_stock, min_quantity, quantity_per_pack, price
                        FROM Materials";

                    NpgsqlCommand cmd = new NpgsqlCommand(sql, conn);
                    NpgsqlDataReader reader = cmd.ExecuteReader();

                    while (reader.Read())
                    {
                        int id = reader.GetInt32(0);
                        decimal quantityOnStock = reader.GetDecimal(1);
                        decimal minQuantity = reader.GetDecimal(2);
                        int quantityPerPack = reader.GetInt32(3);
                        decimal price = reader.GetDecimal(4);

                        decimal cost = CalculateBatchCost(quantityOnStock, minQuantity, quantityPerPack, price);
                        result.Add(id, cost);
                    }
                }
            }
            catch
            {
                return null;
            }

            return result;
        }
    }
}